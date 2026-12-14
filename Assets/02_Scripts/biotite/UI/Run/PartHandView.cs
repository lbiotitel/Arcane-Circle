using System;
using System.Collections.Generic;
using UnityEngine;

namespace UISystem
{
    // 창고 카드 패, 카드를 부채꼴로 펼치고 마우스를 올린 카드를 들어 올리며, 끄는 카드는 포인터를 따라가게 한다
    public class PartHandView : MonoBehaviour
    {
        [SerializeField] private PartCardView cardPrefab;
        [SerializeField, Min(10f)] private float spacing = 130f;      // 카드 사이 간격 (UI 단위)
        [SerializeField, Min(100f)] private float maxWidth = 1300f;   // 카드가 많으면 이 폭 안으로 좁힌다
        [SerializeField] private float tiltPerCard = 3f;              // 가운데에서 한 장 멀어질 때마다 기우는 각도 (도)
        [SerializeField] private float dropPerCard = 6f;              // 가운데에서 멀어질수록 내려가는 높이 (제곱 비례)
        [SerializeField] private float hoverLift = 0f;                // 올린 카드를 더 올릴 높이, 카드 피벗이 아래라 커지면 위로 솟는다 (크게 하면 포인터가 빠져 깜빡인다)
        [SerializeField, Min(1f)] private float hoverScale = 1.35f;
        [SerializeField, Min(1f)] private float followSpeed = 16f;    // 제자리로 따라가는 빠르기

        private readonly List<PartCardView> cards = new List<PartCardView>();
        private int shownCount;
        private PartCardView hovered;
        private PartCardView dragged;
        private Vector2 pointer;

        public event Action<PartCardView> OnCardClicked;
        public event Action<PartCardView> OnCardBeginDragged;
        public event Action<Vector2> OnCardDragged;                  // 포인터 화면 좌표
        public event Action<PartCardView, Vector2> OnCardEndDragged;
        public event Action<PartCardView> OnCardHovered;
        public event Action<PartCardView> OnCardUnhovered;

        /// <summary>패의 index번째 카드를 켜서 돌려준다 (모자라면 만든다).</summary>
        /// <param name="index">카드 번호</param>
        /// <returns>켠 카드</returns>
        public PartCardView Get(int index)
        {
            while (cards.Count <= index) cards.Add(CreateCard());
            cards[index].gameObject.SetActive(true);
            return cards[index];
        }

        /// <summary>count번째부터 남은 카드를 끄고 순서를 맞춘다.</summary>
        /// <param name="count">켜 둘 카드 수</param>
        public void HideFrom(int count)
        {
            shownCount = count;
            for (int i = count; i < cards.Count; i++) cards[i].gameObject.SetActive(false);
            if (hovered != null && !hovered.gameObject.activeSelf) hovered = null;
            RestoreOrder();
        }

        /// <summary>끄는 카드를 보일지 정한다 (격자 위에서는 부품 모양 유령이 대신 보인다).</summary>
        /// <param name="visible">보일지</param>
        public void SetDraggedVisible(bool visible)
        {
            if (dragged != null) dragged.transform.localScale = visible ? Vector3.one : Vector3.zero;
        }

        /// <summary>카드마다 제자리(부채꼴·들어 올림·끌기)로 부드럽게 옮긴다.</summary>
        private void Update()
        {
            float step = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
            float gap = shownCount > 1 ? Mathf.Min(spacing, maxWidth / (shownCount - 1)) : 0f;
            for (int i = 0; i < shownCount; i++)
            {
                PartCardView card = cards[i];
                if (card == dragged)
                {
                    card.transform.position = pointer;
                    card.transform.localRotation = Quaternion.identity;
                    continue;
                }
                float offset = i - (shownCount - 1) * 0.5f;
                Vector3 position = new Vector3(offset * gap, -offset * offset * dropPerCard, 0f);
                Quaternion rotation = Quaternion.Euler(0f, 0f, -offset * tiltPerCard);
                Vector3 scale = Vector3.one;
                if (card == hovered && dragged == null)
                {
                    position.y = hoverLift;
                    rotation = Quaternion.identity;
                    scale = Vector3.one * hoverScale;
                }
                card.transform.localPosition = Vector3.Lerp(card.transform.localPosition, position, step);
                card.transform.localRotation = Quaternion.Slerp(card.transform.localRotation, rotation, step);
                card.transform.localScale = Vector3.Lerp(card.transform.localScale, scale, step);
            }
        }

        /// <summary>카드를 만들고 이벤트를 붙인다.</summary>
        /// <returns>만든 카드</returns>
        private PartCardView CreateCard()
        {
            PartCardView card = Instantiate(cardPrefab, transform);
            card.transform.localPosition = Vector3.zero;
            card.OnClicked += HandleClicked;
            card.OnBeginDragged += HandleBeginDrag;
            card.OnDragged += HandleDrag;
            card.OnEndDragged += HandleEndDrag;
            card.OnHoverEntered += HandleHoverEntered;
            card.OnHoverExited += HandleHoverExited;
            return card;
        }

        /// <summary>카드를 순서대로 겹치게 되돌린다 (오른쪽 카드가 위).</summary>
        private void RestoreOrder()
        {
            for (int i = 0; i < shownCount; i++) cards[i].transform.SetSiblingIndex(i);
        }

        /// <summary>클릭을 알린다.</summary>
        /// <param name="card">누른 카드</param>
        private void HandleClicked(PartCardView card)
        {
            OnCardClicked?.Invoke(card);
        }

        /// <summary>끄는 카드로 정하고 맨 위로 올린 뒤 알린다.</summary>
        /// <param name="card">끌기 시작한 카드</param>
        private void HandleBeginDrag(PartCardView card)
        {
            dragged = card;
            card.SetRaycast(false);
            card.transform.SetAsLastSibling();
            OnCardBeginDragged?.Invoke(card);
        }

        /// <summary>포인터를 기억하고 알린다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleDrag(Vector2 screenPosition)
        {
            if (dragged == null) return;
            pointer = screenPosition;
            OnCardDragged?.Invoke(screenPosition);
        }

        /// <summary>카드를 패로 돌려놓고 놓은 위치를 알린다.</summary>
        /// <param name="card">끌던 카드</param>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void HandleEndDrag(PartCardView card, Vector2 screenPosition)
        {
            if (dragged != card) return;
            dragged = null;
            card.SetRaycast(true);
            card.transform.localScale = Vector3.one;
            hovered = null;
            RestoreOrder();
            OnCardEndDragged?.Invoke(card, screenPosition);
        }

        /// <summary>올린 카드를 맨 위로 올리고 알린다.</summary>
        /// <param name="card">마우스를 올린 카드</param>
        private void HandleHoverEntered(PartCardView card)
        {
            if (dragged != null) return;
            hovered = card;
            card.transform.SetAsLastSibling();
            OnCardHovered?.Invoke(card);
        }

        /// <summary>올림을 풀고 순서를 되돌린 뒤 알린다.</summary>
        /// <param name="card">마우스가 나간 카드</param>
        private void HandleHoverExited(PartCardView card)
        {
            if (hovered != card) return;
            hovered = null;
            RestoreOrder();
            OnCardUnhovered?.Invoke(card);
        }
    }
}
