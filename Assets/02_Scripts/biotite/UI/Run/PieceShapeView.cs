using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 툴팁 오른쪽 위에 기물이 차지하는 칸 모양을 작은 격자로 그린다
    public class PieceShapeView : MonoBehaviour
    {
        private const float CELL = 18f;   // 한 칸 크기 (UI 단위)
        private const float STEP = 20f;   // 칸과 칸 사이 간격을 더한 거리

        [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.08f);   // 감싸는 네모 안의 빈 칸
        private readonly List<Image> cells = new List<Image>();

        /// <summary>회전한 모양을 감싸는 네모에 차지하는 칸은 기물 색, 빈 칸은 어둡게 그린다.</summary>
        /// <param name="data">기물</param>
        /// <param name="rotation">시계 방향 90° 단계</param>
        public void Show(WagonPartData data, int rotation)
        {
            HashSet<Vector2Int> shape = new HashSet<Vector2Int>(data.GetCells(rotation));
            Vector2Int size = data.GetSize(rotation);
            ((RectTransform)transform).sizeDelta = (Vector2)size * STEP;
            while (cells.Count < size.x * size.y) cells.Add(CreateCell());
            for (int i = 0; i < cells.Count; i++)
            {
                bool used = i < size.x * size.y;
                cells[i].gameObject.SetActive(used);
                if (!used) continue;
                Vector2Int cell = new Vector2Int(i % size.x, i / size.x);
                cells[i].rectTransform.anchoredPosition = new Vector2(cell.x * STEP, -cell.y * STEP);
                cells[i].color = shape.Contains(cell) ? data.Color : emptyColor;
            }
        }

        /// <summary>칸 네모 하나를 만든다.</summary>
        /// <returns>만든 네모</returns>
        private Image CreateCell()
        {
            Image cell = new GameObject("Cell", typeof(RectTransform)).AddComponent<Image>();
            cell.raycastTarget = false;
            cell.rectTransform.SetParent(transform, false);
            cell.rectTransform.anchorMin = cell.rectTransform.anchorMax = cell.rectTransform.pivot = new Vector2(0f, 1f);
            cell.rectTransform.sizeDelta = Vector2.one * CELL;
            return cell;
        }
    }
}
