using System;
using System.Collections.Generic;
using Items;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UISystem
{
    // 정리 화면의 전리품 칸 하나(획득 목록 칸 또는 가방 자리), 아이콘·개수를 그리고(가방 자리·고스트는 모양 칸마다 배경) 드래그·마우스 올림을 알린다
    public class LootDragCell : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image background;      // 칸 배경, 모양을 그리면 끄고 모양 칸마다 복제한다
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text countLabel;   // 2개 이상일 때만 "×n"
        private readonly List<RectTransform> shapeCells = new List<RectTransform>();   // 모양 칸마다 칸 경계로 잘라 내는 틀
        private readonly List<Image> shapeFrames = new List<Image>();                  // 틀 안의 배경, 이웃 칸 쪽으로 늘려 테두리를 숨긴다

        public LootData Loot { get; private set; }
        public BackpackItem Item { get; private set; }   // 가방 자리면 그 자리, 획득 목록 칸이면 null
        public RectTransform Rect => (RectTransform)transform;

        public event Action<LootDragCell> OnBeginDragged;
        public event Action<Vector2> OnDragged;               // 포인터 화면 좌표
        public event Action<LootDragCell, Vector2> OnEndDragged;
        public event Action<LootDragCell> OnHoverEntered;
        public event Action<LootDragCell> OnHoverExited;

        /// <summary>전리품과 개수를 그린다.</summary>
        /// <param name="loot">전리품</param>
        /// <param name="count">개수</param>
        /// <param name="item">가방 자리면 그 자리, 아니면 null</param>
        public void Show(LootData loot, int count, BackpackItem item)
        {
            Loot = loot;
            Item = item;
            icon.sprite = loot.Icon;
            countLabel.text = count > 1 ? $"×{count}" : string.Empty;
        }

        /// <summary>배경을 끄고 모양 칸마다 배경을 깔되, 이웃 칸과 맞닿은 쪽 테두리는 잘라 하나로 이어 보이게 한다 (피벗 왼쪽 위 기준).</summary>
        /// <param name="cells">차지하는 칸</param>
        /// <param name="cellSize">칸 한 변 (UI 단위)</param>
        public void SetShape(IReadOnlyList<Vector2Int> cells, float cellSize)
        {
            background.enabled = false;
            Vector4 border = background.sprite.border / (background.pixelsPerUnit * background.pixelsPerUnitMultiplier);   // 왼·아래·오른·위 테두리 두께 (UI 단위)
            for (int i = 0; i < cells.Count; i++)
            {
                if (shapeCells.Count <= i) CreateShapeCell();
                RectTransform rect = shapeCells[i];
                rect.gameObject.SetActive(true);
                rect.anchoredPosition = new Vector2(cells[i].x * cellSize, -cells[i].y * cellSize);
                rect.sizeDelta = Vector2.one * cellSize;
                RectTransform frame = shapeFrames[i].rectTransform;
                frame.offsetMin = new Vector2(Contains(cells, cells[i] + Vector2Int.left) ? -border.x : 0f, Contains(cells, cells[i] + Vector2Int.up) ? -border.y : 0f);   // 칸 좌표는 y가 아래라 up(0,1)이 아래 칸
                frame.offsetMax = new Vector2(Contains(cells, cells[i] + Vector2Int.right) ? border.z : 0f, Contains(cells, cells[i] + Vector2Int.down) ? border.w : 0f);
            }
            for (int i = cells.Count; i < shapeCells.Count; i++) shapeCells[i].gameObject.SetActive(false);
        }

        /// <summary>칸 목록에 그 칸이 있는지 확인한다.</summary>
        /// <param name="cells">칸 목록</param>
        /// <param name="cell">찾을 칸</param>
        /// <returns>있는지</returns>
        private static bool Contains(IReadOnlyList<Vector2Int> cells, Vector2Int cell)
        {
            for (int i = 0; i < cells.Count; i++) if (cells[i] == cell) return true;
            return false;
        }

        /// <summary>아이콘과 모양 칸 색을 바꾼다 (드래그 고스트의 놓기 가능 표시).</summary>
        /// <param name="color">색</param>
        public void SetTint(Color color)
        {
            icon.color = color;
            foreach (Image frame in shapeFrames) frame.color = color;
        }

        /// <summary>칸 경계로 잘라 내는 틀과 그 안의 배경 하나를 맨 뒤에 만든다.</summary>
        private void CreateShapeCell()
        {
            RectTransform cell = new GameObject("ShapeCell", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            cell.gameObject.layer = gameObject.layer;
            cell.SetParent(transform, false);
            cell.SetAsFirstSibling();
            cell.anchorMin = cell.anchorMax = cell.pivot = new Vector2(0f, 1f);

            Image frame = new GameObject("Frame", typeof(RectTransform)).AddComponent<Image>();
            frame.gameObject.layer = gameObject.layer;
            frame.rectTransform.SetParent(cell, false);
            frame.rectTransform.anchorMin = Vector2.zero;
            frame.rectTransform.anchorMax = Vector2.one;
            frame.sprite = background.sprite;
            frame.type = background.type;
            frame.pixelsPerUnitMultiplier = background.pixelsPerUnitMultiplier;
            frame.raycastTarget = background.raycastTarget;

            shapeCells.Add(cell);
            shapeFrames.Add(frame);
        }

        /// <summary>드래그 시작을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) OnBeginDragged?.Invoke(this);
        }

        /// <summary>드래그 중 포인터 위치를 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnDrag(PointerEventData eventData)
        {
            OnDragged?.Invoke(eventData.position);
        }

        /// <summary>드래그를 놓은 위치를 알린다.</summary>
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
