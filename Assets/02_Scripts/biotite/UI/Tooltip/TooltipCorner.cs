using UnityEngine;

namespace UISystem
{
    // 두 기물 툴팁이 함께 쓰는 자리: 창고 줄 위 화면 왼쪽 아래, 가리키는 것을 가리면 오른쪽 아래
    public static class TooltipCorner
    {
        private const float SIDE = 16f;      // 화면 옆 끝과 툴팁 사이 (UI 단위)
        private const float BOTTOM = 300f;   // 창고 줄을 비우고 툴팁이 시작하는 높이
        private const float TOP = 10f;       // 화면 위 끝과 툴팁 사이
        private const float GAP = 30f;       // 가리키는 것과 툴팁 사이에 두는 거리 (올린 카드가 커지는 만큼 포함)

        /// <summary>툴팁 왼쪽 아래 모서리 자리를 구한다, 창고 위에 다 안 들어가면 위를 맞추고 아래로 늘린다.</summary>
        /// <param name="area">툴팁 부모의 영역</param>
        /// <param name="size">본체 크기</param>
        /// <param name="side">옆 상자 크기, 없으면 0</param>
        /// <param name="avoided">가리지 않을 자리 (부모 기준)</param>
        /// <param name="isRight">오른쪽 아래에 놓는지 (옆 상자는 왼쪽에 붙인다)</param>
        /// <returns>모서리 자리 (부모 기준)</returns>
        public static Vector2 Find(Rect area, Vector2 size, Vector2 side, Rect avoided, out bool isRight)
        {
            float drop = Mathf.Max(0f, side.y - size.y);   // 옆 상자가 본체보다 아래로 내려오는 길이
            float y = Mathf.Min(area.yMin + BOTTOM + drop, area.yMax - TOP - size.y);
            Rect left = new Rect(area.xMin + SIDE, y - drop, size.x + side.x, size.y + drop);
            Rect kept = new Rect(avoided.position - Vector2.one * GAP, avoided.size + Vector2.one * (GAP * 2f));
            isRight = left.Overlaps(kept);
            return new Vector2(isRight ? area.xMax - SIDE - size.x : left.xMin, y);
        }

        /// <summary>화면 좌표 사각형을 툴팁 부모 기준으로 바꾼다.</summary>
        /// <param name="parent">툴팁 부모</param>
        /// <param name="screenRect">화면 좌표 사각형</param>
        /// <returns>부모 기준 사각형</returns>
        public static Rect ToLocal(RectTransform parent, Rect screenRect)
        {
            Vector2 min = parent.InverseTransformPoint(screenRect.min);
            Vector2 max = parent.InverseTransformPoint(screenRect.max);
            return new Rect(min, max - min);
        }
    }
}
