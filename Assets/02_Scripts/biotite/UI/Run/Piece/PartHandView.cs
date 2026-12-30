using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CastleSystem;

namespace UISystem
{
    // 창고 카드 패, 카드를 부채꼴로 들고 마우스를 올리면 툴팁을 띄우며, 끄는 카드는 숨기고(3D 모형이 대신 보인다) 기물을 넣을 창고 자리를 보인다
    public class PartHandView : MonoBehaviour
    {
        private const float CARD_SCALE = 0.8f;        // 패에 든 카드 크기
        private const float HOVER_SCALE = 1f;         // 마우스를 올린 카드 크기
        private const float ANGLE_PER_CARD = 4f;      // 카드가 한 장 늘 때마다 더 휘는 각도
        private const float MAX_ANGLE = 30f;          // 양 끝 카드 사이의 최대 각도
        private const int FLAT_COUNT = 2;             // 이만큼까지는 곧게 든다
        private const float HOVER_MARGIN = 30f;       // 올린 카드가 펴질 때 아래로 더 받는 포인터 자리

        [SerializeField] private PieceCardView cardPrefab;
        [SerializeField, Min(0f)] private float spacing = 10f;        // 카드 사이 빈 간격 (UI 단위)
        [SerializeField, Min(100f)] private float maxWidth = 960f;   // 카드가 많으면 이 폭 안에서 겹친다
        [SerializeField, Min(1f)] private float followSpeed = 16f;    // 제자리로 따라가는 빠르기
        [SerializeField] private PartInfoTooltip tooltip;

        [SerializeField] private Image dropZone;      // 끄는 기물을 놓으면 창고로 가는 자리
        [SerializeField] private TMP_Text dropText;   // 자리 위에 뜨는 안내 글
        [SerializeField] private Color dropIdleColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] private Color dropHoverColor = new Color(0.55f, 1f, 0.6f, 0.9f);

        private readonly List<PieceCardView> cards = new List<PieceCardView>();
        private int shownCount;
        public IReadOnlyList<PieceCardView> Cards => cards;   // 꺼진 카드 포함
        private PieceCardView hovered;
        private PieceCardView dragged;

        public event Action<PieceCardView> OnCardBeginDragged;
        public event Action<Vector2> OnCardDragged;                  // 포인터 화면 좌표
        public event Action<PieceCardView, Vector2> OnCardEndDragged;
        public event Action<PieceData> OnCardHovered;            // 마우스를 올린 카드의 기물, 벗어나면 null

        #region 카드 보여 주기

        /// <summary>패의 index번째 카드를 켜서 돌려준다 (모자라면 만든다).</summary>
        /// <param name="index">카드 번호</param>
        /// <returns>켠 카드</returns>
        public PieceCardView Get(int index)
        {
            while (cards.Count <= index) cards.Add(CreateCard());
            cards[index].gameObject.SetActive(true);
            return cards[index];
        }

        /// <summary>count번째부터 남은 카드를 끈다.</summary>
        /// <param name="count">켜 둘 카드 수</param>
        public void HideFrom(int count)
        {
            shownCount = count;
            for (int i = count; i < cards.Count; i++) cards[i].gameObject.SetActive(false);
            SetHovered(null);
            tooltip.Hide();
        }

        /// <summary>카드를 만들고 이벤트를 붙인다.</summary>
        /// <returns>만든 카드</returns>
        private PieceCardView CreateCard()
        {
            PieceCardView card = Instantiate(cardPrefab, transform);
            card.transform.localPosition = Vector3.zero;
            card.OnBeginDragged += HandleBeginDrag;
            card.OnDragged += HandleDrag;
            card.OnEndDragged += HandleEndDrag;
            card.OnHoverEntered += HandleHoverEntered;
            card.OnHoverExited += HandleHoverExited;
            return card;
        }

        #endregion

        #region 내려놓는 자리

