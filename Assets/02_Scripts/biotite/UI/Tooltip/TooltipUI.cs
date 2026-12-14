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

        public override bool LocksPlayer => false;   // 툴팁은 떠 있어도 조작을 막지 않는다

        /// <summary>내용 크기를 다시 계산하고 마우스 옆에 놓는다.</summary>
        protected void Place()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            FollowPointer();
        }

        /// <summary>열려 있는 동안 마우스를 따라간다.</summary>
        private void Update()
        {
            FollowPointer();
        }

        /// <summary>마우스 옆에 놓고, 화면 밖으로 나가면 반대쪽으로 뒤집는다.</summary>
        private void FollowPointer()
        {
            if (Mouse.current == null) return;
            Vector2 pointer = Mouse.current.position.ReadValue();
            pointer = new Vector2(Mathf.Clamp(pointer.x, 0f, Screen.width), Mathf.Clamp(pointer.y, 0f, Screen.height));   // 창 밖 좌표가 와도 화면 안에 둔다
            Vector2 size = panel.rect.size * panel.lossyScale;
            bool flipX = pointer.x + cursorOffset.x + size.x > Screen.width;
            bool flipY = pointer.y + cursorOffset.y - size.y < 0f;
            panel.pivot = new Vector2(flipX ? 1f : 0f, flipY ? 0f : 1f);
            Vector2 offset = new Vector2(flipX ? -cursorOffset.x : cursorOffset.x, flipY ? -cursorOffset.y : cursorOffset.y);
            panel.position = pointer + offset * panel.lossyScale;
        }
    }
}
