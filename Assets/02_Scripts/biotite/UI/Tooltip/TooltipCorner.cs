using UnityEngine;

namespace UISystem
{
    // 두 기물 툴팁이 함께 쓰는 고정 자리: 화면 왼쪽 아래, 창고 줄 바로 위
    public static class TooltipCorner
    {
        private const float LEFT = 16f;      // 화면 왼쪽 끝과 툴팁 사이 (UI 단위)
        private const float BOTTOM = 260f;   // 창고 줄을 비우고 툴팁이 시작하는 높이
        private const float TOP = 10f;       // 화면 위 끝과 툴팁 사이

        /// <summary>툴팁 왼쪽 아래 모서리 자리를 구한다, 창고 위에 다 안 들어가면 위를 맞추고 아래로 늘린다.</summary>
        /// <param name="area">툴팁 부모의 영역</param>
        /// <param name="height">본체 높이</param>
        /// <param name="sideHeight">옆 상자 높이, 없으면 0</param>
        /// <returns>모서리 자리 (부모 기준)</returns>
        public static Vector2 Find(Rect area, float height, float sideHeight)
        {
            float drop = Mathf.Max(0f, sideHeight - height);   // 옆 상자가 본체보다 아래로 내려오는 길이
            return new Vector2(area.xMin + LEFT, Mathf.Min(area.yMin + BOTTOM + drop, area.yMax - TOP - height));
        }
    }
}
