using System.Collections.Generic;
using RunSystem;
using UnityEngine;
using WagonSystem;

namespace PieceEditor
{
    // 적 배치 자동 채우기: 플레이어처럼 성과 종족 기물로 시작해 같은 상점 확률로 예산만큼 종족 컨셉에 맞는 기물부터 사고, 방어 기물은 상대 쪽·지원 기물은 도울 기물 옆에 놓는다
    public class EnemyWagonBuilder
    {
        private const int MAX_ATTEMPTS = 200;       // 놓을 곳이 없을 때 끝없이 돌지 않게 막는 횟수
        private const int DRAW_ATTEMPTS = 40;       // 조건에 맞는 기물을 찾으려 뽑는 횟수
        private const float MERGE_CHANCE = 0.5f;    // 이미 놓인 기물을 뽑으면 겹쳐 올릴 확률

        private const float PLANK_RATE = 0.2f;      // 판자에 쓸 수 있는 예산 비율

        private const float FRONT_WEIGHT = 1f;      // 방어 기물을 상대 쪽(왼쪽)에 두려는 정도 (칸마다)
        private const float BACK_WEIGHT = 0.5f;     // 나머지 기물을 뒤쪽(오른쪽)에 두려는 정도 (칸마다)
        private const float LINK_SCORE = 2f;        // 이웃으로 돕는 기물 하나마다 점수
        private const float RANDOM_SCORE = 0.8f;    // 배치마다 달라지게 섞는 점수 폭

        private readonly WagonData wagonData;   // 플레이어와 같은 격자 규격
        private readonly RunMapData map;        // 등급 확률
        private readonly IReadOnlyList<WagonPartData> allPieces;
        private readonly IReadOnlyList<FactionData> factions;

        private readonly List<(Vector2Int position, int rotation)> spots = new List<(Vector2Int position, int rotation)>();
        private RunDeck deck;         // 그 종족의 덱
        private WagonLayout layout;   // 지금 짜는 마차
        private double gold;          // 남은 예산
        private double plankGold;     // 판자에 더 쓸 수 있는 골드

        /// <summary>기물 전체와 격자 규격, 판 규칙, 종족 목록을 받아 둔다.</summary>
        /// <param name="allPieces">공용·종족 기물 전체</param>
        /// <param name="wagonData">마차 초기 데이터</param>
        /// <param name="map">판 규칙</param>
        /// <param name="factions">종족 전체</param>
        public EnemyWagonBuilder(IReadOnlyList<WagonPartData> allPieces, WagonData wagonData, RunMapData map, IReadOnlyList<FactionData> factions)
        {
            this.allPieces = allPieces;
            this.wagonData = wagonData;
            this.map = map;
            this.factions = factions;
        }

        /// <summary>종족의 성과 시작 기물을 놓고, 예산이 남는 동안 건물과 무기를 번갈아 사서 마차를 짠다.</summary>
        /// <param name="faction">적 종족</param>
        /// <param name="round">만나는 판</param>
        /// <param name="budget">쓸 골드 (시작 기물은 빼고)</param>
        /// <returns>새 조립 모델</returns>
        public WagonLayout Build(EFaction faction, int round, double budget)
        {
            layout = wagonData.CreateLayout();
            gold = budget;
            plankGold = budget * PLANK_RATE;
            deck = new RunDeck(allPieces, map);
            foreach (WagonPartData piece in deck.Begin(FindFaction(faction)))
            {
                while (!TryPlace(piece) && TryExtend(double.MaxValue)) { }   // 시작 기물의 판자는 거저 준다
            }
            for (int i = 0; i < MAX_ATTEMPTS; i++)
            {
                bool wantWeapon = i % 2 == 1;
                WagonPartData piece = Draw(round, data => IsWeapon(data) == wantWeapon && FitsTheme(faction, data)) ?? Draw(round, data => FitsTheme(faction, data)) ?? Draw(round, data => true);
                if (piece == null) break;   // 살 수 있는 기물이 없음
                if (TryBuy(piece)) gold -= piece.Price;
            }
            while (TryLevelUp()) { }   // 자리가 없어 남은 골드는 놓인 기물의 레벨에 쓴다
            return layout;
        }

