using System;
using System.Collections.Generic;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CastleSystem;

namespace UISystem
{
    // 준비 화면 오른쪽 상점 판, 자리마다 기물 카드를 놓아 누르거나 끌어 놓으면 사고, 우클릭하면 잠그고, 마우스를 올리면 툴팁을 띄우며, 판 위에 우리 기물을 놓으면 판다 (PrepState가 직접 부른다)
    public class RunShopUI : MonoBehaviour
    {
        [SerializeField] private Button rerollButton;
        [SerializeField] private TMP_Text rerollText;

        [SerializeField] private PieceCardView cardPrefab;
        [SerializeField] private RectTransform[] slots;   // 카드를 하나씩 놓을 자리
        [SerializeField] private PartInfoTooltip tooltip;

        [SerializeField] private RectTransform sellSign;   // 우리 기물을 드는 동안 판 가운데 뜨는 판매 팻말
        [SerializeField] private TMP_Text sellText;
        private const float SELL_HOVER_SCALE = 1.3f;   // 판 위에 들고 있을 때 판매 팻말이 커지는 비율

        private const float CARD_SCALE = 0.9f;         // 진열 카드 크기, 줄어든 만큼 아래에 가격을 적는다
        private readonly List<PieceCardView> cards = new List<PieceCardView>();
        public IReadOnlyList<PieceCardView> Cards => cards;   // 팔려서 꺼진 카드 포함
        private PieceCardView dragged;   // 끄는 진열 카드, 없으면 null

        public event Action<PieceCardView> OnOfferBeginDragged;
        public event Action<Vector2> OnOfferDragged;                  // 포인터 화면 좌표
        public event Action<PieceCardView, Vector2> OnOfferEndDragged;
        public event Action<PieceData> OnOfferHovered;            // 마우스를 올린 진열 기물, 벗어났으면 null

        private RunShop shop;

        #region 준비와 정리

        /// <summary>진열 카드를 만들고 버튼을 구독한다.</summary>
        private void Awake()
        {
            for (int i = 0; i < RunShop.OFFER_COUNT; i++) cards.Add(CreateCard(i));
            rerollButton.onClick.AddListener(Reroll);
            HideSellHint();
        }

        /// <summary>버튼·카드·상점 구독을 푼다.</summary>
        private void OnDestroy()
        {
            rerollButton.onClick.RemoveListener(Reroll);
            if (shop != null) shop.OnChanged -= Refresh;
            foreach (PieceCardView card in cards)
            {
                card.OnClicked -= HandleClicked;
                card.OnRightClicked -= HandleRightClicked;
                card.OnHoverEntered -= HandleHoverEntered;
                card.OnHoverExited -= HandleHoverExited;
                card.OnBeginDragged -= HandleBeginDrag;
                card.OnDragged -= HandleDrag;
                card.OnEndDragged -= HandleEndDrag;
            }
        }

        #endregion

        #region 상점 보여 주기

        /// <summary>그릴 상점을 받아 창을 띄운다.</summary>
        /// <param name="target">상점</param>
        public void Show(RunShop target)
        {
            if (shop != null) shop.OnChanged -= Refresh;
            shop = target;
            shop.OnChanged += Refresh;
            gameObject.SetActive(true);
            Refresh();
        }

        /// <summary>진열 카드를 다시 그린다 (팔린 칸은 비우고, 골드가 모자라면 흐리게, 할인이면 원래 값에 줄을 긋는다).</summary>
        private void Refresh()
        {
            tooltip.Hide();
            rerollButton.interactable = shop.CanReroll;
            rerollText.text = $"다시 뽑기 {RunShop.REROLL_COST}G";
            for (int i = 0; i < cards.Count; i++)
            {
                PieceData data = i < shop.Offers.Count ? shop.Offers[i] : null;
                cards[i].gameObject.SetActive(data != null);
                if (data == null) continue;
                int price = shop.PriceOf(i);
                cards[i].Show(data, price < data.Price ? $"<color=#9AA3B5><s>{data.Price}G</s></color> <color=#7CFF8A>{price}G</color>" : $"<color=#FFD54A>{price}G</color>");
                ShowInSlot(i, true);
                cards[i].ShowLock(shop.IsLocked(i));
                cards[i].SetInteractable(shop.Gold >= price);
            }
        }

        /// <summary>카드 하나를 만들고 이벤트를 잇는다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <returns>만든 카드</returns>
        private PieceCardView CreateCard(int index)
        {
            PieceCardView card = Instantiate(cardPrefab, slots[index]);
            card.Tag = index;
            card.OnClicked += HandleClicked;
            card.OnRightClicked += HandleRightClicked;
            card.OnHoverEntered += HandleHoverEntered;
            card.OnHoverExited += HandleHoverExited;
            card.OnBeginDragged += HandleBeginDrag;
            card.OnDragged += HandleDrag;
            card.OnEndDragged += HandleEndDrag;
            return card;
        }

        #endregion

        #region 사고팔기

        /// <summary>진열 기물을 사서 창고 맨 뒤에 넣는다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <returns>샀는지</returns>
        public bool TryBuy(int index)
        {
            if (!shop.TryBuy(index)) return false;
            Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_RESOURCE_GET);
            return true;
        }

