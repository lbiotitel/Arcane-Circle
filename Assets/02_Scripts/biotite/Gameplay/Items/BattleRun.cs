using System;
using System.Collections.Generic;
using Currencies;
using UnityEngine;

namespace Items
{
    // 이번 판의 기록: 방에서 얻은 전리품, 가방, 종류별로 번 재화, 시작 시각. 방이 끝나면 전리품을 가방으로 정리하고, 정산하면 가방을 보관함으로 옮긴다
    public class BattleRun
    {
        private const int BACKPACK_WIDTH = 6;
        private const int BACKPACK_HEIGHT = 11;  // 최대 크기, 열린 칸은 가방 칸 스탯으로 정한다

        private float startTime;

        public LootContainer RoomLoot { get; } = new LootContainer();   // 이번 방에서 얻어 아직 가방에 넣지 않은 전리품
        public BackpackGrid Backpack { get; } = new BackpackGrid(BACKPACK_WIDTH, BACKPACK_HEIGHT);   // 판 동안 유지되는 가방
        private readonly Dictionary<ECurrencyType, double> earned = new Dictionary<ECurrencyType, double>();   // 이번 판에 번 재화 (지갑과 따로 셈)
        public double Essence => GetEarned(ECurrencyType.Essence);
        public event Action OnEarnedChanged;

        /// <summary>새 판을 시작한다. 가방과 방 전리품을 비우고 열린 칸 수를 정한다.</summary>
        /// <param name="time">시작 시각 (초)</param>
        /// <param name="backpackSlots">가방의 열린 칸 수</param>
        public void Begin(float time, int backpackSlots)
        {
            startTime = time;
            earned.Clear();
            OnEarnedChanged?.Invoke();
            RoomLoot.Clear();
            Backpack.Clear();
            Backpack.SetUnlockedCount(backpackSlots);
        }

        /// <summary>이번 판에 번 재화를 기록한다 (0 이하·무한대는 무시).</summary>
        /// <param name="type">재화 종류</param>
        /// <param name="amount">번 양</param>
        public void Earn(ECurrencyType type, double amount)
        {
            if (amount <= 0d || double.IsInfinity(amount) || double.IsNaN(amount)) return;
            earned[type] = GetEarned(type) + amount;
            OnEarnedChanged?.Invoke();
        }

        /// <summary>이번 판에 번 재화를 돌려준다.</summary>
        /// <param name="type">재화 종류</param>
        /// <returns>번 양 (없으면 0)</returns>
        public double GetEarned(ECurrencyType type)
        {
            return earned.TryGetValue(type, out double amount) ? amount : 0d;
        }

        /// <summary>방 전리품을 가방 칸에 넣는다 (같은 전리품 위면 쌓는다). 넣은 만큼 방 전리품에서 뺀다.</summary>
        /// <param name="loot">넣을 전리품</param>
        /// <param name="cell">모양의 왼쪽 위 칸</param>
        /// <param name="rotation">새 자리일 때 회전 단계</param>
        /// <returns>넣은 개수</returns>
        public int Pack(LootData loot, Vector2Int cell, int rotation)
        {
            int count = RoomLoot.Get(loot);
            int placed = count - Backpack.TryPlace(loot, count, cell, rotation);
            if (placed > 0) RoomLoot.TrySpend(loot, placed);
            return placed;
        }

        /// <summary>가방 자리를 옮긴다. 옮길 수 없고 놓일 칸이 같은 전리품 한 자리에 걸치면 쌓을 수 있는 만큼 합친다.</summary>
        /// <param name="item">옮길 자리</param>
        /// <param name="cell">모양의 새 왼쪽 위 칸</param>
        /// <param name="rotation">새 회전 단계</param>
        /// <returns>옮기거나 합쳤는지</returns>
        public bool MoveInBackpack(BackpackItem item, Vector2Int cell, int rotation)
        {
            if (Backpack.TryMove(item, cell, rotation)) return true;
            BackpackItem target = Backpack.FindStackTarget(item.Loot, cell, rotation, item);
            if (target == null) return false;
            int merged = Mathf.Min(item.Count, item.Loot.MaxStack - target.Count);
            target.Count += merged;
            Backpack.Remove(item, merged);
            return true;
        }

        /// <summary>가방 자리를 꺼내 방 전리품으로 되돌린다 (정리를 끝낼 때 남은 방 전리품은 버려진다).</summary>
        /// <param name="item">꺼낼 자리</param>
        public void Unpack(BackpackItem item)
        {
            RoomLoot.Add(item.Loot, item.Count);
            Backpack.Remove(item, item.Count);
        }

        /// <summary>정리를 끝낸다. 가방에 넣지 않은 방 전리품은 버린다.</summary>
        public void FinishSorting()
        {
            RoomLoot.Clear();
        }

        /// <summary>가방 전리품을 보관함으로 모두 옮기고 이번 판 결과를 돌려준다. 정리하지 못한 방 전리품은 버린다.</summary>
        /// <param name="storage">옮겨 받을 플레이어 보관함</param>
        /// <param name="time">끝난 시각 (초)</param>
        /// <param name="defeated">쓰러져서 끝났는지</param>
        /// <returns>정산 결과</returns>
        public SettlementResult Settle(LootContainer storage, float time, bool defeated)
        {
            List<(LootData loot, int count)> moved = new List<(LootData loot, int count)>();
            foreach (KeyValuePair<LootData, int> pair in Backpack.CountAll())
            {
                storage.Add(pair.Key, pair.Value);
                moved.Add((pair.Key, pair.Value));
            }
            Backpack.Clear();
            RoomLoot.Clear();
            return new SettlementResult(time - startTime, Essence, moved, defeated);
        }
    }
}
