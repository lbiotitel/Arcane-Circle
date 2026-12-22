using System;
using System.Collections.Generic;
using System.Linq;
using Items;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 마차 조립 모델: 바닥판과 창고 사이로 기물을 옮기고, 바뀔 때마다 패시브를 다시 계산해 알린다
    public class WagonLayout
    {
        private readonly List<StoredPart> storage = new List<StoredPart>();

        public WagonBoard Board { get; }       // 칸과 놓인 기물
        public EffectBank EffectBank => Board.EffectBank;   // 기물에 걸린 효과를 보관하는 은행
        public PieceFusion Fusion { get; }     // 합체와 변화
        public Vector2Int GridSize => Board.GridSize;
        public Vector2Int DriverCell => Board.DriverCell;
        public IReadOnlyList<PlacedPart> Placed => Board.Placed;
        public IReadOnlyList<StoredPart> Storage => storage;

        public event Action OnChanged;   // 놓기·옮기기·떼기·창고 추가로 내용이 바뀜

        #region 준비

        /// <summary>격자 크기와 기본 차대, 가운데 칸을 받아 만든다.</summary>
        /// <param name="gridSize">격자 가로·세로 칸 수</param>
        /// <param name="chassisRect">기본 차대 칸 범위</param>
        /// <param name="driverCell">가운데 칸 (차대 안)</param>
        /// <param name="effectBank">두 마차가 함께 쓰는 효과 은행</param>
        public WagonLayout(Vector2Int gridSize, RectInt chassisRect, Vector2Int driverCell, EffectBank effectBank)
        {
            Board = new WagonBoard(gridSize, chassisRect, driverCell, effectBank);
            Fusion = new PieceFusion(Board);
        }

        /// <summary>격자와 창고를 비우고 시작 기물을 창고에 넣는다.</summary>
        /// <param name="startParts">창고에 넣을 시작 기물</param>
        public void Reset(IEnumerable<WagonPartData> startParts)
        {
            Board.Clear();
            storage.Clear();
            foreach (WagonPartData data in startParts) storage.Add(new StoredPart(data));
            NotifyChanged();
        }

        /// <summary>패시브를 다시 계산한 뒤 바뀌었다고 알린다.</summary>
        private void NotifyChanged()
        {
            EffectBank.RefreshPassives(Board);
            OnChanged?.Invoke();
        }

        #endregion

        #region 창고

        /// <summary>창고에 기물을 넣는다.</summary>
        /// <param name="data">넣을 기물</param>
        public void AddToStorage(WagonPartData data)
        {
            storage.Add(new StoredPart(data));
            NotifyChanged();
        }

        /// <summary>창고 기물을 없앤다.</summary>
        /// <param name="storageIndex">창고 칸 번호</param>
        /// <returns>없앴는지</returns>
        public bool TryRemoveStored(int storageIndex)
        {
            if (storageIndex < 0 || storageIndex >= storage.Count) return false;
            storage.RemoveAt(storageIndex);
            NotifyChanged();
            return true;
        }

        #endregion

        #region 놓고 옮기고 떼기

        /// <summary>기물을 그 자리·회전으로 놓을 수 있는지 확인한다.</summary>
        /// <param name="data">놓을 기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="ignore">옮기는 중인 자기 자리, 없으면 null</param>
        /// <returns>놓을 수 있는지</returns>
        public bool CanPlace(WagonPartData data, Vector2Int position, int rotation, PlacedPart ignore = null)
        {
            return Board.CanPlace(data, position, rotation, ignore);
        }

        /// <summary>창고의 기물을 성장·강화를 지켜 격자에 놓는다.</summary>
        /// <param name="storageIndex">창고 칸 번호</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <returns>놓았는지</returns>
        public bool TryInstall(int storageIndex, Vector2Int position, int rotation)
        {
            if (storageIndex < 0 || storageIndex >= storage.Count) return false;
            StoredPart stored = storage[storageIndex];
            WagonPartData data = stored.Data;
            if (!Board.CanPlace(data, position, rotation)) return false;
            storage.RemoveAt(storageIndex);
            PlacedPart part = new PlacedPart(data, position, rotation) { Growth = stored.Growth };
            Board.Add(part);
            foreach (StatModifier stat in stored.Boosts) EffectBank.Of(part).PartBoosts.AddRun(stat);
            NotifyChanged();
            return true;
        }

        /// <summary>창고를 거치지 않고 기물을 그 자리와 쌓인 상태로 놓는다.</summary>
        /// <param name="piece">놓을 기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="growth">성장 횟수 (1보다 작으면 1)</param>
        /// <param name="keptShield">다음 대결로 가져갈 보호막</param>
        /// <param name="boosts">판이 끝날 때까지 남는 강화, 없으면 null</param>
        /// <returns>놓았는지</returns>
        public bool TryRestore(WagonPartData piece, Vector2Int position, int rotation, int growth = 1, double keptShield = 0d, IReadOnlyList<StatModifier> boosts = null)
        {
            if (!Board.CanPlace(piece, position, rotation)) return false;
            PlacedPart part = new PlacedPart(piece, position, rotation) { Growth = Mathf.Max(1, growth), KeptShield = keptShield };
            Board.Add(part);
            if (boosts != null) foreach (StatModifier stat in boosts) EffectBank.Of(part).PartBoosts.AddRun(stat);
            NotifyChanged();
            return true;
        }

        /// <summary>놓인 기물을 다른 자리·회전으로 옮긴다.</summary>
        /// <param name="part">옮길 기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <returns>옮겼는지</returns>
        public bool TryMove(PlacedPart part, Vector2Int position, int rotation)
        {
            if (!Board.Placed.Contains(part) || !Board.CanPlace(part.Data, position, rotation, part)) return false;
            part.Position = position;
            part.Rotation = rotation;
            NotifyChanged();
            return true;
        }

        /// <summary>놓인 기물을 떼어 성장·강화를 지킨 채 창고로 돌려보낸다.</summary>
        /// <param name="part">뗄 기물</param>
        /// <returns>뗐는지 (위에 기물이 있거나 바닥이 끊기는 판자면 false)</returns>
        public bool TryUninstall(PlacedPart part)
        {
            if (!Board.Placed.Contains(part) || !Board.CanLift(part)) return false;
            storage.Add(new StoredPart(part, EffectBank.Of(part).PartBoosts.Run));   // 내리면 통장이 없어지니 먼저 옮긴다
            Board.Remove(part);
            NotifyChanged();
            return true;
        }

        /// <summary>놓인 기물을 창고로 보내지 않고 없앤다.</summary>
        /// <param name="part">없앨 기물</param>
        /// <returns>없앴는지 (들 수 없는 판자면 false)</returns>
        public bool TryRemove(PlacedPart part)
        {
            if (!Board.Placed.Contains(part) || !Board.CanLift(part)) return false;
            Board.Remove(part);
            NotifyChanged();
            return true;
        }

        /// <summary>합체하지 않게 잠그거나 푼다.</summary>
        /// <param name="part">놓인 기물</param>
        public void ToggleLock(PlacedPart part)
        {
            part.IsLocked = !part.IsLocked;
        }

        #endregion

        #region 판이 끝날 때

        /// <summary>한 판이 끝나면 부서진 표시를 지우고 판마다 쌓이는 기물의 횟수를 하나씩 올린다.</summary>
        public void Grow()
        {
            MendAll();
            foreach (PlacedPart part in Board.Placed) if (HasGrowing(part.Data)) part.Growth++;
            NotifyChanged();
        }

        /// <summary>판 수를 세야 하는 기물인지(판마다 쌓이는 효과나 몇 판마다 주는 골드) 확인한다.</summary>
        /// <param name="data">기물</param>
        /// <returns>있는지</returns>
        private static bool HasGrowing(WagonPartData data)
        {
            if (data.GoldEvery > 1) return true;   // 몇 판마다 골드를 주는지 세어야 한다
            foreach (PassiveAbility passive in data.Passives) if (passive.IsRoundCounted) return true;
            foreach (TriggerAbility ability in data.Abilities) foreach (TriggerEffect effect in ability.Effects) if (effect.IsRoundCounted) return true;
            return false;
        }

        /// <summary>부서진 기물을 모두 멀쩡한 것으로 되돌린다.</summary>
        public void MendAll()
        {
            foreach (PlacedPart part in Board.Placed) part.PartDuelState.Mend();
        }

        /// <summary>때가 된 기물을 변하게 하고 맞닿은 재료를 합체한 뒤, 자리가 안 맞는 새 기물은 창고로 보낸다.</summary>
        /// <param name="recipes">합체 목록</param>
        /// <param name="pick">그 등급의 무작위 기물을 뽑는 함수</param>
        public void Evolve(IReadOnlyList<FusionRecipe> recipes, Func<EItemGrade, WagonPartData> pick)
        {
            storage.AddRange(Fusion.Evolve(recipes, pick));
            NotifyChanged();
        }

        /// <summary>놓인 기물이 이번 판에 주는 골드를 더한다 (부서지면 안 주는 기물은 뺀다).</summary>
        /// <returns>골드 (반올림)</returns>
        public double GetRoundGold()
        {
            double gold = 0d;
            foreach (PlacedPart part in Board.Placed) if (!part.PartDuelState.IsBroken || !part.Data.IsGoldIntactOnly) gold += part.Growth % part.Data.GoldEvery == 0 ? part.Data.RoundGold : 0d;
            return Math.Round(gold);
        }

        #endregion
    }
}
