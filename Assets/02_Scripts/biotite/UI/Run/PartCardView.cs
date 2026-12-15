using System.Collections.Generic;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 부품 카드 한 장, 등급 색 바깥 선·종족 색 문장·이름 배너와 그림·격자 모양·설명을 그린다
    public class PartCardView : MonoBehaviour
    {
        [SerializeField] private Image frame;       // 카드 바탕 위 바깥 선
        [SerializeField] private Image emblem;      // 왼쪽 위 문장 원
        [SerializeField] private Image banner;      // 이름 배너

        [SerializeField] private TMP_Text kindText;    // 문장 안 카드 종류 한 글자
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text typeText;
        [SerializeField] private TMP_Text descText;

        [SerializeField] private RectTransform shapeArea;   // 격자 모양을 그릴 곳
        [SerializeField] private Image icon;                // 부품 그림, 없으면 끈다
        private readonly List<Image> shapeCells = new List<Image>();

        /// <summary>부품 카드를 그린다.</summary>
        /// <param name="data">부품</param>
        public void Show(WagonPartData data)
        {
            Paint(FactionStyle.GetColor(data.Faction));
            if (data.Kind != EWagonPartKind.Castle) frame.color = GradeStyle.GetColor(data.Grade);   // 성은 등급이 없다
            kindText.text = EquipmentText.CardTypeName(data.Kind).Substring(0, 1);
            nameText.text = data.DisplayName;
            string summary = EquipmentText.PartSummary(data);
            int split = summary.IndexOf('\n');
            typeText.text = split < 0 ? summary : summary.Substring(0, split);
            descText.text = split < 0 ? string.Empty : summary.Substring(split + 1);
            icon.enabled = data.Icon != null;
            icon.sprite = data.Icon;
            DrawShape(data);
        }

        /// <summary>바깥 선·문장·배너를 종족 색으로 물들이고 종류 글을 밝은 색으로 쓴다.</summary>
        /// <param name="color">종족 색</param>
        private void Paint(Color color)
        {
            frame.color = color;
            emblem.color = color;
            banner.color = color;
            typeText.color = Color.Lerp(color, Color.white, 0.55f);
        }

        /// <summary>격자 모양을 모양 칸 크기에 맞춰 작은 칸으로 그린다.</summary>
        /// <param name="data">부품</param>
        private void DrawShape(WagonPartData data)
        {
            IReadOnlyList<Vector2Int> cells = data.GetCells(0);
            Vector2Int size = data.GetSize(0);
            Vector2 area = shapeArea.rect.size;
            float cell = Mathf.Min(area.x / size.x, area.y / size.y);
            Vector2 origin = new Vector2(-size.x * cell * 0.5f, size.y * cell * 0.5f);
            for (int i = 0; i < cells.Count; i++)
            {
                if (shapeCells.Count <= i) shapeCells.Add(CreateShapeCell());
                RectTransform rect = shapeCells[i].rectTransform;
                rect.gameObject.SetActive(true);
                rect.anchoredPosition = origin + new Vector2(cells[i].x * cell + 1f, -cells[i].y * cell - 1f);
                rect.sizeDelta = Vector2.one * (cell - 2f);
                shapeCells[i].color = data.Color;
            }
            for (int i = cells.Count; i < shapeCells.Count; i++) shapeCells[i].gameObject.SetActive(false);
        }

        /// <summary>모양 칸 하나를 만든다.</summary>
        /// <returns>만든 칸</returns>
        private Image CreateShapeCell()
        {
            Image cell = new GameObject("ShapeCell", typeof(RectTransform)).AddComponent<Image>();
            cell.raycastTarget = false;
            cell.rectTransform.SetParent(shapeArea, false);
            cell.rectTransform.SetAsFirstSibling();
            cell.rectTransform.anchorMin = cell.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            cell.rectTransform.pivot = new Vector2(0f, 1f);
            return cell;
        }
    }
}
