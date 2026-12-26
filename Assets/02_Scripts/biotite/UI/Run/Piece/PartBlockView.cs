using System;
using System.Collections.Generic;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 기물 블록 하나, 칸 모양 바닥 판에 앞면 그림(없으면 기물 그림)과 등급 색 줄·표시(가격이나 개수)를 그리고 클릭·끌기·마우스 올림을 알린다
    public class PartBlockView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private const float CELL = 64f;      // 한 칸 크기 (UI 단위), 모든 블록이 같다
        private const float PLATE_SHADE = 0.55f;   // 그림이 보이도록 색 판을 어둡게 하는 비율
        private const float FLOOR_ALPHA = 0.35f;   // 앞면 그림 밑에 까는 바닥 판의 투명도
        private const float DISABLED_ALPHA = 0.4f;
        private const float OVER_BADGE_SCALE = 0.85f;   // 3D 기물 위에 겹칠 때 표시 글자의 크기 비율

        [SerializeField] private RectTransform cellRoot;   // 칸을 만들 곳
        private readonly List<Image> cells = new List<Image>();   // 차지한 칸마다 포인터를 받는 바닥 판

        [SerializeField] private Image icon;
        [SerializeField] private Image gradeLine;      // 블록 바로 아래 등급 색 줄
        [SerializeField] private TMP_Text badgeText;   // 등급 줄 아래 가격·개수
        [SerializeField] private RectTransform badgePlate;   // 3D 기물 위에 겹칠 때만 켜는 글자 뒤 어두운 판
        [SerializeField] private RectTransform lockIcon;     // 상점에서 잠근 기물에만 켜는 자물쇠
        [SerializeField] private GameObject focusFrame;      // 패드로 고른 블록에만 켜는 테두리
        [SerializeField] private CanvasGroup group;
        private bool interactable = true;

        public WagonPartData Data { get; private set; }
        public int Tag { get; set; }   // 쓰는 쪽이 붙이는 번호 (창고 번호·진열 칸 번호)
        public bool IsInteractable => interactable;
        public RectTransform Rect => (RectTransform)transform;

        public event Action<PartBlockView> OnClicked;
        public event Action<PartBlockView> OnRightClicked;         // 못 누르는 블록에서도 알린다
        public event Action<PartBlockView> OnBeginDragged;
        public event Action<Vector2> OnDragged;                    // 포인터 화면 좌표
        public event Action<PartBlockView, Vector2> OnEndDragged;
        public event Action<PartBlockView> OnHoverEntered;
        public event Action<PartBlockView> OnHoverExited;

        #region 모양 그리기

        /// <summary>기물 블록을 그린다.</summary>
        /// <param name="data">기물</param>
        /// <param name="badge">블록 아래 표시, 없으면 빈 문자열</param>
        public void Show(WagonPartData data, string badge)
        {
            Data = data;
            badgeText.text = badge;
            gradeLine.color = data.IsTower ? FactionStyle.GetColor(data.Faction) : GradeStyle.GetColor(data.Grade);   // 타워는 등급이 없다
            SetRotation(0);
        }

        /// <summary>회전한 모양으로 칸과 그림을 다시 놓는다 (앞면 그림은 돌리지 않은 모양에만 쓰고, 돌리면 기물 그림을 쓴다).</summary>
        /// <param name="rotation">시계 방향 90° 단계</param>
        public void SetRotation(int rotation)
        {
            IReadOnlyList<Vector2Int> shape = Data.GetCells(rotation);
            Vector2Int size = Data.GetSize(rotation);
            bool front = rotation == 0 && Data.BlockIcon != null;
            Rect.sizeDelta = (Vector2)size * CELL;
            icon.sprite = front ? Data.BlockIcon : Data.Icon;
            icon.enabled = icon.sprite != null;
            icon.rectTransform.sizeDelta = front ? new Vector2(size.x, size.y + 1) * CELL : Vector2.one * (Mathf.Min(size.x, size.y) * CELL);
            icon.rectTransform.anchoredPosition = front ? Vector2.up * (CELL * 0.5f) : Vector2.zero;   // 솟은 높이만큼 한 칸 위로
            Color plate = Color.Lerp(Color.black, Data.Color, PLATE_SHADE);
            plate.a = front ? FLOOR_ALPHA : 1f;
            while (cells.Count < shape.Count) cells.Add(CreateCell());
            for (int i = 0; i < cells.Count; i++)
            {
                bool used = i < shape.Count;
                cells[i].gameObject.SetActive(used);
                if (!used) continue;
                cells[i].rectTransform.anchoredPosition = new Vector2(shape[i].x * CELL, -shape[i].y * CELL);
                cells[i].color = plate;
            }
        }

        /// <summary>판·그림·등급 줄을 숨기고 어두운 판 위의 표시만 남긴다 (포인터는 그대로 칸 모양에서 받는다).</summary>
        public void ShowBadgeOnly()
        {
            icon.enabled = false;
            gradeLine.enabled = false;
            badgePlate.gameObject.SetActive(true);
            foreach (Image cell in cells) cell.color = Color.clear;
        }

        /// <summary>3D 기물 위에 겹치도록 화면 자리와 크기를 맞춘다 (표시 글자 크기는 칸과 상관없이 같다).</summary>
        /// <param name="screenPosition">기물 가운데 화면 좌표</param>
        /// <param name="cellPixels">화면에 보이는 한 칸의 픽셀 크기</param>
        public void PlaceOver(Vector2 screenPosition, float cellPixels)
        {
            Rect.position = screenPosition;
            Rect.localScale = Vector3.one * (cellPixels / (CELL * Rect.parent.lossyScale.x));
            badgeText.rectTransform.localScale = Vector3.one * (OVER_BADGE_SCALE / Rect.localScale.x);
            badgePlate.localScale = badgeText.rectTransform.localScale;
            lockIcon.localScale = badgeText.rectTransform.localScale;
        }

        /// <summary>자물쇠를 켜거나 끈다.</summary>
        /// <param name="visible">켤지</param>
        public void ShowLock(bool visible)
        {
            lockIcon.gameObject.SetActive(visible);
        }

        /// <summary>패드로 고른 테두리를 켜거나 끈다.</summary>
        /// <param name="visible">켤지</param>
        public void ShowFocus(bool visible)
        {
            focusFrame.SetActive(visible);
        }

        /// <summary>칸 판 하나를 만든다.</summary>
        /// <returns>만든 판</returns>
        private Image CreateCell()
        {
            Image cell = new GameObject("Cell", typeof(RectTransform)).AddComponent<Image>();
            cell.rectTransform.SetParent(cellRoot, false);
            cell.rectTransform.anchorMin = cell.rectTransform.anchorMax = cell.rectTransform.pivot = new Vector2(0f, 1f);
            cell.rectTransform.sizeDelta = Vector2.one * CELL;
            return cell;
        }

        #endregion

        #region 입력 켜고 끄기

        /// <summary>누를 수 있는지 정하고 못 누르면 흐리게 그린다.</summary>
        /// <param name="on">누를 수 있는지</param>
        public void SetInteractable(bool on)
        {
            interactable = on;
            group.alpha = on ? 1f : DISABLED_ALPHA;
        }

        /// <summary>끄는 동안 뒤의 UI가 포인터를 받도록 레이캐스트를 끄거나 켠다.</summary>
        /// <param name="on">레이캐스트를 받을지</param>
        public void SetRaycast(bool on)
        {
            group.blocksRaycasts = on;
        }

        #endregion

        #region 마우스 입력

        /// <summary>끌지 않은 좌클릭이나 우클릭이면 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (interactable && eventData.button == PointerEventData.InputButton.Left && !eventData.dragging) OnClicked?.Invoke(this);
            else if (eventData.button == PointerEventData.InputButton.Right) OnRightClicked?.Invoke(this);
        }

        /// <summary>좌클릭 끌기 시작을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (interactable && eventData.button == PointerEventData.InputButton.Left) OnBeginDragged?.Invoke(this);
        }

        /// <summary>끄는 포인터 위치를 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnDrag(PointerEventData eventData)
        {
            OnDragged?.Invoke(eventData.position);
        }

        /// <summary>놓은 위치를 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnEndDrag(PointerEventData eventData)
        {
            OnEndDragged?.Invoke(this, eventData.position);
        }

        /// <summary>마우스가 올라왔음을 알린다 (패드를 쓰는 동안 멈춰 있는 커서는 무시한다).</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Managers.Input.IsPad) OnHoverEntered?.Invoke(this);
        }

        /// <summary>마우스가 나갔음을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerExit(PointerEventData eventData)
        {
            OnHoverExited?.Invoke(this);
        }

        #endregion
    }
}
