using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 기물 하나가 효과를 주는 칸·기물과, 그 기물에 효과를 주는 기물을 찾은 결과 (그리지 않고 계산만 한다)
    public class PieceLinks
    {
        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private readonly List<Vector2Int> stars = new List<Vector2Int>();
        private readonly List<Vector2Int> litStars = new List<Vector2Int>();
        private readonly List<PlacedPart> receivers = new List<PlacedPart>();
        private readonly List<PlacedPart> givers = new List<PlacedPart>();

        public IReadOnlyList<Vector2Int> Cells => cells;             // 별 칸과 위를 보는 기물의 자기 칸 중 바닥이 있는 칸
        public IReadOnlyList<Vector2Int> Stars => stars;             // 바닥이 있는 별 칸
        public IReadOnlyList<Vector2Int> LitStars => litStars;       // 알맞은 기물이 놓여 켜진 별 칸 (기물 하나에 하나)
        public IReadOnlyList<PlacedPart> Receivers => receivers;     // 효과를 받는 기물
        public IReadOnlyList<PlacedPart> Givers => givers;           // 효과를 주거나 발동·수치를 돕는 기물

        /// <summary>기물의 연결을 모두 찾는다.</summary>
        /// <param name="board">바닥판</param>
        /// <param name="part">볼 기물, 아직 안 놓은 기물이어도 된다</param>
        /// <param name="ignore">없는 셈 칠 기물 (옮기는 중인 원래 자리), 없으면 null</param>
        public PieceLinks(WagonBoard board, PlacedPart part, PlacedPart ignore = null)
        {
            foreach (Vector2Int offset in Reach(part))
            {
                Vector2Int cell = part.Position + offset;
                if (board.IsDeck(cell, ignore)) cells.Add(cell);
            }
            foreach (Vector2Int star in part.Stars) if (board.IsDeck(part.Position + star, ignore)) stars.Add(part.Position + star);
            foreach (PlacedPart other in board.Placed)
            {
                if (other == part || other == ignore) continue;
                if (Gives(part, other, board)) receivers.Add(other);
                if (Gives(other, part, board) || Feeds(other, part, board)) givers.Add(other);
                int lit = Lights(part, other, board) ? stars.FindIndex(other.Covers) : -1;   // 여러 별을 덮어도 하나만 켠다
                if (lit >= 0) litStars.Add(stars[lit]);
            }
        }

        /// <summary>조립판과 상관없이 효과가 닿는 칸을 기물의 왼쪽 위 칸 기준으로 찾는다.</summary>
        /// <param name="part">볼 기물</param>
        /// <returns>별 칸, 위에 놓인 기물을 보면 자기 칸까지</returns>
        public static List<Vector2Int> Reach(PlacedPart part)
        {
            List<Vector2Int> reach = new List<Vector2Int>(part.Stars);
            if (SeesTop(part.Data)) reach.AddRange(part.Cells);
            return reach;
        }

        /// <summary>자기 위에 놓인 기물을 보는 기물인지 확인한다.</summary>
        /// <param name="data">기물</param>
        /// <returns>위를 보는지</returns>
        private static bool SeesTop(WagonPartData data)
        {
            foreach (PassiveAbility passive in data.Passives) if (passive.Area == ENeighborArea.OnTop) return true;
            foreach (TriggerAbility ability in data.Abilities) if (ability.TargetArea == ENeighborArea.OnTop || ability.TriggerArea == ENeighborArea.OnTop) return true;
            return false;
        }

        /// <summary>앞 기물의 별 칸에 놓인 뒤 기물이 별을 켜는지 확인한다 (별을 보는 패시브·능력이 하나라도 받아 주면 켜진다).</summary>
        /// <param name="owner">별을 가진 기물</param>
        /// <param name="other">별 칸에 놓인 기물</param>
        /// <param name="board">바닥판</param>
        /// <returns>켜는지</returns>
        private static bool Lights(PlacedPart owner, PlacedPart other, WagonBoard board)
        {
            if (other.Data.IsPlank || !board.IsInArea(owner, other, ENeighborArea.Star)) return false;
            foreach (PassiveAbility passive in owner.Data.Passives)
                if (passive.CountsNeighbor(board, owner, other) || (passive.Area == ENeighborArea.Star && passive.Affects(owner, other, board))) return true;
            foreach (TriggerAbility ability in owner.Data.Abilities)
            {
                foreach (TriggerEffect effect in ability.Effects) if (effect != null && effect.CountsNeighbor(board, owner, other)) return true;
                if (ability.TargetArea == ENeighborArea.Star && PartFilter.Matches(other.Data, ability.TargetKinds, ability.TargetTags)) return true;
                if (ability.TriggerArea == ENeighborArea.Star && ability.TriggerSide != ETriggerSide.Enemy && PartFilter.Matches(other.Data, ability.TriggerKinds, ability.TriggerTags)) return true;
            }
            return false;
        }

        /// <summary>앞 기물의 패시브나 능력 효과가 뒤 기물에 걸리는지 확인한다.</summary>
        /// <param name="giver">주는 기물</param>
        /// <param name="receiver">받는 기물</param>
        /// <param name="board">바닥판</param>
        /// <returns>걸리는지</returns>
        private static bool Gives(PlacedPart giver, PlacedPart receiver, WagonBoard board)
        {
            if (receiver.Data.IsPlank) return false;
            foreach (PassiveAbility passive in giver.Data.Passives) if (passive.Affects(giver, receiver, board)) return true;
            foreach (TriggerAbility ability in giver.Data.Abilities)
            {
                if (PartFilter.Matches(receiver.Data, ability.TargetKinds, ability.TargetTags) && board.IsInArea(giver, receiver, ability.TargetArea)) return true;
                if (ability.IsUnitTargeted && ability.TriggerSide == ETriggerSide.Ours && PartFilter.Matches(receiver.Data, ability.TriggerKinds, ability.TriggerTags) && board.IsInArea(giver, receiver, ability.TriggerArea)) return true;   // 그 기물의 병사가 받는다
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
            foreach (PassiveAbility passive in owner.Data.Passives) if (passive.CountsNeighbor(board, owner, helper)) return true;
            foreach (TriggerAbility ability in owner.Data.Abilities)
            {
                foreach (TriggerEffect effect in ability.Effects) if (effect != null && effect.CountsNeighbor(board, owner, helper)) return true;
                if (ability.TriggerSide == ETriggerSide.Enemy || ability.TriggerArea == ENeighborArea.All || ability.IsUnitTargeted) continue;
                if (PartFilter.Matches(helper.Data, ability.TriggerKinds, ability.TriggerTags) && board.IsInArea(owner, helper, ability.TriggerArea)) return true;
            }
            return false;
        }
    }
}
