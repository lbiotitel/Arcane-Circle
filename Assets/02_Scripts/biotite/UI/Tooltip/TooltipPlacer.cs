using System.Collections.Generic;
using UnityEngine;

namespace UISystem
{
    // 툴팁을 놓을 자리 하나: 본체 왼쪽 아래 모서리와 옆 상자를 붙이는 쪽
    public readonly struct TooltipSpot
    {
        public readonly Vector2 Corner;
        public readonly bool IsSideLeft;    // 옆 상자를 본체 왼쪽에 두는지
        public readonly float SideShift;    // 옆 상자를 본체에서 더 떼는 거리 (양옆으로 나눌 때)

        /// <summary>자리를 만든다.</summary>
        /// <param name="corner">본체 왼쪽 아래 모서리</param>
        /// <param name="isSideLeft">옆 상자를 왼쪽에 두는지</param>
        /// <param name="sideShift">옆 상자를 더 떼는 거리</param>
        public TooltipSpot(Vector2 corner, bool isSideLeft, float sideShift = 0f)
        {
            Corner = corner;
            IsSideLeft = isSideLeft;
            SideShift = sideShift;
        }

        /// <summary>본체와 옆 상자가 자리를 얼마나 가리는지 잰다.</summary>
        /// <param name="size">본체 크기</param>
        /// <param name="side">옆 상자 크기, 없으면 0</param>
        /// <param name="target">가려지면 안 되는 자리</param>
        /// <returns>가리는 넓이</returns>
        public float GetCover(Vector2 size, Vector2 side, Rect target)
        {
            float sideX = IsSideLeft ? Corner.x - SideShift - side.x : Corner.x + size.x + SideShift;
            Rect sideBox = new Rect(new Vector2(sideX, Corner.y + size.y - side.y), side);
            return GetOverlap(new Rect(Corner, size), target) + GetOverlap(sideBox, target);
        }

        /// <summary>두 사각형이 겹친 넓이를 구한다.</summary>
        /// <param name="a">사각형</param>
        /// <param name="b">다른 사각형</param>
        /// <returns>겹친 넓이</returns>
        private static float GetOverlap(Rect a, Rect b)
        {
            float width = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float height = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return Mathf.Max(0f, width) * Mathf.Max(0f, height);
        }
    }

    // 모든 기물 툴팁이 함께 쓰는 자리 찾기: 가리키는 것 바로 옆에 두되 비울 범위(별 칸 등)를 가리지 않는다
    public static class TooltipPlacer
    {
        public const float MARGIN = 10f;    // 화면 가장자리와 툴팁 사이 (UI 단위)
        private const float GAP = 14f;      // 비울 범위와 툴팁 사이

        private static readonly List<TooltipSpot> spots = new List<TooltipSpot>();   // 앞에 있을수록 먼저 고르는 후보

        /// <summary>가리키는 것을 가장 적게, 그다음 비울 범위를 가장 적게 가리는 자리를 고른다.</summary>
        /// <param name="area">툴팁 부모의 영역</param>
        /// <param name="size">본체 크기</param>
        /// <param name="side">옆 상자 크기, 없으면 0</param>
        /// <param name="pointed">가리키는 것 (부모 기준)</param>
        /// <param name="kept">비울 범위 (부모 기준)</param>
        /// <returns>놓을 자리</returns>
        public static TooltipSpot Find(Rect area, Vector2 size, Vector2 side, Rect pointed, Rect kept)
        {
            Rect inner = new Rect(area.position + Vector2.one * MARGIN, area.size - Vector2.one * (MARGIN * 2f));
            float height = Mathf.Max(size.y, side.y);
            spots.Clear();
            AddBeside(inner, size, side, kept, pointed.center.y + height * 0.5f);
            AddAbove(inner, size, side, pointed.center.x, kept.yMax + GAP + height);
            AddBeside(inner, size, side, pointed, inner.yMax);   // 비울 범위 밖에 자리가 없으면 가리키는 것 옆에 되도록 높이 둔다

            TooltipSpot best = spots[0];
            float bestPointed = float.PositiveInfinity;
            float bestKept = float.PositiveInfinity;
            foreach (TooltipSpot spot in spots)
            {
                float pointedCover = spot.GetCover(size, side, pointed);
                float keptCover = spot.GetCover(size, side, kept);
                if (pointedCover > bestPointed || (pointedCover == bestPointed && keptCover >= bestKept)) continue;
                best = spot;
                bestPointed = pointedCover;
                bestKept = keptCover;
            }
            return best;
        }

