using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UISystem
{
    // 모든 툴팁의 베이스, 본체를 마우스 옆에 두고 열려 있는 동안 따라간다
    public abstract class TooltipUI : UIBase
    {
        [SerializeField] private RectTransform panel;   // 마우스를 따라가는 툴팁 본체
        [SerializeField] private Vector2 cursorOffset = new Vector2(20f, -20f);

        private const float SCROLL_STEP = 0.15f;   // 휠 한 칸에 내릴 거리 (화면 높이 비율)
        private const float BAR_WIDTH = 6f;        // 스크롤 바 두께 (화면 픽셀)
        private static readonly Color BAR_COLOR = new Color(0.55f, 0.65f, 0.95f, 0.85f);
        private float scrolled;                    // 화면보다 긴 툴팁을 내린 거리
        private RectTransform bar;                 // 화면보다 길 때만 보이는 스크롤 바

        protected virtual Vector2 SideSize => Vector2.zero;   // 본체 옆에 붙는 상자의 크기 (UI 단위), 없으면 0

        public override bool LocksPlayer => false;   // 툴팁은 떠 있어도 조작을 막지 않는다

        /// <summary>내용 크기를 다시 계산하고 마우스 옆에 놓는다.</summary>
        protected void Place()
        {
            scrolled = 0f;
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            FollowPointer();
        }

        /// <summary>옆에 붙는 상자를 본체의 왼쪽이나 오른쪽에 붙인다.</summary>
        /// <param name="left">왼쪽에 붙일지</param>
        protected virtual void SetSide(bool left)
        {
        }

        /// <summary>열려 있는 동안 마우스를 따라간다.</summary>
        private void Update()
        {
            FollowPointer();
        }

        /// <summary>마우스 옆에 놓고, 자리가 모자라면 반대쪽으로 뒤집은 뒤 화면 안으로 밀어 넣는다.</summary>
        private void FollowPointer()
        {
            if (Mouse.current == null) return;
            Vector2 pointer = Mouse.current.position.ReadValue();
            pointer = new Vector2(Mathf.Clamp(pointer.x, 0f, Screen.width), Mathf.Clamp(pointer.y, 0f, Screen.height));   // 창 밖 좌표가 와도 화면 안에 둔다
            Vector2 size = panel.rect.size * panel.lossyScale;
            Vector2 offset = cursorOffset * panel.lossyScale;
            Vector2 side = SideSize * panel.lossyScale;
            float drop = Mathf.Max(0f, side.y - size.y);   // 옆 상자가 본체보다 아래로 내려오는 길이
            bool flipX = pointer.x + offset.x + size.x + side.x > Screen.width;
            bool flipY = pointer.y + offset.y - size.y < 0f;
            float left = flipX ? pointer.x - offset.x - size.x : pointer.x + offset.x;
            float bottom = flipY ? pointer.y - offset.y : pointer.y + offset.y - size.y;
            left = Mathf.Max(flipX ? side.x : 0f, Mathf.Min(left, Screen.width - size.x));
            bottom = Mathf.Min(Mathf.Max(drop, bottom), Screen.height - size.y);   // 화면보다 길면 이름이 있는 위쪽을 보인다
            float overflow = Mathf.Max(0f, size.y - Screen.height);
            scrolled = Mathf.Clamp(scrolled - Mouse.current.scroll.ReadValue().y * SCROLL_STEP * Screen.height, 0f, overflow);
            bottom += scrolled;
            panel.pivot = Vector2.zero;
            panel.position = new Vector2(left, bottom);
            SetSide(flipX);
            DrawBar(left + size.x, size.y, overflow);
        }

        /// <summary>툴팁이 화면보다 길면 오른쪽 가장자리에 지금 보이는 위치를 바로 그린다.</summary>
        /// <param name="right">툴팁 오른쪽 끝 (화면 픽셀)</param>
        /// <param name="height">툴팁 높이 (화면 픽셀)</param>
        /// <param name="overflow">화면 밖으로 넘친 높이</param>
        private void DrawBar(float right, float height, float overflow)
        {
            if (overflow <= 0f)
            {
                if (bar != null) bar.gameObject.SetActive(false);
                return;
            }
            if (bar == null) bar = CreateBar();
            bar.gameObject.SetActive(true);
            bar.SetAsLastSibling();
            float shown = Screen.height / height;
            float length = Screen.height * shown;
            float top = Screen.height - (Screen.height - length) * (scrolled / overflow);
            bar.position = new Vector2(right - BAR_WIDTH, top);
            bar.sizeDelta = new Vector2(BAR_WIDTH, length) / bar.lossyScale.x;
        }

        /// <summary>스크롤 바 이미지를 툴팁 옆에 만든다.</summary>
        /// <returns>스크롤 바</returns>
        private RectTransform CreateBar()
        {
            GameObject go = new GameObject("ScrollBar", typeof(RectTransform), typeof(Image));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(panel.parent, false);
            rect.pivot = new Vector2(0f, 1f);
            Image image = go.GetComponent<Image>();
            image.color = BAR_COLOR;
            image.raycastTarget = false;
            return rect;
        }
    }
}