        /// <summary>기물이 그 종족의 컨셉에 맞는지 본다 (오크·언데드 소환, 해적·드워프 포격, 데몬 상태이상, 엘프 속도, 인간 방어).</summary>
        /// <param name="faction">종족</param>
        /// <param name="data">기물</param>
        /// <returns>맞는지</returns>
        private static bool FitsTheme(EFaction faction, WagonPartData data)
        {
            switch (faction)
            {
                case EFaction.Orc:
                case EFaction.Undead:
                    return data.HasTag(EPieceTag.Summon);
                case EFaction.Pirate:
                    return data.HasTag(EPieceTag.Artillery) || data.HasTag(EPieceTag.Explosion);
                case EFaction.Dwarf:
                    return data.HasTag(EPieceTag.Artillery);
                case EFaction.Elf:
                    return data.HasTag(EPieceTag.Speed);
                case EFaction.Human:
                    return data.HasTag(EPieceTag.Defense);
                default:
                    foreach (PieceAbility ability in data.Abilities) foreach (AbilityEffect effect in ability.Effects) if (effect is StatusEffect) return true;
                    return false;
            }
        }

        /// <summary>놓인 기물 중 값을 낼 수 있는 하나를 무작위로 골라 레벨을 올린다.</summary>
        /// <returns>올렸는지</returns>
        private bool TryLevelUp()
        {
            List<WagonPartData> choices = new List<WagonPartData>();
            foreach (PlacedPart part in layout.Placed) if (part.Data.Kind != EWagonPartKind.Castle && part.Data.Price <= gold && layout.CanMerge(part.Data, part)) choices.Add(part.Data);
            if (choices.Count == 0) return false;
            WagonPartData piece = choices[Random.Range(0, choices.Count)];
            gold -= piece.Price;
            return TryMerge(piece);
        }

        /// <summary>종족 데이터를 찾는다.</summary>
        /// <param name="faction">종족</param>
        /// <returns>종족 데이터, 없으면 null</returns>
        private FactionData FindFaction(EFaction faction)
        {
            foreach (FactionData data in factions) if (data.Faction == faction) return data;
            return null;
        }

        /// <summary>포탑이나 막사인지 본다.</summary>
        /// <param name="data">기물</param>
        /// <returns>무기인지</returns>
        private static bool IsWeapon(WagonPartData data)
        {
            return data.Kind == EWagonPartKind.Turret || data.Kind == EWagonPartKind.Barracks;
        }

        /// <summary>그 판 상점처럼 뽑아 조건에 맞고 살 수 있는 기물을 찾는다 (판자와 성은 뺀다).</summary>
        /// <param name="round">판 번호</param>
        /// <param name="match">조건</param>
        /// <returns>기물, 없으면 null</returns>
        private WagonPartData Draw(int round, System.Predicate<WagonPartData> match)
        {
            for (int i = 0; i < DRAW_ATTEMPTS; i++)
            {
                WagonPartData piece = deck.Draw(round);
                if (piece != null && piece.Kind != EWagonPartKind.Plank && piece.Kind != EWagonPartKind.Castle && piece.Price <= gold && match(piece)) return piece;
            }
            return null;
        }

        /// <summary>기물을 겹치거나 놓고, 자리가 없으면 들어갈 때까지 판자를 사서 넓힌다.</summary>
        /// <param name="piece">산 기물</param>
        /// <returns>기물을 썼는지</returns>
        private bool TryBuy(WagonPartData piece)
        {
            if (Random.value < MERGE_CHANCE && TryMerge(piece)) return true;
            while (!TryPlace(piece))
            {
                if (!TryExtend(System.Math.Min(plankGold, gold - piece.Price))) return TryMerge(piece);
            }
            return true;
        }

        /// <summary>이미 놓인 같은 기물에 겹쳐 레벨을 올린다.</summary>
        /// <param name="piece">겹칠 기물</param>
        /// <returns>올렸는지</returns>
        private bool TryMerge(WagonPartData piece)
        {
            foreach (PlacedPart part in layout.Placed)
            {
                if (!layout.CanMerge(piece, part)) continue;
                layout.AddToStorage(piece);
                return layout.TryMergeFromStorage(layout.Storage.Count - 1, part);
            }
            return false;
        }

        /// <summary>놓을 수 있는 자리 중 점수가 가장 높은 곳에 놓는다.</summary>
        /// <param name="piece">놓을 기물</param>
        /// <returns>놓았는지</returns>
        private bool TryPlace(WagonPartData piece)
        {
            CollectSpots(piece);
            if (spots.Count == 0) return false;
            (Vector2Int position, int rotation) best = spots[0];
            float bestScore = float.MinValue;
            foreach ((Vector2Int position, int rotation) spot in spots)
            {
                float score = GetScore(new PlacedPart(piece, spot.position, spot.rotation));
                if (score <= bestScore) continue;
                bestScore = score;
                best = spot;
            }
            Install(piece, best);
            return true;
        }

