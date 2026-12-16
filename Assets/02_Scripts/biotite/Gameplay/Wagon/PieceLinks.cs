using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 기물 하나가 효과를 주는 칸·기물과, 그 기물에 효과를 주는 기물을 찾은 결과 (그리지 않고 계산만 한다)
    public class PieceLinks
    {
        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private readonly List<PlacedPart> receivers = new List<PlacedPart>();
        private readonly List<PlacedPart> givers = new List<PlacedPart>();

        public IReadOnlyList<Vector2Int> Cells => cells;             // 효과가 닿는 바닥 칸 (범위가 마차 전체면 비운다)
        public IReadOnlyList<PlacedPart> Receivers => receivers;     // 효과를 받는 기물
        public IReadOnlyList<PlacedPart> Givers => givers;           // 효과를 주거나 발동·수치를 돕는 기물

        /// <summary>기물의 연결을 모두 찾는다.</summary>
        /// <param name="layout">조립 모델</param>
        /// <param name="part">볼 기물, 아직 안 놓은 기물이어도 된다</param>
        /// <param name="ignore">없는 셈 칠 기물 (옮기는 중인 원래 자리), 없으면 null</param>
        public PieceLinks(WagonLayout layout, PlacedPart part, PlacedPart ignore = null)
        {
            HashSet<ENeighborArea> areas = new HashSet<ENeighborArea>();
            foreach (WagonPartData data in SourcesOf(part)) CollectAreas(data, areas);
            for (int i = 0; i < layout.GridSize.x * layout.GridSize.y; i++)
            {
                Vector2Int cell = new Vector2Int(i % layout.GridSize.x, i / layout.GridSize.x);
                if (!layout.IsDeck(cell, ignore)) continue;
                foreach (ENeighborArea area in areas)
                {
                    if ((part.Covers(cell) && area != ENeighborArea.OnTop) || !WagonLayout.ReachesCell(part, cell, area)) continue;
                    cells.Add(cell);
                    break;
                }
            }
            foreach (PlacedPart other in layout.Placed)
            {
                if (other == part || other == ignore) continue;
                if (Gives(part, other)) receivers.Add(other);
                if (Gives(other, part) || Feeds(other, part)) givers.Add(other);
            }
        }

        /// <summary>그 기물이 쓰는 규칙·능력의 주인 데이터를 모은다 (따라 하는 기물이면 그 기물까지).</summary>
        /// <param name="part">볼 기물</param>
        /// <returns>기물 데이터들</returns>
        private static IEnumerable<WagonPartData> SourcesOf(PlacedPart part)
        {
            yield return part.Data;
            if (part.Model != null) yield return part.Model.Data;
        }

        /// <summary>칸으로 보여 줄 범위를 모은다 (자기 자신과 마차 전체는 뺀다).</summary>
        /// <param name="data">기물</param>
        /// <param name="areas">담을 목록</param>
        private static void CollectAreas(WagonPartData data, HashSet<ENeighborArea> areas)
        {
            foreach (PieceRule rule in data.Rules)
            {
                areas.Add(rule.Area);
                if (rule.CountsAdjacent) areas.Add(ENeighborArea.Adjacent);
            }
            foreach (PieceAbility ability in data.Abilities)
            {
                areas.Add(ability.TargetArea);
                if (ability.TriggerSide != ETriggerSide.Enemy) areas.Add(ability.TriggerArea);
                foreach (AbilityEffect effect in ability.Effects) if (effect != null && effect.CountsAdjacent) areas.Add(ENeighborArea.Adjacent);
            }
            areas.Remove(ENeighborArea.Self);
            areas.Remove(ENeighborArea.All);
        }

        /// <summary>앞 기물의 규칙이나 능력 효과가 뒤 기물에 걸리는지 확인한다.</summary>
        /// <param name="giver">주는 기물</param>
        /// <param name="receiver">받는 기물</param>
        /// <returns>걸리는지</returns>
        private static bool Gives(PlacedPart giver, PlacedPart receiver)
        {
            if (receiver.Data.Kind == EWagonPartKind.Plank) return false;
            foreach (WagonPartData data in SourcesOf(giver))
            {
                foreach (PieceRule rule in data.Rules) if (rule.Affects(giver, receiver)) return true;
                foreach (PieceAbility ability in data.Abilities)
                    if (PartFilter.Matches(receiver.Data, ability.TargetKinds, ability.TargetTags) && WagonLayout.IsInArea(giver, receiver, ability.TargetArea)) return true;
            }
            return false;
        }

        /// <summary>앞 기물이 뒤 기물의 능력을 발동시키거나 수치를 키우는지 확인한다 (마차 전체를 보는 조건은 뺀다).</summary>
        /// <param name="helper">돕는 기물</param>
        /// <param name="owner">능력을 가진 기물</param>
        /// <returns>돕는지</returns>
        private static bool Feeds(PlacedPart helper, PlacedPart owner)
        {
            if (helper.Data.Kind == EWagonPartKind.Plank) return false;
            foreach (WagonPartData data in SourcesOf(owner))
            {
                foreach (PieceRule rule in data.Rules) if (rule.CountsNeighbor(owner, helper)) return true;
                foreach (PieceAbility ability in data.Abilities)
                {
                    foreach (AbilityEffect effect in ability.Effects) if (effect != null && effect.CountsNeighbor(owner, helper)) return true;
                    if (ability.TriggerSide == ETriggerSide.Enemy || ability.TriggerArea == ENeighborArea.All) continue;
                    if (PartFilter.Matches(helper.Data, ability.TriggerKinds, ability.TriggerTags) && WagonLayout.IsInArea(owner, helper, ability.TriggerArea)) return true;
                }
            }
            return false;
        }
    }
}
