using System;
using System.Collections.Generic;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 준비 화면 오른쪽 상점, 상인 요새에 실린 3D 기물 위에 투명한 진열 블록을 겹쳐 누르거나 끌어 놓으면 사고, 우클릭하면 잠그고, 마우스를 올리면 툴팁을 띄우며, 꼬리 방울 팻말을 누르면 다시 뽑고 거북 위에 기물을 놓으면 판다 (PrepState가 직접 부른다)
    public class RunShopUI : MonoBehaviour
    {
        [SerializeField] private Button rerollButton;
        [SerializeField] private TMP_Text rerollText;

        [SerializeField] private PartBlockView blockPrefab;
        [SerializeField] private RectTransform blockGrid;   // 블록을 만들 곳
        [SerializeField] private MerchantWagon merchant;    // 기물 모형을 등에 실은 상인 요새
        private Camera view;
        [SerializeField] private PartInfoTooltip tooltip;
        [SerializeField] private RectTransform sellArea;   // 기물을 놓으면 팔리는 자리
        [SerializeField] private RectTransform sellSign;   // 상인의 궤짝에 붙는 판매 팻말
        [SerializeField] private TMP_Text sellText;

        private const float SELL_HOVER_SCALE = 1.3f;   // 거북 위에 들고 있을 때 판매 팻말이 커지는 비율

        private readonly List<PartBlockView> blocks = new List<PartBlockView>();
        public IReadOnlyList<PartBlockView> Blocks => blocks;   // 팔려서 꺼진 블록 포함
        private bool dragging;   // 진열 기물을 끄는 중인지

        public event Action<PartBlockView> OnOfferBeginDragged;
        public event Action<Vector2> OnOfferDragged;                  // 포인터 화면 좌표
        public event Action<PartBlockView, Vector2> OnOfferEndDragged;
        public event Action<WagonPartData> OnOfferHovered;            // 마우스를 올린 진열 기물, 벗어났으면 null

        private RunShop shop;

        #region 준비와 정리

        /// <summary>진열 블록를 만들고 버튼을 구독한다.</summary>
        private void Awake()
        {
            view = Camera.main;
            for (int i = 0; i < RunShop.OFFER_COUNT; i++) blocks.Add(CreateBlock(i));
            rerollButton.onClick.AddListener(Reroll);
            HideSellHint();
        }

        /// <summary>버튼·블록·상점 구독을 푼다.</summary>
        private void OnDestroy()
        {
            rerollButton.onClick.RemoveListener(Reroll);
            if (shop != null) shop.OnChanged -= Refresh;
            foreach (PartBlockView block in blocks)
            {
                block.OnClicked -= HandleClicked;
                block.OnRightClicked -= HandleRightClicked;
                block.OnHoverEntered -= HandleHoverEntered;
                block.OnHoverExited -= HandleHoverExited;
                block.OnBeginDragged -= HandleBeginDrag;
                block.OnDragged -= HandleDrag;
                block.OnEndDragged -= HandleEndDrag;
            }
        }

        /// <summary>창이 닫히면 상인 요새도 치운다.</summary>
        private void OnDisable()
        {
            if (merchant != null) merchant.Hide();
        }

        /// <summary>움직이는 카메라에 맞춰 블록을 진열 기물에, 팻말을 방울과 궤짝에 겹친다.</summary>
        private void LateUpdate()
        {
            if (shop == null) return;
            rerollButton.transform.position = (Vector2)view.WorldToScreenPoint(merchant.BellPosition);
            sellSign.position = (Vector2)view.WorldToScreenPoint(merchant.ChestPosition);
            for (int i = 0; i < blocks.Count; i++)
            {
                Vector3 slot = merchant.SlotPosition(i);
                Vector2 screen = view.WorldToScreenPoint(slot);
                Vector2 side = view.WorldToScreenPoint(slot + Vector3.right * merchant.CellSizeOf(i));
                blocks[i].PlaceOver(screen, side.x - screen.x);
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

        /// <summary>진열 블록을 다시 그린다 (팔린 칸은 비우고, 골드가 모자라면 흐리게, 할인이면 원래 값에 줄을 긋는다).</summary>
        private void Refresh()
        {
            tooltip.Hide();
            merchant.Show(shop.Offers);
            rerollButton.interactable = shop.CanReroll;
            rerollText.text = $"다시 뽑기 {RunShop.REROLL_COST}G";
            for (int i = 0; i < blocks.Count; i++)
            {
                WagonPartData data = i < shop.Offers.Count ? shop.Offers[i] : null;
                blocks[i].gameObject.SetActive(data != null);
                if (data == null) continue;
                int price = shop.PriceOf(i);
                blocks[i].Show(data, price < data.Price ? $"<color=#9AA3B5><s>{data.Price}G</s></color> <color=#7CFF8A>{price}G</color>" : $"<color=#FFD54A>{price}G</color>");
                blocks[i].ShowBadgeOnly();
                blocks[i].ShowLock(shop.IsLocked(i));
                blocks[i].SetInteractable(shop.Gold >= price);
            }
        }

        /// <summary>블록 하나를 만들고 이벤트를 잇는다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <returns>만든 블록</returns>
        private PartBlockView CreateBlock(int index)
        {
            PartBlockView block = Instantiate(blockPrefab, blockGrid);
            block.Tag = index;
            block.OnClicked += HandleClicked;
            block.OnRightClicked += HandleRightClicked;
            block.OnHoverEntered += HandleHoverEntered;
            block.OnHoverExited += HandleHoverExited;
            block.OnBeginDragged += HandleBeginDrag;
            block.OnDragged += HandleDrag;
            block.OnEndDragged += HandleEndDrag;
            return block;
        }

        /// <summary>판 기물의 모형을 상인이 궤짝에 넣게 한다.</summary>
        /// <param name="model">모형, 없으면 null</param>
        public void TakeIn(Transform model)
        {
            if (model != null) merchant.TakeIn(model);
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

        /// <summary>마차에서 든 기물이나 창고 기물을 판다.</summary>
        /// <param name="placed">마차에서 든 기물, 창고 기물이면 null</param>
        /// <param name="storageIndex">창고 기물이면 창고 번호</param>
        /// <returns>팔았는지</returns>
        public bool Sell(PlacedPart placed, int storageIndex)
        {
            bool sold = placed != null ? shop.TrySell(placed) : shop.TrySellStored(storageIndex);
            if (sold) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_RESOURCE_GET);
            return sold;
        }

        /// <summary>화면 좌표가 기물을 파는 자리 위인지 확인한다.</summary>
        /// <param name="screenPosition">화면 좌표</param>
        /// <returns>파는 자리 위인지</returns>
        public bool IsOverSellArea(Vector2 screenPosition)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(sellArea, screenPosition);
        }

        /// <summary>끄는 기물을 팔면 받을 골드를 판매 팻말에 적는다.</summary>
        /// <param name="piece">끄는 기물</param>
        /// <param name="growth">성장 횟수</param>
        public void ShowSellHint(WagonPartData piece, int growth)
        {
            if (piece.IsTower) return;
            sellText.text = $"<color=#FFD54A>+{RunShop.GetSellPrice(piece, growth):0}G</color>";
        }

        /// <summary>판매 팻말을 처음 글로 되돌린다.</summary>
        public void HideSellHint()
        {
            sellText.text = "판매";
            SetSellHovered(false);
        }

        /// <summary>팔 기물을 거북 위에 들고 있으면 판매 팻말을 키운다.</summary>
        /// <param name="hovered">거북 위인지</param>
        public void SetSellHovered(bool hovered)
        {
            sellSign.localScale = Vector3.one * (hovered ? SELL_HOVER_SCALE : 1f);
        }

        /// <summary>클릭 소리를 내고 진열 기물을 잠그거나 푼다.</summary>
        /// <param name="block">진열 블록</param>
        public void ToggleLock(PartBlockView block)
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            shop.ToggleLock(block.Tag);
        }

        /// <summary>클릭 소리를 내고 진열을 다시 뽑아 상인의 방울을 흔든다.</summary>
        public void Reroll()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            if (shop.TryReroll()) merchant.RingBell();
        }

        #endregion

        #region 패드로 고르기

        public Vector2 SellPosition => sellSign.position;   // 판매 팻말의 화면 좌표

        /// <summary>고른 블록에 테두리와 툴팁을 띄우고 나머지는 끈다.</summary>
        /// <param name="target">고른 블록, 없으면 null</param>
        public void Focus(PartBlockView target)
        {
            foreach (PartBlockView block in blocks) block.ShowFocus(block == target);
            if (target != null) HandleHoverEntered(target);
            else HandleHoverExited(null);
        }

        /// <summary>든 진열 기물을 거북 위에서 숨긴다.</summary>
        /// <param name="index">진열 칸 번호, 음수면 모두 보인다</param>
        public void SetHeld(int index)
        {
            merchant.SetHeld(index);
        }

        #endregion

        #region 마우스 입력

        /// <summary>누른 블록을 산다.</summary>
        /// <param name="block">누른 블록</param>
        private void HandleClicked(PartBlockView block)
        {
            TryBuy(block.Tag);
        }

        /// <summary>우클릭한 블록의 기물을 잠그거나 푼다.</summary>
        /// <param name="block">우클릭한 블록</param>
        private void HandleRightClicked(PartBlockView block)
        {
            if (dragging) return;   // 끄는 중 우클릭은 회전이다
            ToggleLock(block);
        }

        /// <summary>끄는 진열 기물을 거북 위에서 숨기고 알린다.</summary>
        /// <param name="block">끌기 시작한 블록</param>
        private void HandleBeginDrag(PartBlockView block)
        {
            dragging = true;
            tooltip.Hide();
            block.SetRaycast(false);
            merchant.SetHeld(block.Tag);
            OnOfferBeginDragged?.Invoke(block);
        }

        /// <summary>끄는 포인터를 알린다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleDrag(Vector2 screenPosition)
        {
            if (dragging) OnOfferDragged?.Invoke(screenPosition);
        }

        /// <summary>놓은 자리를 알리고 진열을 되돌린다 (샀으면 그 칸은 비어 있다).</summary>
        /// <param name="block">끌던 블록</param>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void HandleEndDrag(PartBlockView block, Vector2 screenPosition)
        {
            if (!dragging) return;
            dragging = false;
            block.SetRaycast(true);
            merchant.SetHeld(-1);
            OnOfferEndDragged?.Invoke(block, screenPosition);
        }

        /// <summary>블록 오른쪽에 툴팁을 띄운다.</summary>
        /// <param name="block">마우스를 올린 블록</param>
        private void HandleHoverEntered(PartBlockView block)
        {
            if (dragging) return;
            tooltip.Show(block, false);
            OnOfferHovered?.Invoke(block.Data);
        }

        /// <summary>툴팁을 닫는다.</summary>
        /// <param name="block">마우스가 나간 블록, 패드로 고른 것을 풀 때는 null</param>
        private void HandleHoverExited(PartBlockView block)
        {
            tooltip.Hide();
            if (!dragging) OnOfferHovered?.Invoke(null);
        }

        #endregion
    }
}
