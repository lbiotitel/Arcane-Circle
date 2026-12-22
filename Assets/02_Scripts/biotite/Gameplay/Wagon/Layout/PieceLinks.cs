using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 기물 하나가 효과를 주는 칸·기물과, 그 기물에 효과를 주는 기물을 찾은 결과 (그리지 않고 계산만 한다)
    public class PieceLinks
    {
        private const int REACH_LIMIT = 2;   // 줄·앞쪽처럼 끝까지 닿는 범위를 그림에 보일 칸 수

        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private readonly List<PlacedPart> receivers = new List<PlacedPart>();
        private readonly List<PlacedPart> givers = new List<PlacedPart>();

        public IReadOnlyList<Vector2Int> Cells => cells;             // 효과가 닿는 바닥 칸 (범위가 마차 전체면 비운다)
        public IReadOnlyList<PlacedPart> Receivers => receivers;     // 효과를 받는 기물
        public IReadOnlyList<PlacedPart> Givers => givers;           // 효과를 주거나 발동·수치를 돕는 기물

        /// <summary>기물의 연결을 모두 찾는다.</summary>
        /// <param name="board">바닥판</param>
        /// <param name="part">볼 기물, 아직 안 놓은 기물이어도 된다</param>
        /// <param name="ignore">없는 셈 칠 기물 (옮기는 중인 원래 자리), 없으면 null</param>
        public PieceLinks(WagonBoard board, PlacedPart part, PlacedPart ignore = null)
        {
            HashSet<ENeighborArea> areas = new HashSet<ENeighborArea>();
            foreach (WagonPartData data in SourcesOf(board.EffectBank.Of(part))) CollectAreas(data, areas);
            for (int i = 0; i < board.GridSize.x * board.GridSize.y; i++)
            {
                Vector2Int cell = new Vector2Int(i % board.GridSize.x, i / board.GridSize.x);
                if (!board.IsDeck(cell, ignore)) continue;
                if (Reaches(board.EffectBank.Of(part), cell, areas)) cells.Add(cell);
            }
            foreach (PlacedPart other in board.Placed)
            {
                if (other == part || other == ignore) continue;
                if (Gives(part, other, board)) receivers.Add(other);
                if (Gives(other, part, board) || Feeds(other, part, board)) givers.Add(other);
            }
        }

        /// <summary>조립판과 상관없이 효과가 닿는 칸을 기물의 왼쪽 위 칸 기준으로 찾는다 (기물에서 2칸까지).</summary>
        /// <param name="account">볼 기물의 효과 통장, 아직 안 놓은 기물이면 빈 통장</param>
        /// <returns>닿는 칸, 자기 자신이나 마차 전체에만 주면 빈 목록</returns>
        public static List<Vector2Int> Reach(EffectAccount account)
        {
            PlacedPart part = account.Part;
            HashSet<ENeighborArea> areas = new HashSet<ENeighborArea>();
            foreach (WagonPartData data in SourcesOf(account)) CollectAreas(data, areas);
            Vector2Int size = part.Data.GetSize(part.Rotation);
            List<Vector2Int> reach = new List<Vector2Int>();
            for (int y = -REACH_LIMIT; y < size.y + REACH_LIMIT; y++)
                for (int x = -REACH_LIMIT; x < size.x + REACH_LIMIT; x++)
                    if (Reaches(account, part.Position + new Vector2Int(x, y), areas)) reach.Add(new Vector2Int(x, y));
            return reach;
        }

        /// <summary>범위 중 하나라도 그 칸에 닿는지 확인한다 (기물이 차지한 칸은 위에 놓인 기물을 볼 때만 센다).</summary>
        /// <param name="account">효과를 주는 기물의 통장</param>
        /// <param name="cell">격자 칸</param>
        /// <param name="areas">범위들</param>
        /// <returns>닿는지</returns>
        private static bool Reaches(EffectAccount account, Vector2Int cell, HashSet<ENeighborArea> areas)
        {
            foreach (ENeighborArea area in areas) if ((!account.Part.Covers(cell) || area == ENeighborArea.OnTop) && PieceArea.ReachesCell(account.Part, cell, area, account.HasWideReach)) return true;
            return false;
        }

        /// <summary>그 기물이 쓰는 패시브·능력의 주인 데이터를 모은다 (따라 하는 기물이면 그 기물까지).</summary>
        /// <param name="account">볼 기물의 효과 통장</param>
        /// <returns>기물 데이터들</returns>
        private static IEnumerable<WagonPartData> SourcesOf(EffectAccount account)
        {
            yield return account.Part.Data;
            if (account.MimickedData != null) yield return account.MimickedData;
        }

        /// <summary>칸으로 보여 줄 범위를 모은다 (자기 자신과 마차 전체는 뺀다).</summary>
        /// <param name="data">기물</param>
        /// <param name="areas">담을 목록</param>
        private static void CollectAreas(WagonPartData data, HashSet<ENeighborArea> areas)
        {
            foreach (PassiveAbility passive in data.Passives)
            {
                areas.Add(passive.Area);
                if (passive.IsAdjacentCounted) areas.Add(ENeighborArea.Adjacent);
            }
            foreach (TriggerAbility ability in data.Abilities)
            {
                areas.Add(ability.TargetArea);
                if (ability.TriggerSide != ETriggerSide.Enemy) areas.Add(ability.TriggerArea);
                foreach (TriggerEffect effect in ability.Effects) if (effect != null && effect.IsAdjacentCounted) areas.Add(ENeighborArea.Adjacent);
            }
            areas.Remove(ENeighborArea.Self);
            areas.Remove(ENeighborArea.All);
            areas.Remove(ENeighborArea.Enemies);
        }

        /// <summary>앞 기물의 패시브나 능력 효과가 뒤 기물에 걸리는지 확인한다.</summary>
        /// <param name="giver">주는 기물</param>
        /// <param name="receiver">받는 기물</param>
        /// <param name="board">바닥판</param>
        /// <returns>걸리는지</returns>
        private static bool Gives(PlacedPart giver, PlacedPart receiver, WagonBoard board)
        {
            if (receiver.Data.IsPlank) return false;
            foreach (WagonPartData data in SourcesOf(board.EffectBank.Of(giver)))
            {
                foreach (PassiveAbility passive in data.Passives) if (passive.Affects(giver, receiver, board)) return true;
                foreach (TriggerAbility ability in data.Abilities)
                {
                    if (PartFilter.Matches(receiver.Data, ability.TargetKinds, ability.TargetTags) && board.IsInArea(giver, receiver, ability.TargetArea)) return true;
                    if (ability.IsUnitTargeted && ability.TriggerSide == ETriggerSide.Ours && PartFilter.Matches(receiver.Data, ability.TriggerKinds, ability.TriggerTags) && board.IsInArea(giver, receiver, ability.TriggerArea)) return true;   // 그 기물의 병사가 받는다
                }
            }
            return false;
        }

        /// <summary>앞 기물이 뒤 기물의 능력을 발동시키거나 수치를 키우는지 확인한다 (마차 전체를 보는 조건은 뺀다).</summary>
        /// <param name="helper">돕는 기물</param>
        /// <param name="owner">능력을 가진 기물</param>
        /// <param name="board">바닥판</param>
        /// <returns>돕는지</returns>
        private static bool Feeds(PlacedPart helper, PlacedPart owner, WagonBoard board)
        {
            if (helper.Data.IsPlank) return false;
            foreach (WagonPartData data in SourcesOf(board.EffectBank.Of(owner)))
            {
                foreach (PassiveAbility passive in data.Passives) if (passive.CountsNeighbor(board, owner, helper)) return true;
                foreach (TriggerAbility ability in data.Abilities)
                {
                    foreach (TriggerEffect effect in ability.Effects) if (effect != null && effect.CountsNeighbor(board, owner, helper)) return true;
                    if (ability.TriggerSide == ETriggerSide.Enemy || ability.TriggerArea == ENeighborArea.All || ability.IsUnitTargeted) continue;
                    if (PartFilter.Matches(helper.Data, ability.TriggerKinds, ability.TriggerTags) && board.IsInArea(owner, helper, ability.TriggerArea)) return true;
                }
            }
            return false;
        }
    }
}
