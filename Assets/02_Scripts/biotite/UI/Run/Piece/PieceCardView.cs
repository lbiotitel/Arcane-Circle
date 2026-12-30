using System;
using System.Collections.Generic;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CastleSystem;

namespace UISystem
{
    // 기물 카드 하나, 등급 색 테두리 안에 종족·이름·칸 모양과 그림·소개·종류·칸 수를 그리고 가격은 카드 아래에 적으며, 클릭·끌기·마우스 올림을 알린다
    public class PieceCardView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public static readonly Vector2 Size = new Vector2(200f, 270f);   // 카드 크기 (UI 단위)

        private const float CELL = 56f;      // 한 칸 크기 (UI 단위), 모든 카드가 같아 큰 기물이 커 보인다
        private const float PLATE_SHADE = 0.55f;   // 그림이 보이도록 색 판을 어둡게 하는 비율
        private const float FLOOR_ALPHA = 0.35f;   // 앞면 그림 밑에 까는 바닥 판의 투명도
        private const float DISABLED_ALPHA = 0.4f;
        private static readonly Vector2 ArtArea = new Vector2(184f, 134f);   // 이름과 소개 사이 그림 자리
        private const float ART_CENTER = 21f;      // 카드 가운데에서 그림 자리 가운데까지 높이

        [SerializeField] private Image background;     // 포인터를 받는 카드 바탕
        [SerializeField] private Image frame;          // 등급 색 테두리
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text flavorText;  // 소개 글
        [SerializeField] private TMP_Text kindText;
        [SerializeField] private TMP_Text cellText;    // 차지하는 칸 수
        [SerializeField] private TMP_Text priceText;   // 카드 밖 아래에 적는 가격

        [SerializeField] private Image factionIcon;
        [SerializeField] private Image kindIcon;
        [SerializeField] private Sprite[] factionIcons;   // EFaction 값 순서
        [SerializeField] private Sprite[] kindIcons;      // EPieceKind 값 순서, 안 쓰는 값은 비운다

        [SerializeField] private RectTransform art;        // 칸 판과 그림을 담아 함께 줄이는 곳
        [SerializeField] private RectTransform cellRoot;   // 칸을 만들 곳
        [SerializeField] private Image icon;
        private readonly List<Image> cells = new List<Image>();   // 차지한 칸마다 까는 바닥 판

        [SerializeField] private RectTransform lockIcon;     // 상점에서 잠근 기물에만 켜는 자물쇠
        [SerializeField] private GameObject focusFrame;      // 패드로 고른 카드에만 켜는 테두리
        [SerializeField] private CanvasGroup group;
        private bool interactable = true;

        public PieceData Data { get; private set; }
        public int Tag { get; set; }   // 쓰는 쪽이 붙이는 번호 (창고 번호·진열 칸 번호)
        public bool IsInteractable => interactable;
        public RectTransform Rect => (RectTransform)transform;

        public event Action<PieceCardView> OnClicked;
        public event Action<PieceCardView> OnRightClicked;         // 못 누르는 카드에서도 알린다
        public event Action<PieceCardView> OnBeginDragged;
        public event Action<Vector2> OnDragged;                    // 포인터 화면 좌표
        public event Action<PieceCardView, Vector2> OnEndDragged;
        public event Action<PieceCardView> OnHoverEntered;
        public event Action<PieceCardView> OnHoverExited;

        #region 모양 그리기

        /// <summary>기물 카드를 그린다.</summary>
        /// <param name="data">기물</param>
        /// <param name="price">카드 아래 가격 글, 없으면 빈 글</param>
        public void Show(PieceData data, string price)
        {
            Data = data;
            nameText.text = data.DisplayName;
            flavorText.text = data.Flavor;
            kindText.text = data.IsTower ? EquipmentText.PieceTypeName(data) : EquipmentText.KindName(data.Kind);
            cellText.text = $"{data.GetCells(0).Count}칸";
            priceText.text = price;
            factionIcon.sprite = factionIcons[(int)data.Faction];
            kindIcon.sprite = kindIcons[(int)data.Kind];
            kindIcon.enabled = kindIcon.sprite != null;
            nameText.color = frame.color = data.IsTower ? FactionStyle.GetColor(data.Faction) : GradeStyle.GetColor(data.Grade);   // 타워는 등급이 없다
            DrawArt();
        }

        /// <summary>차지한 칸과 그 위에 솟은 앞면 그림을 그리고, 그림 자리를 넘으면 줄인다 (앞면 그림이 없으면 기물 그림).</summary>
        private void DrawArt()
        {
            IReadOnlyList<Vector2Int> shape = Data.GetCells(0);
            Vector2Int size = Data.GetSize(0);
            bool isFront = Data.BlockIcon != null;
            Vector2 drawn = new Vector2(size.x, isFront ? size.y + 1 : size.y) * CELL;   // 앞면 그림은 한 칸 위로 솟는다
            float scale = Mathf.Min(1f, ArtArea.x / drawn.x, ArtArea.y / drawn.y);
            art.sizeDelta = (Vector2)size * CELL;
            art.localScale = Vector3.one * scale;
            art.anchoredPosition = Vector2.up * (ART_CENTER - (drawn.y - art.sizeDelta.y) * scale * 0.5f);   // 솟은 높이까지 합쳐 가운데
            icon.sprite = isFront ? Data.BlockIcon : Data.Icon;
            icon.enabled = icon.sprite != null;
            icon.rectTransform.sizeDelta = isFront ? drawn : Vector2.one * (Mathf.Min(size.x, size.y) * CELL);
            icon.rectTransform.anchoredPosition = isFront ? Vector2.up * (CELL * 0.5f) : Vector2.zero;
            Color plate = Color.Lerp(Color.black, Data.Color, PLATE_SHADE);
            plate.a = isFront ? FLOOR_ALPHA : 1f;
            while (cells.Count < shape.Count) cells.Add(CreateCell());
            for (int i = 0; i < cells.Count; i++)
            {
                bool isUsed = i < shape.Count;
                cells[i].gameObject.SetActive(isUsed);
                if (!isUsed) continue;
                cells[i].rectTransform.anchoredPosition = new Vector2(shape[i].x * CELL, -shape[i].y * CELL);
                cells[i].color = plate;
            }
        }

        /// <summary>포인터를 받는 자리를 아래로 넓히거나 되돌린다 (패에서 카드가 펴질 때 포인터가 빠지지 않게).</summary>
        /// <param name="extra">아래로 넓힐 길이 (UI 단위)</param>
        public void ExtendDown(float extra)
        {
            background.raycastPadding = new Vector4(0f, -extra, 0f, 0f);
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
            cell.raycastTarget = false;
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
