using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Prototype.Runner
{
    // 조립 창의 부품 칸 하나, 모양대로 색 칸을 깔고 아이콘·개수를 그리며 클릭·끌기·마우스 올림을 알린다
    public class PartDragCell : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text countLabel;
        private readonly List<Image> shapeCells = new List<Image>();
        private Color baseColor;

        public WagonPartData Data { get; private set; }
        public PlacedPart Placed { get; private set; }     // 격자에 놓인 자리면 그 자리, 창고 칸이면 null
        public int StorageIndex { get; private set; }      // 창고 칸이면 그 부품의 창고 번호
        public RectTransform Rect => (RectTransform)transform;

        public event Action<PartDragCell> OnClicked;   // 끌지 않고 좌클릭
        public event Action<PartDragCell> OnBeginDragged;
        public event Action<Vector2> OnDragged;                 // 포인터 화면 좌표
        public event Action<PartDragCell, Vector2> OnEndDragged;
        public event Action<PartDragCell> OnHoverEntered;
        public event Action<PartDragCell> OnHoverExited;

        /// <summary>부품과 자리·창고 번호·구석 글자를 받아 아이콘과 글자를 그린다.</summary>
        /// <param name="data">부품</param>
        /// <param name="placed">놓인 자리, 창고 칸이면 null</param>
        /// <param name="storageIndex">창고 번호, 놓인 자리면 -1</param>
        /// <param name="label">구석 글자 (창고 개수 "×2", 레벨 "Lv2" 등)</param>
        public void Show(WagonPartData data, PlacedPart placed, int storageIndex, string label)
        {
            Data = data;
            Placed = placed;
            StorageIndex = storageIndex;
            icon.enabled = data.Icon != null;
            icon.sprite = data.Icon;
            countLabel.text = label;
        }

        /// <summary>모양 칸을 부품 색으로 깔고 아이콘을 감싸는 크기 가운데에 둔다.</summary>
        /// <param name="cells">왼쪽 위가 0인 차지 칸</param>
        /// <param name="cellSize">칸 한 변 (UI 단위)</param>
        /// <param name="color">칸 색</param>
        public void SetShape(IReadOnlyList<Vector2Int> cells, float cellSize, Color color)
        {
            baseColor = color;
            for (int i = 0; i < cells.Count; i++)
            {
                if (shapeCells.Count <= i) CreateShapeCell();
                RectTransform rect = shapeCells[i].rectTransform;
                rect.gameObject.SetActive(true);
                rect.anchoredPosition = new Vector2(cells[i].x * cellSize + 1f, -cells[i].y * cellSize - 1f);
                rect.sizeDelta = Vector2.one * (cellSize - 2f);
                shapeCells[i].color = color;
            }
            for (int i = cells.Count; i < shapeCells.Count; i++) shapeCells[i].gameObject.SetActive(false);
            icon.rectTransform.sizeDelta = Vector2.one * cellSize * 0.8f;
        }

        /// <summary>칸과 아이콘에 색을 곱한다 (놓을 수 없으면 붉게).</summary>
        /// <param name="tint">곱할 색</param>
        public void SetTint(Color tint)
        {
            icon.color = tint;
            foreach (Image cell in shapeCells) cell.color = baseColor * tint;
        }

        /// <summary>모양 칸 하나를 왼쪽 위 기준으로 만든다.</summary>
        private void CreateShapeCell()
        {
            Image cell = new GameObject("ShapeCell", typeof(RectTransform)).AddComponent<Image>();
            cell.rectTransform.SetParent(transform, false);
            cell.rectTransform.SetAsFirstSibling();
            cell.rectTransform.anchorMin = cell.rectTransform.anchorMax = cell.rectTransform.pivot = new Vector2(0f, 1f);
            shapeCells.Add(cell);
        }

        /// <summary>끌지 않은 좌클릭을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging) OnClicked?.Invoke(this);
        }

        /// <summary>좌클릭 끌기 시작을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) OnBeginDragged?.Invoke(this);
        }

        /// <summary>끄는 중 포인터 위치를 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnDrag(PointerEventData eventData)
        {
            OnDragged?.Invoke(eventData.position);
        }

        /// <summary>끌기가 끝난 위치를 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnEndDrag(PointerEventData eventData)
        {
            OnEndDragged?.Invoke(this, eventData.position);
        }

        /// <summary>마우스가 올라왔음을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            OnHoverEntered?.Invoke(this);
        }

        /// <summary>마우스가 나갔음을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerExit(PointerEventData eventData)
        {
            OnHoverExited?.Invoke(this);
        }
    }
}
