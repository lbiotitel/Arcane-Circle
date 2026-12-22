using UnityEngine;

namespace WagonSystem
{
    // 놓인 두 기물이 서로의 범위에 드는지 자리와 회전만으로 계산한다
    public static class PieceArea
    {
        /// <summary>두 기물이 상하좌우로 맞닿았는지 확인한다 (범위를 넓히는 특성은 보지 않는다).</summary>
        /// <param name="a">기물</param>
        /// <param name="b">다른 기물</param>
        /// <returns>맞닿았는지</returns>
        public static bool IsTouching(PlacedPart a, PlacedPart b)
        {
            foreach (Vector2Int from in a.Cells)
                foreach (Vector2Int to in b.Cells)
                {
                    Vector2Int gap = a.Position + from - (b.Position + to);
                    if (Mathf.Abs(gap.x) + Mathf.Abs(gap.y) == 1) return true;
                }
            return false;
        }

        /// <summary>받는 기물이 같은 마차에 놓인 준 기물의 보너스 범위 안에 있는지 확인한다.</summary>
        /// <param name="giver">보너스를 주는 기물</param>
        /// <param name="receiver">받는 기물</param>
        /// <param name="area">범위</param>
        /// <param name="isWideReach">맞닿은 범위가 주변 8칸으로 넓어졌는지</param>
        /// <returns>범위 안인지</returns>
        public static bool IsInArea(PlacedPart giver, PlacedPart receiver, ENeighborArea area, bool isWideReach)
        {
            if (area == ENeighborArea.Enemies) return false;   // 상대 판의 기물은 EffectBank가 따로 찾는다
            if (area == ENeighborArea.All) return true;
            if (area == ENeighborArea.Self || giver == receiver) return area == ENeighborArea.Self && giver == receiver;
            foreach (Vector2Int offset in receiver.Cells) if (ReachesCell(giver, receiver.Position + offset, area, isWideReach)) return true;
            return false;
        }

        /// <summary>칸이 준 기물의 보너스 범위 안에 있는지 확인한다 (같은 줄·앞쪽은 기물의 회전을 따라 돈다).</summary>
        /// <param name="giver">보너스를 주는 기물</param>
        /// <param name="cell">격자 칸</param>
        /// <param name="area">범위 (자기 자신·마차 전체 제외)</param>
        /// <param name="isWideReach">맞닿은 범위가 주변 8칸으로 넓어졌는지</param>
        /// <returns>범위 안인지</returns>
        public static bool ReachesCell(PlacedPart giver, Vector2Int cell, ENeighborArea area, bool isWideReach)
        {
            if (area == ENeighborArea.Adjacent && isWideReach) area = ENeighborArea.Around;
            foreach (Vector2Int offset in giver.Cells)
            {
                Vector2Int local = ToLocal(cell - giver.Position - offset, giver.Rotation);
                int dx = Mathf.Abs(local.x);
                int dy = Mathf.Abs(local.y);
                bool isHit = area switch
                {
                    ENeighborArea.Around => dx <= 1 && dy <= 1,
                    ENeighborArea.Row => dy == 0,
                    ENeighborArea.OnTop => dx + dy == 0,
                    ENeighborArea.Front => dx == 0 && local.y < 0,
                    _ => dx + dy == 1,
                };
                if (isHit) return true;
            }
            return false;
        }

        /// <summary>격자에서의 칸 차이를 돌리기 전 기물 기준으로 바꾼다.</summary>
        /// <param name="offset">격자에서의 칸 차이</param>
        /// <param name="rotation">시계 방향 90° 단계</param>
        /// <returns>기물 기준 칸 차이 (y가 작을수록 기물 앞)</returns>
        private static Vector2Int ToLocal(Vector2Int offset, int rotation)
        {
            for (int i = 0; i < rotation; i++) offset = new Vector2Int(offset.y, -offset.x);
            return offset;
        }
    }
}
