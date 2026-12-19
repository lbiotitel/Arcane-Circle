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

        private TooltipScroll scroll;   // 화면보다 긴 툴팁을 휠로 내린다

        protected virtual Vector2 SideSize => Vector2.zero;   // 본체 옆에 붙는 상자의 크기 (UI 단위), 없으면 0

        public override bool LocksPlayer => false;   // 툴팁은 떠 있어도 조작을 막지 않는다

        /// <summary>내용 크기를 다시 계산하고 마우스 옆에 놓는다.</summary>
        protected void Place()
        {
            scroll ??= new TooltipScroll((RectTransform)panel.parent);
            scroll.Reset();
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
            float scale = panel.lossyScale.y;
            bottom += scroll.Tick((size.y + drop) / scale, Screen.height / scale) * scale;
            panel.pivot = Vector2.zero;
            panel.position = new Vector2(left, bottom);
            SetSide(flipX);
            scroll.DrawBar(panel.parent.InverseTransformPoint(new Vector3(left + size.x, Screen.height)));
        }
    }
}
