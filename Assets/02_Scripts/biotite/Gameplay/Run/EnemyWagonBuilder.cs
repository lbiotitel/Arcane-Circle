using System.Collections.Generic;
using UnityEngine;
using WagonSystem;

namespace RunSystem
{
    // 예산(골드)만큼 그 종족 카드와 공용 카드를 사서 적 마차 조립 모델을 짠다 (자리가 없으면 판자로 넓히고, 같은 카드는 겹쳐 레벨을 올린다)
    public class EnemyWagonBuilder
    {
        private const int MAX_ATTEMPTS = 200;        // 놓을 곳이 없을 때 끝없이 돌지 않게 막는 횟수
        private const float MERGE_CHANCE = 0.5f;     // 이미 놓인 카드를 뽑으면 겹쳐 올릴 확률
        private const float FACTION_CHANCE = 0.7f;   // 공용 카드 대신 종족 카드를 고를 확률

        private readonly IReadOnlyList<WagonPartData> allCards;   // 공용·종족 카드 전체
        private readonly Vector2Int gridSize;
        private readonly RectInt chassis;
        private readonly Vector2Int driverCell;

        private readonly List<WagonPartData> candidates = new List<WagonPartData>();
        private readonly List<(Vector2Int position, int rotation)> spots = new List<(Vector2Int position, int rotation)>();
        private WagonLayout layout;   // 지금 짜는 마차
        private double gold;          // 남은 예산

        /// <summary>카드 전체와 플레이어와 같은 격자 규격을 받는다.</summary>
        /// <param name="allCards">공용·종족 카드 전체</param>
        /// <param name="gridSize">조립 격자 칸 수</param>
        /// <param name="chassis">기본 차대</param>
        /// <param name="driverCell">마부 자리</param>
        public EnemyWagonBuilder(IReadOnlyList<WagonPartData> allCards, Vector2Int gridSize, RectInt chassis, Vector2Int driverCell)
        {
            this.allCards = allCards;
            this.gridSize = gridSize;
            this.chassis = chassis;
            this.driverCell = driverCell;
        }

        /// <summary>예산 안에서 적 마차를 짠다. 성과 무기를 살 돈이 되면 성부터, 그다음 무기와 나머지를 번갈아 산다 (포탑 하나는 예산이 모자라도 준다).</summary>
        /// <param name="faction">적 종족</param>
        /// <param name="budget">쓸 골드</param>
        /// <returns>짠 조립 모델</returns>
        public WagonLayout Build(EFaction faction, double budget)
        {
            layout = new WagonLayout(gridSize, chassis, driverCell);
            gold = budget;
            WagonPartData turret = Pick(faction, card => card.Kind == EWagonPartKind.Turret, double.MaxValue);
            if (turret != null && TryPlace(turret)) gold -= turret.Price;
            WagonPartData castle = Pick(faction, card => card.Kind == EWagonPartKind.Castle && card.Faction == faction, gold);
            if (castle != null && TryPlace(castle)) gold -= castle.Price;
            for (int i = 0; i < MAX_ATTEMPTS; i++)
            {
                bool wantWeapon = i % 2 == 1;
                WagonPartData card = Pick(faction, data => IsWeapon(data) == wantWeapon && IsPart(data), gold);
                if (card == null)
                {
                    card = Pick(faction, IsPart, gold);
                    if (card == null) break;   // 살 수 있는 카드가 없음
                }
                if (TryBuy(card)) gold -= card.Price;
            }
            return layout;
        }

        /// <summary>포탑이나 막사인지 확인한다.</summary>
        /// <param name="data">카드</param>
        /// <returns>무기인지</returns>
        private static bool IsWeapon(WagonPartData data)
        {
            return data.Kind == EWagonPartKind.Turret || data.Kind == EWagonPartKind.Barracks;
        }

        /// <summary>판자 위에 놓는 카드인지 확인한다 (판자·성·마법 제외).</summary>
        /// <param name="data">카드</param>
        /// <returns>놓는 카드인지</returns>
        private static bool IsPart(WagonPartData data)
        {
            return data.Kind != EWagonPartKind.Plank && data.Kind != EWagonPartKind.Castle && data.Kind != EWagonPartKind.Spell;
        }

