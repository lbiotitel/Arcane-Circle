using Items;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UISystem
{
    // 모든 아이템 공통 툴팁, 이름·등급·설명·가격을 그리고 마우스를 따라간다. 종류별 툴팁은 Draw를 덮어쓴다
    public class ItemTooltipUI : UIBase
    {
        [SerializeField] private RectTransform panel;   // 마우스를 따라가는 툴팁 본체
        [SerializeField] private Vector2 cursorOffset = new Vector2(20f, -20f);

        [SerializeField] private Text nameText;
        [SerializeField] private Text gradeText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text priceText;

        /// <summary>아이템 정보를 그리고 마우스 옆에 놓는다.</summary>
        /// <param name="data">보여 줄 아이템</param>
        public void OpenUI(ItemData data)
        {
            Draw(data);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            FollowPointer();
        }

        /// <summary>열려 있는 동안 마우스를 따라간다.</summary>
        private void Update()
        {
            FollowPointer();
        }

        /// <summary>모든 아이템에 공통인 이름·등급·설명·가격을 그린다.</summary>
        /// <param name="data">보여 줄 아이템</param>
        protected virtual void Draw(ItemData data)
        {
            Color gradeColor = GradeStyle.GetColor(data.Grade);
            nameText.text = string.IsNullOrEmpty(data.DisplayName) ? data.name : data.DisplayName;
            nameText.color = gradeColor;
            gradeText.text = GradeStyle.GetName(data.Grade);
            gradeText.color = gradeColor;
            descriptionText.text = data.Description;
            descriptionText.gameObject.SetActive(!string.IsNullOrEmpty(data.Description));
            priceText.text = $"가격 {data.Price} G";
        }

        /// <summary>마우스 옆에 놓고, 화면 밖으로 나가면 반대쪽으로 뒤집는다.</summary>
        private void FollowPointer()
        {
            if (Mouse.current == null)
            {
                return;
            }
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