        /// <summary>놓으려는 자리의 점수를 매긴다 (방어는 앞, 나머지는 뒤, 서로 돕는 기물 옆).</summary>
        /// <param name="part">그 자리에 놓았다고 본 기물</param>
        /// <returns>점수</returns>
        private float GetScore(PlacedPart part)
        {
            float center = part.Position.x + part.Size.x * 0.5f;
            float score = (IsFront(part.Data) ? -center * FRONT_WEIGHT : center * BACK_WEIGHT) + Random.value * RANDOM_SCORE;
            foreach (PlacedPart other in layout.Placed)
            {
                if (other.Data.Kind == EWagonPartKind.Plank) continue;
                if (Helps(part, other)) score += LINK_SCORE;
                if (Helps(other, part)) score += LINK_SCORE;
            }
            return score;
        }

        /// <summary>앞에서 맞아야 좋은 기물인지 본다 (장갑이거나 부서질 때 발동).</summary>
        /// <param name="data">기물</param>
        /// <returns>앞에 둘지</returns>
        private static bool IsFront(WagonPartData data)
        {
            foreach (PieceAbility ability in data.Abilities) if (ability.Trigger == ETrigger.Broken && ability.TriggerSide == ETriggerSide.Ours && ability.TriggerArea == ENeighborArea.Self) return true;
            return data.Kind == EWagonPartKind.Armor;
        }

        /// <summary>범위 규칙이나 능력이 상대 기물에 닿는지 본다.</summary>
        /// <param name="giver">주는 기물</param>
        /// <param name="receiver">받는 기물</param>
        /// <returns>돕는지</returns>
        private static bool Helps(PlacedPart giver, PlacedPart receiver)
        {
            foreach (PieceRule rule in giver.Data.Rules) if (IsNear(rule.Area) && rule.Affects(giver, receiver)) return true;
            foreach (PieceAbility ability in giver.Data.Abilities)
            {
                if (IsNear(ability.TargetArea) && PartFilter.Matches(receiver.Data, ability.TargetKinds, ability.TargetTags) && WagonLayout.IsInArea(giver, receiver, ability.TargetArea)) return true;
                if (IsNear(ability.TriggerArea) && PartFilter.Matches(receiver.Data, ability.TriggerKinds, ability.TriggerTags) && WagonLayout.IsInArea(giver, receiver, ability.TriggerArea)) return true;
            }
            return false;
        }

        /// <summary>자리에 따라 닿는 기물이 달라지는 범위인지 본다.</summary>
        /// <param name="area">범위</param>
        /// <returns>자기 자신과 전체가 아닌지</returns>
        private static bool IsNear(ENeighborArea area)
        {
            return area != ENeighborArea.Self && area != ENeighborArea.All;
        }

        /// <summary>마부 칸에 가장 가까운 자리에 판자를 붙여 넓힌다.</summary>
        /// <param name="limit">판자에 쓸 수 있는 골드, 끝이 없으면 거저 놓는다</param>
        /// <returns>판자를 놓았는지</returns>
        private bool TryExtend(double limit)
        {
            WagonPartData plank = null;
            foreach (WagonPartData piece in allPieces) if (piece.Kind == EWagonPartKind.Plank && piece.Price <= limit && (plank == null || Random.value < 0.5f)) plank = piece;
            if (plank == null) return false;
            CollectSpots(plank);
            if (spots.Count == 0) return false;
            (Vector2Int position, int rotation) nearest = spots[0];
            foreach ((Vector2Int position, int rotation) spot in spots)
            {
                if ((spot.position - layout.DriverCell).sqrMagnitude < (nearest.position - layout.DriverCell).sqrMagnitude) nearest = spot;
            }
            Install(plank, nearest);
            if (limit < double.MaxValue)
            {
                gold -= plank.Price;
                plankGold -= plank.Price;
            }
            return true;
        }

        /// <summary>기물을 놓을 수 있는 자리와 회전을 모두 모은다.</summary>
        /// <param name="piece">놓을 기물</param>
        private void CollectSpots(WagonPartData piece)
        {
            spots.Clear();
            for (int rotation = 0; rotation < 4; rotation++)
            {
                for (int y = 0; y < layout.GridSize.y; y++)
                {
                    for (int x = 0; x < layout.GridSize.x; x++)
                    {
                        Vector2Int position = new Vector2Int(x, y);
                        if (layout.CanPlace(piece, position, rotation)) spots.Add((position, rotation));
                    }
                }
            }
        }

        /// <summary>기물을 그 자리에 놓는다.</summary>
        /// <param name="piece">놓을 기물</param>
        /// <param name="spot">자리와 회전</param>
        private void Install(WagonPartData piece, (Vector2Int position, int rotation) spot)
        {
            layout.AddToStorage(piece);
            layout.TryInstall(layout.Storage.Count - 1, spot.position, spot.rotation);
        }
    }
}