        /// <summary>조건에 맞고 값이 되는 카드를 종족 카드를 우선해 하나 고른다.</summary>
        /// <param name="faction">적 종족</param>
        /// <param name="match">카드 조건</param>
        /// <param name="maxPrice">낼 수 있는 값</param>
        /// <returns>고른 카드, 없으면 null</returns>
        private WagonPartData Pick(EFaction faction, System.Predicate<WagonPartData> match, double maxPrice)
        {
            EFaction first = Random.value < FACTION_CHANCE ? faction : EFaction.Common;
            CollectCards(first, match, maxPrice);
            if (candidates.Count == 0) CollectCards(first == faction ? EFaction.Common : faction, match, maxPrice);
            return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
        }

        /// <summary>그 종족 카드 중 조건에 맞고 값이 되는 카드를 후보에 모은다.</summary>
        /// <param name="faction">카드 종족</param>
        /// <param name="match">카드 조건</param>
        /// <param name="maxPrice">낼 수 있는 값</param>
        private void CollectCards(EFaction faction, System.Predicate<WagonPartData> match, double maxPrice)
        {
            candidates.Clear();
            foreach (WagonPartData card in allCards) if (card.Faction == faction && card.Price <= maxPrice && match(card)) candidates.Add(card);
        }

        /// <summary>같은 카드가 있으면 가끔 겹쳐 올리고, 아니면 빈 자리에 놓으며, 자리가 없으면 판자를 산다.</summary>
        /// <param name="card">살 카드</param>
        /// <returns>카드를 썼는지 (판자만 샀거나 쓸 곳이 없으면 false)</returns>
        private bool TryBuy(WagonPartData card)
        {
            if (Random.value < MERGE_CHANCE && TryMerge(card)) return true;
            if (TryPlace(card)) return true;
            if (TryExtend()) return false;
            return TryMerge(card);
        }

        /// <summary>놓인 같은 카드에 겹쳐 레벨을 올린다.</summary>
        /// <param name="card">겹칠 카드</param>
        /// <returns>올렸는지</returns>
        private bool TryMerge(WagonPartData card)
        {
            foreach (PlacedPart part in layout.Placed)
            {
                if (!layout.CanMerge(card, part)) continue;
                layout.AddToStorage(card);
                return layout.TryMergeFromStorage(layout.Storage.Count - 1, part);
            }
            return false;
        }

        /// <summary>놓을 수 있는 자리 중 하나를 무작위로 골라 놓는다.</summary>
        /// <param name="card">놓을 카드</param>
        /// <returns>놓았는지</returns>
        private bool TryPlace(WagonPartData card)
        {
            CollectSpots(card);
            if (spots.Count == 0) return false;
            Install(card, spots[Random.Range(0, spots.Count)]);
            return true;
        }

        /// <summary>살 수 있는 판자를 마부 자리에서 가장 가까운 곳에 붙여 바닥을 넓힌다.</summary>
        /// <returns>넓혔는지</returns>
        private bool TryExtend()
        {
            WagonPartData plank = Pick(EFaction.Common, card => card.Kind == EWagonPartKind.Plank, gold);
            if (plank == null) return false;
            CollectSpots(plank);
            if (spots.Count == 0) return false;
            (Vector2Int position, int rotation) nearest = spots[0];
            foreach ((Vector2Int position, int rotation) spot in spots)
            {
                if ((spot.position - driverCell).sqrMagnitude < (nearest.position - driverCell).sqrMagnitude) nearest = spot;
            }
            Install(plank, nearest);
            gold -= plank.Price;
            return true;
        }

        /// <summary>그 카드를 놓을 수 있는 칸·회전을 모두 모은다.</summary>
        /// <param name="card">놓을 카드</param>
        private void CollectSpots(WagonPartData card)
        {
            spots.Clear();
            for (int rotation = 0; rotation < 4; rotation++)
            {
                for (int y = 0; y < gridSize.y; y++)
                {
                    for (int x = 0; x < gridSize.x; x++)
                    {
                        Vector2Int position = new Vector2Int(x, y);
                        if (layout.CanPlace(card, position, rotation)) spots.Add((position, rotation));
                    }
                }
            }
        }

        /// <summary>카드를 창고를 거쳐 그 자리에 놓는다.</summary>
        /// <param name="card">놓을 카드</param>
        /// <param name="spot">칸과 회전</param>
        private void Install(WagonPartData card, (Vector2Int position, int rotation) spot)
        {
            layout.AddToStorage(card);
            layout.TryInstall(layout.Storage.Count - 1, spot.position, spot.rotation);
        }
    }
}
