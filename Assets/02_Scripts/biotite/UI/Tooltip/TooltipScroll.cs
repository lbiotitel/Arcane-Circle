using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UISystem
{
    // 화면보다 긴 툴팁을 휠이나 오른쪽 스틱으로 내리고 오른쪽 가장자리에 스크롤 바를 그린다 (길이는 모두 부모의 UI 단위)
    public class TooltipScroll
    {
        private const float STEP = 0.15f;       // 휠 한 칸에 내릴 거리 (보이는 높이 비율)
        private const float STICK_SPEED = 1.2f; // 스틱을 끝까지 밀 때 1초에 내릴 거리 (보이는 높이 비율)
        private const float BAR_WIDTH = 6f;     // 스크롤 바 두께
        private static readonly Color BarColor = new Color(0.55f, 0.65f, 0.95f, 0.85f);
        private readonly RectTransform parent;
        private RectTransform bar;              // 길 때만 보이는 스크롤 바

        private float height;     // 툴팁 높이
        private float view;       // 보이는 높이
        private float scrolled;   // 내린 거리
        public bool CanScroll => height > view;

        /// <summary>스크롤 바를 넣을 부모를 받는다.</summary>
        /// <param name="parent">툴팁의 부모</param>
        public TooltipScroll(RectTransform parent)
        {
            this.parent = parent;
        }

        /// <summary>새로 띄운 툴팁을 맨 위부터 보인다.</summary>
        public void Reset()
        {
            scrolled = 0f;
        }

        /// <summary>휠과 스틱만큼 내린 거리를 구한다.</summary>
        /// <param name="tooltipHeight">툴팁 높이</param>
        /// <param name="viewHeight">보이는 높이</param>
        /// <returns>위로 올려 그릴 거리, 다 보이면 0</returns>
        public float Tick(float tooltipHeight, float viewHeight)
        {
            height = tooltipHeight;
            view = viewHeight;
            float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
            float moved = wheel * STEP + Managers.Input.Scroll * STICK_SPEED * Time.unscaledDeltaTime;
            scrolled = Mathf.Clamp(scrolled - moved * view, 0f, Mathf.Max(0f, height - view));
            return scrolled;
        }

        /// <summary>툴팁이 길면 지금 보이는 위치를 바로 그리고, 다 보이면 끈다.</summary>
        /// <param name="corner">보이는 곳의 오른쪽 위 (부모 기준)</param>
        public void DrawBar(Vector2 corner)
        {
            if (!CanScroll)
            {
                Hide();
                return;
            }
            if (bar == null) bar = CreateBar();
            bar.gameObject.SetActive(true);
            bar.SetAsLastSibling();
            float length = view * view / height;
            float down = (view - length) * scrolled / (height - view);
            bar.localPosition = corner + new Vector2(-BAR_WIDTH, -down);
            bar.sizeDelta = new Vector2(BAR_WIDTH, length);
        }

        /// <summary>스크롤 바를 끈다.</summary>
        public void Hide()
        {
            if (bar != null) bar.gameObject.SetActive(false);
        }

        /// <summary>스크롤 바 이미지를 부모 아래에 만든다.</summary>
        /// <returns>스크롤 바</returns>
        private RectTransform CreateBar()
        {
            GameObject go = new GameObject("ScrollBar", typeof(RectTransform), typeof(Image));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.pivot = new Vector2(0f, 1f);
            Image image = go.GetComponent<Image>();
            image.color = BarColor;
            image.raycastTarget = false;
            return rect;
        }
    }
}
