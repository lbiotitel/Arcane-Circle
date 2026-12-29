using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CastleSystem;

namespace UISystem
{
    // 툴팁 오른쪽 위에 기물이 차지하는 칸과 효과가 닿는 칸을 작은 격자로 그린다
    public class PieceShapeView : MonoBehaviour
    {
        private const float MAX_STEP = 20f;   // 칸과 칸 사이 거리의 최대 (UI 단위)
        private const float MAX_SIZE = 90f;   // 격자가 커져도 글을 가리지 않는 한 변의 최대
        private const float GAP = 2f;         // 칸 사이 간격
        private const float RIM = 3f;         // 범위가 있을 때 기물 칸에 두르는 테두리 두께

        [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.08f);   // 격자 안의 빈 칸
        [SerializeField] private Color reachColor = new Color(0.4f, 1f, 0.45f, 0.6f);   // 효과가 닿는 칸, 조립판과 같은 초록

        [SerializeField] private Sprite starSprite;   // 별 칸에 얹는 그림

        private readonly List<Image> cells = new List<Image>();   // 칸 바탕
        private readonly List<Image> cores = new List<Image>();   // 바탕 안쪽의 기물 색
        private readonly List<Image> stars = new List<Image>();   // 바탕 위의 별

        /// <summary>차지하는 칸은 기물 색, 효과가 닿는 칸은 초록, 나머지는 어둡게 그리고 별 칸에 별을 얹는다 (범위가 있으면 기물 칸에 흰 테두리, 그 칸에도 닿으면 초록 테두리).</summary>
        /// <param name="account">기물의 효과 통장, 아직 안 놓은 기물이면 빈 통장</param>
        public void Show(EffectAccount account)
        {
            PlacedPart part = account.Part;
            HashSet<Vector2Int> shape = new HashSet<Vector2Int>(part.Cells);
            HashSet<Vector2Int> reach = new HashSet<Vector2Int>(PieceLinks.Reach(part));
            HashSet<Vector2Int> starred = new HashSet<Vector2Int>(part.Stars);
            Vector2Int min = Vector2Int.zero;
            Vector2Int max = part.Data.GetSize(part.Rotation) - Vector2Int.one;
            foreach (Vector2Int cell in reach)
            {
                min = Vector2Int.Min(min, cell);
                max = Vector2Int.Max(max, cell);
            }
            Vector2Int size = max - min + Vector2Int.one;
            float step = Mathf.Min(MAX_STEP, Mathf.Floor(MAX_SIZE / Mathf.Max(size.x, size.y)));
            ((RectTransform)transform).sizeDelta = (Vector2)size * step;
            while (cells.Count < size.x * size.y) AddCell();
            for (int i = 0; i < cells.Count; i++)
            {
                bool used = i < size.x * size.y;
                cells[i].gameObject.SetActive(used);
                if (!used) continue;
                Vector2Int cell = min + new Vector2Int(i % size.x, i / size.x);
                bool filled = shape.Contains(cell);
                bool reached = reach.Contains(cell);
                cells[i].rectTransform.anchoredPosition = new Vector2(i % size.x, -(i / size.x)) * step;
                cells[i].rectTransform.sizeDelta = Vector2.one * (step - GAP);
                cells[i].color = reached ? reachColor : !filled ? emptyColor : reach.Count > 0 ? Color.white : part.Data.Color;
                cores[i].gameObject.SetActive(filled && reach.Count > 0);
                cores[i].color = part.Data.Color;
                stars[i].gameObject.SetActive(starred.Contains(cell));
            }
        }

        /// <summary>칸 바탕과 그 안쪽 네모, 별을 하나씩 만든다.</summary>
        private void AddCell()
        {
            Image cell = CreateImage(transform);
            cell.rectTransform.anchorMin = cell.rectTransform.anchorMax = cell.rectTransform.pivot = new Vector2(0f, 1f);
            cells.Add(cell);
            cores.Add(CreateInner(cell.transform, RIM));
            Image star = CreateInner(cell.transform, 0f);
            star.sprite = starSprite;
            stars.Add(star);
        }

        /// <summary>칸을 채우는 그림 하나를 만든다.</summary>
        /// <param name="cell">칸 바탕</param>
        /// <param name="margin">칸 가장자리에서 띄울 두께</param>
        /// <returns>만든 그림</returns>
        private static Image CreateInner(Transform cell, float margin)
        {
            Image image = CreateImage(cell);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = Vector2.one * margin;
            image.rectTransform.offsetMax = -Vector2.one * margin;
            return image;
        }

        /// <summary>네모 그림 하나를 만든다.</summary>
        /// <param name="parent">붙일 곳</param>
        /// <returns>만든 네모</returns>
        private static Image CreateImage(Transform parent)
        {
            Image image = new GameObject("Cell", typeof(RectTransform)).AddComponent<Image>();
            image.raycastTarget = false;
            image.rectTransform.SetParent(parent, false);
            return image;
        }
    }
}
