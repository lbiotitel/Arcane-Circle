using System.Collections.Generic;
using Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 모든 아이템 공통 툴팁, 이름·등급·설명·가격을 그리고 전리품이면 최대 쌓는 개수와 가방에서 차지하는 모양을 칸 그림으로 보인다. 종류별 툴팁은 Draw를 덮어쓴다
    public class ItemTooltipUI : TooltipUI
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text priceText;

        [SerializeField] private LayoutElement shapeRoot;     // 전리품 모양 그림 자리, 패널 오른쪽 위에 붙고 크기는 모양에 맞춘다
        [SerializeField] private Image shapeCellTemplate;     // 꺼 둔 모양 칸 템플릿
        [SerializeField] private float shapeCellSize = 14f;   // 모양 칸 한 변
        [SerializeField] private float shapeSpacing = 2f;     // 모양 칸 사이 간격
        private readonly List<Image> shapeCells = new List<Image>();

        /// <summary>아이템 정보를 그리고 마우스 옆에 놓는다.</summary>
        /// <param name="data">보여 줄 아이템</param>
        public void OpenUI(ItemData data)
        {
            Draw(data);
            Place();
        }

        /// <summary>모든 아이템에 공통인 이름·등급·설명·가격을 그리고, 전리품이면 가격 줄에 최대 쌓는 개수를 붙이고 모양을 그린다. 등급 글자만 등급 색으로 칠한다.</summary>
        /// <param name="data">보여 줄 아이템</param>
        protected virtual void Draw(ItemData data)
        {
            nameText.text = string.IsNullOrEmpty(data.DisplayName) ? data.name : data.DisplayName;
            gradeText.text = GradeStyle.GetName(data.Grade);
            gradeText.color = GradeStyle.GetColor(data.Grade);
            descriptionText.text = data.Description;
            descriptionText.gameObject.SetActive(!string.IsNullOrEmpty(data.Description));
            LootData loot = data as LootData;
            priceText.text = loot != null ? $"가격 {data.Price} G · 최대 {loot.MaxStack}개까지 쌓임" : $"가격 {data.Price} G";
            DrawShape(loot);
        }

        /// <summary>전리품이면 가방에서 차지하는 칸을 작은 칸으로 그리고, 아니면 모양 자리를 숨긴다.</summary>
        /// <param name="loot">전리품, 아니면 null</param>
        private void DrawShape(LootData loot)
        {
            shapeRoot.gameObject.SetActive(loot != null);
            if (loot == null) return;
            float step = shapeCellSize + shapeSpacing;
            IReadOnlyList<Vector2Int> cells = loot.GetCells(0);
            for (int i = 0; i < cells.Count; i++)
            {
                if (shapeCells.Count <= i) shapeCells.Add(Instantiate(shapeCellTemplate, shapeRoot.transform));
                RectTransform rect = shapeCells[i].rectTransform;
                shapeCells[i].gameObject.SetActive(true);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(cells[i].x * step, -cells[i].y * step);
                rect.sizeDelta = Vector2.one * shapeCellSize;
            }
            for (int i = cells.Count; i < shapeCells.Count; i++) shapeCells[i].gameObject.SetActive(false);
            ((RectTransform)shapeRoot.transform).sizeDelta = (Vector2)loot.Size * step - Vector2.one * shapeSpacing;   // 오른쪽 위에 붙도록 모양 크기에 맞춘다
        }
    }
}
