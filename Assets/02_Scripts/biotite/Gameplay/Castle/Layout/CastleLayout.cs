using System;
using System.Collections.Generic;
using System.Linq;
using Items;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 성 조립 모델: 바닥판과 창고 사이로 기물을 옮기고, 바뀔 때마다 패시브를 다시 계산하게 하고 알린다
    public class CastleLayout
    {
        private static readonly Vector2Int[] LandSides = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        private readonly List<StoredPart> storage = new List<StoredPart>();
        private bool isRestoring;   // 되살리는 중이면 기물마다 알리지 않고 끝에 한 번만 알린다

        public CastleBoard Board { get; }       // 칸과 놓인 기물
        public EffectBank EffectBank => Board.EffectBank;   // 기물에 걸린 효과를 보관하는 은행
        public PieceFusion Fusion { get; }     // 합체와 변화
        public Vector2Int GridSize => Board.GridSize;
        public Vector2Int DriverCell => Board.DriverCell;
        public IReadOnlyList<PlacedPart> Placed => Board.Placed;
        public IReadOnlyList<StoredPart> Storage => storage;
        public int LandTickets => 0;   // 확장권은 없어졌다, hoon의 RunSave가 읽지 않게 되면 지운다

        public event Action OnChanged;   // 놓기·옮기기·떼기·창고 추가로 내용이 바뀜

        #region 준비

        /// <summary>격자 크기와 기본 차대, 가운데 칸을 받아 만든다.</summary>
        /// <param name="gridSize">격자 가로·세로 칸 수</param>
        /// <param name="chassisRect">기본 차대 칸 범위</param>
        /// <param name="driverCell">가운데 칸 (차대 안)</param>
        /// <param name="effectBank">두 성이 함께 쓰는 효과 은행</param>
        public CastleLayout(Vector2Int gridSize, RectInt chassisRect, Vector2Int driverCell, EffectBank effectBank)
        {
            Board = new CastleBoard(gridSize, chassisRect, driverCell, effectBank);
            Fusion = new PieceFusion(Board);
        }

        /// <summary>격자와 창고를 비우고 시작 기물을 창고에 넣는다.</summary>
        /// <param name="startParts">창고에 넣을 시작 기물</param>
        public void Reset(IEnumerable<PieceData> startParts)
        {
            Board.Clear();
            storage.Clear();
            foreach (PieceData data in startParts) storage.Add(new StoredPart(data));
            NotifyChanged();
        }

        /// <summary>저장한 성과 창고로 되돌린다.</summary>
        /// <param name="castle">저장한 땅과 놓인 기물</param>
        /// <param name="pieces">기물 전체</param>
        /// <param name="stored">창고 기물</param>
        /// <param name="landTickets">쓰지 않는다, hoon의 RunSave가 넘기지 않게 되면 지운다</param>
        /// <returns>되살리지 못한 놓인 기물 수</returns>
        public int Restore(CastleSnapshot castle, IReadOnlyList<PieceData> pieces, IEnumerable<StoredPart> stored, int landTickets)
        {
            isRestoring = true;
            Board.Clear();
            int lost = castle.Restore(this, pieces);
            storage.Clear();
            storage.AddRange(stored);
            isRestoring = false;
            NotifyChanged();
            return lost;
        }

        /// <summary>패시브를 다시 계산하게 하고 바뀌었다고 알린다.</summary>
        private void NotifyChanged()
        {
            if (isRestoring) return;
            EffectBank.MarkStale(Board);
            OnChanged?.Invoke();
        }

        #endregion

        #region 땅 넓히기

        /// <summary>땅을 상하좌우로 한 줄씩 넓힌다 (성벽에 닿은 쪽은 그대로 둔다).</summary>
        public void GrowLand()
        {
            foreach (Vector2Int side in LandSides) if (Board.CanExpand(side)) Board.Expand(side);
            NotifyChanged();
        }

        /// <summary>아무것도 하지 않는다, hoon의 RunSaveTests가 부르지 않게 되면 지운다.</summary>
        public void AddLandTicket()
        {
        }

        /// <summary>그쪽으로만 땅을 한 줄 넓힌다, hoon의 RunSaveTests가 부르지 않게 되면 지운다.</summary>
        /// <param name="side">넓힐 쪽 (상하좌우 한 칸)</param>
        /// <returns>넓혔는지 (성벽에 닿으면 false)</returns>
        public bool TryExpand(Vector2Int side)
        {
            if (!Board.CanExpand(side)) return false;
            Board.Expand(side);
            NotifyChanged();
            return true;
        }

        #endregion

        #region 창고

        /// <summary>창고에 기물을 넣는다.</summary>
        /// <param name="data">넣을 기물</param>
        public void AddToStorage(PieceData data)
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
        public bool CanPlace(PieceData data, Vector2Int position, int rotation, PlacedPart ignore = null)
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
            PieceData data = stored.Data;
            if (!Board.CanPlace(data, position, rotation)) return false;
            storage.RemoveAt(storageIndex);
            PlacedPart part = new PlacedPart(data, position, rotation) { Growth = stored.Growth };
            Board.Add(part);
            foreach (StatModifier stat in stored.Boosts) EffectBank.Of(part).StatBoosts.AddRunBoost(stat);
            NotifyChanged();
            return true;
        }

        /// <summary>창고를 거치지 않고 기물을 그 자리와 쌓인 상태로 놓는다.</summary>
        /// <param name="piece">놓을 기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="growth">성장 횟수 (1보다 작으면 1)</param>
        /// <param name="boosts">게임이 끝날 때까지 남는 강화, 없으면 null</param>
        /// <param name="isMirrored">좌우로 뒤집어 놓는지</param>
        /// <returns>놓았는지</returns>
        public bool TryRestore(PieceData piece, Vector2Int position, int rotation, int growth = 1, IReadOnlyList<StatModifier> boosts = null, bool isMirrored = false)
        {
            if (!Board.CanPlace(piece, position, rotation)) return false;
            PlacedPart part = new PlacedPart(piece, position, rotation, isMirrored) { Growth = Mathf.Max(1, growth) };
            Board.Add(part);
            if (boosts != null) foreach (StatModifier stat in boosts) EffectBank.Of(part).StatBoosts.AddRunBoost(stat);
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
            Board.Move(part, position, rotation);
            NotifyChanged();
            return true;
        }

        /// <summary>놓인 기물을 떼어 성장·강화를 지킨 채 창고로 돌려보낸다.</summary>
        /// <param name="part">뗄 기물</param>
        /// <returns>뗐는지 (위에 기물이 있거나 바닥이 끊기는 판자면 false)</returns>
        public bool TryUninstall(PlacedPart part)
        {
            if (!Board.Placed.Contains(part) || !Board.CanLift(part)) return false;
            storage.Add(new StoredPart(part, EffectBank.Of(part).StatBoosts.RunBoosts));   // 내리면 통장이 없어지니 먼저 옮긴다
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

        #endregion

        #region 판이 끝날 때

        /// <summary>한 판이 끝나면 판마다 쌓이는 기물의 횟수를 하나씩 올린다.</summary>
        public void Grow()
        {
            foreach (PlacedPart part in Board.Placed) if (part.Data.CountsRounds()) part.Growth++;
            foreach (PlacedPart part in Board.Placed) foreach (PassiveAbility passive in part.Data.Passives) foreach (PassiveEffect effect in passive.Effects) effect.EndRound(part, Board);
            NotifyChanged();
        }

        /// <summary>때가 된 기물을 변하게 하고 맞닿은 재료를 합체한 뒤, 자리가 안 맞는 새 기물은 창고로 보낸다.</summary>
        /// <param name="recipes">합체 목록</param>
        /// <param name="pick">그 등급의 무작위 기물을 뽑는 함수</param>
        public void Evolve(IReadOnlyList<FusionRecipe> recipes, Func<EItemGrade, PieceData> pick)
        {
            storage.AddRange(Fusion.Evolve(recipes, pick));
            NotifyChanged();
        }

        /// <summary>놓인 기물이 이번 판에 주는 골드를 더한다.</summary>
        /// <param name="isWon">대결에서 이겼는지</param>
        /// <returns>골드 (반올림)</returns>
        public double GetRoundGold(bool isWon)
        {
            double gold = 0d;
            foreach (PlacedPart part in Board.Placed) if (isWon || !part.Data.IsGoldOnWin) gold += part.Growth % part.Data.GoldEvery == 0 ? part.Data.RoundGold : 0d;
            return Math.Round(gold);
        }

        #endregion
    }
}
