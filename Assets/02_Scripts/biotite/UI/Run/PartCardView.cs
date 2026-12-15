using System;
using System.Collections.Generic;
using DG.Tweening;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 부품 카드 한 장, 종족 색 바깥 선·문장·이름 배너와 그림·격자 모양·설명·표시(개수나 가격)를 그리고 클릭·끌기·마우스 올림을 알린다
    public class PartCardView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private const string LOCKED_TEXT = "아직 공개되지 않은 카드";

        [SerializeField] private Image frame;       // 카드 바탕 위 바깥 선
        [SerializeField] private Image emblem;      // 왼쪽 위 문장 원
        [SerializeField] private Image banner;      // 이름 배너

        [SerializeField] private TMP_Text kindText;    // 문장 안 카드 종류 한 글자
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text typeText;
        [SerializeField] private TMP_Text descText;
        [SerializeField] private TMP_Text badgeText;   // 그림 창 오른쪽 위 ×개수·가격
        [SerializeField] private CanvasGroup group;

        [SerializeField] private RectTransform shapeArea;   // 격자 모양을 그릴 곳
        [SerializeField] private Image icon;                // 부품 그림, 없으면 끈다
        private readonly List<Image> shapeCells = new List<Image>();
        private bool interactable = true;

        public WagonPartData Data { get; private set; }
        public int Tag { get; set; }   // 쓰는 쪽이 붙이는 번호 (창고 번호·진열 칸 번호)
        public RectTransform Rect => (RectTransform)transform;

        public event Action<PartCardView> OnClicked;
        public event Action<PartCardView> OnBeginDragged;
        public event Action<Vector2> OnDragged;                    // 포인터 화면 좌표
        public event Action<PartCardView, Vector2> OnEndDragged;
        public event Action<PartCardView> OnHoverEntered;
        public event Action<PartCardView> OnHoverExited;

        /// <summary>부품 카드를 그린다.</summary>
        /// <param name="data">부품</param>
        /// <param name="badge">오른쪽 위 표시, 없으면 빈 문자열</param>
        public void Show(WagonPartData data, string badge)
        {
            Data = data;
            Paint(FactionStyle.GetColor(data.Faction));
            kindText.text = EquipmentText.CardTypeName(data.Kind).Substring(0, 1);
            nameText.text = data.DisplayName;
            string summary = EquipmentText.PartSummary(data);
            int split = summary.IndexOf('\n');
            typeText.text = split < 0 ? summary : summary.Substring(0, split);
            descText.text = split < 0 ? string.Empty : summary.Substring(split + 1);
            badgeText.text = badge;
            icon.enabled = data.Icon != null;
            icon.sprite = data.Icon;
            DrawShape(data);
        }

        /// <summary>아직 없는 카드 자리를 종족 색의 잠긴 카드로 그린다.</summary>
        /// <param name="faction">자리의 종족</param>
        public void ShowLocked(EFaction faction)
        {
            Data = null;
            Paint(FactionStyle.GetColor(faction));
            kindText.text = "?";
            nameText.text = "???";
            typeText.text = string.Empty;
            descText.text = LOCKED_TEXT;
            badgeText.text = string.Empty;
            icon.enabled = false;
            foreach (Image cell in shapeCells) cell.gameObject.SetActive(false);
        }

        /// <summary>누를 수 있는지 정하고 못 누르면 흐리게 그린다.</summary>
        /// <param name="on">누를 수 있는지</param>
        public void SetInteractable(bool on)
        {
            interactable = on;
            group.alpha = on ? 1f : 0.45f;
        }

        /// <summary>카드를 서서히 투명하게 만든다.</summary>
        /// <param name="duration">걸리는 시간 (초)</param>
        /// <returns>투명해지는 트윈</returns>
        public Tween FadeOut(float duration)
        {
            return DOTween.To(() => group.alpha, value => group.alpha = value, 0f, duration);
        }

        /// <summary>끄는 동안 다른 카드·격자가 포인터를 받도록 레이캐스트를 끄거나 켠다.</summary>
        /// <param name="on">레이캐스트를 받을지</param>
        public void SetRaycast(bool on)
        {
            group.blocksRaycasts = on;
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

        /// <summary>끌지 않은 좌클릭이면 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (interactable && eventData.button == PointerEventData.InputButton.Left && !eventData.dragging) OnClicked?.Invoke(this);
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