        /// <summary>끄는 동안 창고 자리를 보이고, 포인터가 위에 있으면 밝히며 안내 글을 띄운다.</summary>
        /// <param name="visible">보일지</param>
        /// <param name="hovered">포인터가 위에 있는지</param>
        public void ShowDropZone(bool visible, bool hovered)
        {
            dropZone.gameObject.SetActive(visible);
            dropZone.color = hovered ? dropHoverColor : dropIdleColor;
            dropText.gameObject.SetActive(hovered);
        }

        /// <summary>화면 좌표가 창고 자리 위인지 확인한다.</summary>
        /// <param name="screenPosition">화면 좌표</param>
        /// <returns>창고 자리 위인지</returns>
        public bool IsOverDropZone(Vector2 screenPosition)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(dropZone.rectTransform, screenPosition);
        }

        #endregion

        #region 패드로 고르기

        public Vector2 DropPosition => dropZone.rectTransform.TransformPoint(dropZone.rectTransform.rect.center);   // 창고 자리 가운데 화면 좌표

        /// <summary>고른 카드에 테두리와 툴팁을 띄우고 나머지는 끈다.</summary>
        /// <param name="target">고른 카드, 없으면 null</param>
        public void Focus(PieceCardView target)
        {
            foreach (PieceCardView card in cards) card.ShowFocus(card == target);
            if (hovered != null) HandleHoverExited(hovered);
            if (target != null) HandleHoverEntered(target);
        }

        /// <summary>든 카드를 숨기고 먼저 든 카드는 되돌린다.</summary>
        /// <param name="target">든 카드, 없으면 null</param>
        public void SetHeld(PieceCardView target)
        {
            if (dragged != null) dragged.transform.localScale = Vector3.one * CARD_SCALE;
            dragged = target;
            if (dragged != null) dragged.transform.localScale = Vector3.zero;
        }

        #endregion

        #region 매 프레임과 정리

        /// <summary>카드를 부채꼴 자리로 부드럽게 옮기고, 올린 카드는 바닥을 맞춘 채 바로 세워 키운다 (끄는 카드는 둔다).</summary>
        private void Update()
        {
            float step = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
            for (int i = 0; i < shownCount; i++)
            {
                PieceCardView card = cards[i];
                if (card == dragged) continue;
                bool isHovered = card == hovered;
                float scale = isHovered ? HOVER_SCALE : CARD_SCALE;
                Vector2 position = FindPlace(i, shownCount, maxWidth, spacing, out float angle);
                if (isHovered) position.y = PieceCardView.Size.y * scale * 0.5f;
                Quaternion rotation = Quaternion.Euler(0f, 0f, isHovered ? 0f : angle);
                card.transform.localPosition = Vector3.Lerp(card.transform.localPosition, position, step);
                card.transform.localRotation = Quaternion.Slerp(card.transform.localRotation, rotation, step);
                card.transform.localScale = Vector3.Lerp(card.transform.localScale, Vector3.one * scale, step);
            }
        }

        /// <summary>부채꼴에서 카드 한 장의 자리를 구한다: 장수가 늘수록 겹치고 더 휜다.</summary>
        /// <param name="index">왼쪽부터 몇 번째인지 (0부터)</param>
        /// <param name="count">카드 수</param>
        /// <param name="maxWidth">패의 최대 폭</param>
        /// <param name="spacing">겹치지 않을 때 카드 사이 간격</param>
        /// <param name="angle">카드가 기우는 각도 (왼쪽이 양수)</param>
        /// <returns>카드 가운데 (패 바닥 가운데 기준)</returns>
        public static Vector2 FindPlace(int index, int count, float maxWidth, float spacing, out float angle)
        {
            Vector2 size = PieceCardView.Size * CARD_SCALE;
            float half = Mathf.Min((count - 1) * (size.x + spacing), maxWidth - size.x) * 0.5f;   // 맨 끝 카드까지의 거리
            float side = count > 1 ? index * 2f / (count - 1) - 1f : 0f;   // 왼쪽 끝 -1, 오른쪽 끝 1
            float edge = Mathf.Clamp((count - FLAT_COUNT) * ANGLE_PER_CARD, 0f, MAX_ANGLE) * 0.5f;   // 맨 끝 카드의 각도
            angle = -side * edge;
            if (edge <= 0f) return new Vector2(side * half, size.y * 0.5f);
            float radius = half / Mathf.Sin(edge * Mathf.Deg2Rad);
            float rise = radius * (Mathf.Cos(angle * Mathf.Deg2Rad) - Mathf.Cos(edge * Mathf.Deg2Rad));   // 가운데로 갈수록 솟는 높이
            return new Vector2(-radius * Mathf.Sin(angle * Mathf.Deg2Rad), size.y * 0.5f + rise);
        }

        /// <summary>마우스를 올린 카드를 바꾸고 맨 앞에 그린다, 나머지는 왼쪽부터 차례로 겹친다.</summary>
        /// <param name="card">올린 카드, 없으면 null</param>
        private void SetHovered(PieceCardView card)
        {
            if (hovered != null) hovered.ExtendDown(0f);
            hovered = card;
            foreach (PieceCardView other in cards) other.transform.SetAsLastSibling();
            if (hovered == null) return;
            hovered.ExtendDown(HOVER_MARGIN);
            hovered.transform.SetAsLastSibling();
        }

        /// <summary>창이 닫히면 올림과 툴팁을 버린다.</summary>
        private void OnDisable()
        {
            if (hovered != null) hovered.ExtendDown(0f);
            hovered = null;
            tooltip.Hide();
        }

        #endregion

        #region 마우스 입력

        /// <summary>끄는 카드로 정하고 숨긴 뒤 알린다.</summary>
        /// <param name="card">끌기 시작한 카드</param>
        private void HandleBeginDrag(PieceCardView card)
        {
            dragged = card;
            SetHovered(null);
            tooltip.Hide();
            card.SetRaycast(false);
            card.transform.localScale = Vector3.zero;
            OnCardBeginDragged?.Invoke(card);
        }

        /// <summary>포인터를 알린다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleDrag(Vector2 screenPosition)
        {
            if (dragged != null) OnCardDragged?.Invoke(screenPosition);
        }

        /// <summary>카드를 패로 돌려놓고 놓은 위치를 알린다.</summary>
        /// <param name="card">끌던 카드</param>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void HandleEndDrag(PieceCardView card, Vector2 screenPosition)
        {
            if (dragged != card) return;
            dragged = null;
            card.SetRaycast(true);
            card.transform.localScale = Vector3.one * CARD_SCALE;
            OnCardEndDragged?.Invoke(card, screenPosition);
        }

        /// <summary>끄는 중이 아니면 툴팁을 띄운다.</summary>
        /// <param name="card">마우스를 올린 카드</param>
        private void HandleHoverEntered(PieceCardView card)
        {
            if (dragged != null) return;
            SetHovered(card);
            ShowTooltip(card);
            OnCardHovered?.Invoke(card.Data);
        }

        /// <summary>패를 가리지 않게 다 올라온 카드 위쪽에 툴팁을 띄운다.</summary>
        /// <param name="card">마우스를 올린 카드</param>
        private void ShowTooltip(PieceCardView card)
        {
            Vector2 size = PieceCardView.Size * HOVER_SCALE;
            float x = FindPlace(cards.IndexOf(card), shownCount, maxWidth, spacing, out float _).x;
            Vector2 min = transform.TransformPoint(new Vector2(x - size.x * 0.5f, 0f));
            Vector2 max = transform.TransformPoint(new Vector2(x + size.x * 0.5f, size.y));
            Rect pointed = new Rect(min, max - min);
            Rect hand = new Rect(0f, min.y, Screen.width, pointed.height);   // 옆 카드로 옮겨 가기 쉽게 패가 있는 줄을 모두 비운다
            tooltip.Show(pointed, hand, card.Data);
        }

        /// <summary>올린 카드에서 나가면 툴팁을 닫는다.</summary>
        /// <param name="card">마우스가 나간 카드</param>
        private void HandleHoverExited(PieceCardView card)
        {
            if (hovered != card) return;
            SetHovered(null);
            tooltip.Hide();
            OnCardHovered?.Invoke(null);
        }

        #endregion
    }
}