        /// <summary>오른쪽, 왼쪽, 옆 상자를 건너편에 나눈 자리를 차례로 후보에 넣는다.</summary>
        /// <param name="inner">툴팁이 들어갈 영역</param>
        /// <param name="size">본체 크기</param>
        /// <param name="side">옆 상자 크기</param>
        /// <param name="target">옆에 붙을 대상</param>
        /// <param name="top">맞출 위쪽 높이</param>
        private static void AddBeside(Rect inner, Vector2 size, Vector2 side, Rect target, float top)
        {
            float y = ClampTop(inner, size, side, top) - size.y;
            float right = target.xMax + GAP;
            float left = target.xMin - GAP;
            float width = size.x + side.x;
            spots.Add(new TooltipSpot(new Vector2(Mathf.Clamp(right, inner.xMin, inner.xMax - width), y), false));
            spots.Add(new TooltipSpot(new Vector2(Mathf.Clamp(left - width, inner.xMin, inner.xMax - width) + side.x, y), true));
            if (side.x <= 0f) return;
            float bodyRight = Mathf.Min(right, inner.xMax - size.x);
            float sideRight = Mathf.Max(left, inner.xMin + side.x);
            spots.Add(new TooltipSpot(new Vector2(bodyRight, y), true, Mathf.Max(0f, bodyRight - sideRight)));
            float bodyLeft = Mathf.Max(left - size.x, inner.xMin);
            float sideLeft = Mathf.Min(right, inner.xMax - side.x);
            spots.Add(new TooltipSpot(new Vector2(bodyLeft, y), false, Mathf.Max(0f, sideLeft - bodyLeft - size.x)));
        }

        /// <summary>비울 범위 위쪽에 가운데를 맞춘 자리를 후보에 넣는다.</summary>
        /// <param name="inner">툴팁이 들어갈 영역</param>
        /// <param name="size">본체 크기</param>
        /// <param name="side">옆 상자 크기</param>
        /// <param name="center">맞출 가로 가운데</param>
        /// <param name="top">맞출 위쪽 높이</param>
        private static void AddAbove(Rect inner, Vector2 size, Vector2 side, float center, float top)
        {
            float width = size.x + side.x;
            float x = Mathf.Clamp(center - width * 0.5f, inner.xMin, inner.xMax - width);
            spots.Add(new TooltipSpot(new Vector2(x, ClampTop(inner, size, side, top) - size.y), false));
        }

        /// <summary>위쪽 높이를 화면 안으로 맞춘다, 화면보다 길면 이름이 있는 위를 보인다.</summary>
        /// <param name="inner">툴팁이 들어갈 영역</param>
        /// <param name="size">본체 크기</param>
        /// <param name="side">옆 상자 크기</param>
        /// <param name="top">바라는 위쪽 높이</param>
        /// <returns>맞춘 위쪽 높이</returns>
        private static float ClampTop(Rect inner, Vector2 size, Vector2 side, float top)
        {
            return Mathf.Min(inner.yMax, Mathf.Max(inner.yMin + Mathf.Max(size.y, side.y), top));
        }

        /// <summary>UI가 화면에서 차지하는 자리를 구한다 (기운 카드도 모서리를 모두 감싼다).</summary>
        /// <param name="target">UI</param>
        /// <returns>화면 좌표 사각형</returns>
        public static Rect ToScreen(RectTransform target)
        {
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Bounds bounds = new Bounds(corners[0], Vector3.zero);
            foreach (Vector3 corner in corners) bounds.Encapsulate(corner);
            return new Rect(bounds.min, bounds.size);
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