        /// <summary>성에서 든 기물이나 창고 기물을 판다.</summary>
        /// <param name="placed">성에서 든 기물, 창고 기물이면 null</param>
        /// <param name="storageIndex">창고 기물이면 창고 번호</param>
        /// <returns>팔았는지</returns>
        public bool Sell(PlacedPart placed, int storageIndex)
        {
            bool sold = placed != null ? shop.TrySell(placed) : shop.TrySellStored(storageIndex);
            if (sold) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_RESOURCE_GET);
            return sold;
        }

        /// <summary>화면 좌표가 상점 판 위인지 확인한다.</summary>
        /// <param name="screenPosition">화면 좌표</param>
        /// <returns>상점 판 위인지</returns>
        public bool IsOverSellArea(Vector2 screenPosition)
        {
            return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screenPosition);
        }

        /// <summary>판매 팻말을 띄우고 끄는 기물을 팔면 받을 골드를 적는다.</summary>
        /// <param name="piece">끄는 기물</param>
        /// <param name="growth">성장 횟수</param>
        public void ShowSellHint(PieceData piece, int growth)
        {
            if (piece.IsTower) return;
            sellText.text = $"판매 <color=#FFD54A>+{RunShop.GetSellPrice(piece, growth):0}G</color>";
            sellSign.gameObject.SetActive(true);
        }

        /// <summary>판매 팻말을 숨긴다.</summary>
        public void HideSellHint()
        {
            sellSign.gameObject.SetActive(false);
            SetSellHovered(false);
        }

        /// <summary>팔 기물을 판 위에 들고 있으면 판매 팻말을 키운다.</summary>
        /// <param name="hovered">판 위인지</param>
        public void SetSellHovered(bool hovered)
        {
            sellSign.localScale = Vector3.one * (hovered ? SELL_HOVER_SCALE : 1f);
        }

        /// <summary>클릭 소리를 내고 진열 기물을 잠그거나 푼다.</summary>
        /// <param name="card">진열 카드</param>
        public void ToggleLock(PieceCardView card)
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            shop.ToggleLock(card.Tag);
        }

        /// <summary>클릭 소리를 내고 진열을 다시 뽑는다.</summary>
        public void Reroll()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            shop.TryReroll();
        }

        #endregion

        #region 패드로 고르기

        public Vector2 SellPosition => sellSign.position;   // 판매 팻말의 화면 좌표

        /// <summary>고른 카드에 테두리와 툴팁을 띄우고 나머지는 끈다.</summary>
        /// <param name="target">고른 카드, 없으면 null</param>
        public void Focus(PieceCardView target)
        {
            foreach (PieceCardView card in cards) card.ShowFocus(card == target);
            if (target != null) HandleHoverEntered(target);
            else HandleHoverExited(null);
        }

        /// <summary>든 진열 기물의 카드를 숨긴다.</summary>
        /// <param name="index">진열 칸 번호, 음수면 모두 보인다</param>
        public void SetHeld(int index)
        {
            for (int i = 0; i < cards.Count; i++) if (cards[i].gameObject.activeSelf) ShowInSlot(i, i != index);
        }

        /// <summary>카드를 자기 자리에 놓거나 숨긴다 (끄는 이벤트가 이어지도록 끄지 않고 크기만 없앤다).</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <param name="visible">보일지</param>
        private void ShowInSlot(int index, bool visible)
        {
            cards[index].Rect.anchoredPosition = Vector2.up * (PieceCardView.Size.y * (1f - CARD_SCALE) * 0.5f);   // 자리 위쪽에 붙인다
            cards[index].transform.localScale = visible ? Vector3.one * CARD_SCALE : Vector3.zero;
        }

        #endregion

        #region 마우스 입력

        /// <summary>누른 카드를 산다.</summary>
        /// <param name="card">누른 카드</param>
        private void HandleClicked(PieceCardView card)
        {
            TryBuy(card.Tag);
        }

        /// <summary>우클릭한 카드의 기물을 잠그거나 푼다.</summary>
        /// <param name="card">우클릭한 카드</param>
        private void HandleRightClicked(PieceCardView card)
        {
            if (dragged != null) return;   // 끄는 중 우클릭은 회전이다
            ToggleLock(card);
        }

        /// <summary>끄는 진열 기물을 다른 자리보다 앞에 그리고 알린다.</summary>
        /// <param name="card">끌기 시작한 카드</param>
        private void HandleBeginDrag(PieceCardView card)
        {
            dragged = card;
            tooltip.Hide();
            card.SetRaycast(false);
            slots[card.Tag].SetAsLastSibling();
            OnOfferBeginDragged?.Invoke(card);
        }

        /// <summary>판 위에서는 카드가 포인터를 따라가고 벗어나면 3D 모형에 맡기며, 포인터를 알린다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleDrag(Vector2 screenPosition)
        {
            if (dragged == null) return;
            ShowInSlot(dragged.Tag, IsOverSellArea(screenPosition));
            dragged.transform.position = screenPosition;
            OnOfferDragged?.Invoke(screenPosition);
        }

        /// <summary>놓은 자리를 알리고 진열을 되돌린다 (샀으면 그 칸은 비어 있다).</summary>
        /// <param name="card">끌던 카드</param>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void HandleEndDrag(PieceCardView card, Vector2 screenPosition)
        {
            if (dragged == null) return;
            dragged = null;
            card.SetRaycast(true);
            ShowInSlot(card.Tag, true);
            OnOfferEndDragged?.Invoke(card, screenPosition);
        }

        /// <summary>툴팁을 띄운다.</summary>
        /// <param name="card">마우스를 올린 카드</param>
        private void HandleHoverEntered(PieceCardView card)
        {
            if (dragged != null) return;
            tooltip.ShowInCorner(card.Rect, card.Data);
            OnOfferHovered?.Invoke(card.Data);
        }

        /// <summary>툴팁을 닫는다.</summary>
        /// <param name="card">마우스가 나간 카드, 패드로 고른 것을 풀 때는 null</param>
        private void HandleHoverExited(PieceCardView card)
        {
            tooltip.Hide();
            if (dragged == null) OnOfferHovered?.Invoke(null);
        }

        #endregion
    }
}
