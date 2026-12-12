using Items;
using TMPro;
using UnityEngine;

namespace UISystem
{
    // 모든 아이템 공통 툴팁, 이름·등급·설명·가격(전리품이면 차지하는 칸·최대 쌓는 개수)을 그린다. 종류별 툴팁은 Draw를 덮어쓴다
    public class ItemTooltipUI : TooltipUI
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text priceText;

        /// <summary>아이템 정보를 그리고 마우스 옆에 놓는다.</summary>
        /// <param name="data">보여 줄 아이템</param>
        public void OpenUI(ItemData data)
        {
            Draw(data);
            Place();
        }

        /// <summary>모든 아이템에 공통인 이름·등급·설명·가격을 그리고, 전리품이면 가격 줄에 차지하는 칸과 최대 쌓는 개수를 붙인다. 등급 글자만 등급 색으로 칠한다.</summary>
        /// <param name="data">보여 줄 아이템</param>
        protected virtual void Draw(ItemData data)
        {
            nameText.text = string.IsNullOrEmpty(data.DisplayName) ? data.name : data.DisplayName;
            gradeText.text = GradeStyle.GetName(data.Grade);
            gradeText.color = GradeStyle.GetColor(data.Grade);
            descriptionText.text = data.Description;
            descriptionText.gameObject.SetActive(!string.IsNullOrEmpty(data.Description));
            priceText.text = data is LootData loot ? $"가격 {data.Price} G · {loot.Size.x}×{loot.Size.y}칸 · 최대 {loot.MaxStack}개까지 쌓임" : $"가격 {data.Price} G";
        }
    }
}
