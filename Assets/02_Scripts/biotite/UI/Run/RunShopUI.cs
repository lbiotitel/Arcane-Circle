using System.Collections.Generic;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 준비 화면 왼쪽 상점, 골드와 진열 블록을 그리고 블록을 누르면 사고, 마우스를 올리면 툴팁을 띄우고 버튼을 누르면 다시 뽑는다 (PrepState가 직접 부른다)
    public class RunShopUI : MonoBehaviour
    {
        private const int COLUMNS = 2;

        [SerializeField] private TMP_Text goldText;
        [SerializeField] private Button rerollButton;
        [SerializeField] private TMP_Text rerollText;

        [SerializeField] private PartBlockView blockPrefab;
        [SerializeField] private RectTransform blockGrid;                       // 첫 블록의 가운데가 원점
        [SerializeField] private Vector2 blockGap = new Vector2(204f, 274f);    // 블록 사이 가로·세로 간격
        [SerializeField] private PartInfoTooltip tooltip;
        [SerializeField] private RectTransform sellArea;   // 기물을 놓으면 팔리는 자리
        [SerializeField] private GameObject sellHint;      // 파는 값을 알리는 덮개
        [SerializeField] private TMP_Text sellText;

        private readonly List<PartBlockView> blocks = new List<PartBlockView>();

        private RunShop shop;

        /// <summary>진열 블록를 만들고 버튼을 구독한다.</summary>
        private void Awake()
        {
            for (int i = 0; i < RunShop.OFFER_COUNT; i++) blocks.Add(CreateBlock(i));
            rerollButton.onClick.AddListener(HandleReroll);
            HideSellHint();
        }

        /// <summary>버튼·블록·상점 구독을 푼다.</summary>
        private void OnDestroy()
        {
            rerollButton.onClick.RemoveListener(HandleReroll);
            if (shop != null) shop.OnChanged -= Refresh;
            foreach (PartBlockView block in blocks)
            {
                block.OnClicked -= HandleClicked;
                block.OnHoverEntered -= HandleHoverEntered;
                block.OnHoverExited -= HandleHoverExited;
            }
        }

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

        /// <summary>화면 좌표가 기물을 파는 자리 위인지 확인한다.</summary>
        /// <param name="screenPosition">화면 좌표</param>
        /// <returns>파는 자리 위인지</returns>
        public bool IsOverSellArea(Vector2 screenPosition)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(sellArea, screenPosition);
        }

        /// <summary>끄는 기물을 팔면 받을 골드를 상점 위에 띄운다.</summary>
        /// <param name="piece">끄는 기물</param>
        /// <param name="level">레벨</param>
        /// <param name="growth">성장 횟수</param>
        public void ShowSellHint(WagonPartData piece, int level, int growth)
        {
            if (piece.Kind == EWagonPartKind.Castle) return;
            sellText.text = $"여기에 놓아 판매\n<color=#FFD54A>+{RunShop.GetSellPrice(piece, level, growth):0} G</color>";
            sellHint.SetActive(true);
        }

        /// <summary>판매 안내를 닫는다.</summary>
        public void HideSellHint()
        {
            sellHint.SetActive(false);
        }

        /// <summary>마차에서 든 기물이나 창고 기물을 판다.</summary>
        /// <param name="placed">마차에서 든 기물, 창고 기물이면 null</param>
        /// <param name="storageIndex">창고 기물이면 창고 번호</param>
        public void Sell(PlacedPart placed, int storageIndex)
        {
            bool sold = placed != null ? shop.TrySell(placed) : shop.TrySellStored(storageIndex);
            if (sold) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_RESOURCE_GET);
        }

        /// <summary>골드와 진열 블록를 다시 그린다 (팔린 칸은 비우고, 골드가 모자라면 흐리게).</summary>
        private void Refresh()
        {
            tooltip.Hide();
            goldText.text = $"<color=#FFD54A>{shop.Gold:0} G</color>";
            rerollButton.interactable = shop.CanReroll;
            rerollText.text = shop.FreeRerolls > 0 ? $"무료 다시 뽑기 {shop.FreeRerolls}번" : $"다시 뽑기 {RunShop.REROLL_COST}G";
            for (int i = 0; i < blocks.Count; i++)
            {
                WagonPartData data = i < shop.Offers.Count ? shop.Offers[i] : null;
                blocks[i].gameObject.SetActive(data != null);
                if (data == null) continue;
                blocks[i].Show(data, 1, $"<color=#FFD54A>{data.Price}G</color>");
                blocks[i].SetInteractable(shop.Gold >= data.Price);
            }
        }

        /// <summary>블록 하나를 만들어 2열 자리(마지막 줄에 혼자면 가운데)에 놓고 이벤트를 잇는다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <returns>만든 블록</returns>
        private PartBlockView CreateBlock(int index)
        {
            PartBlockView block = Instantiate(blockPrefab, blockGrid);
            block.Tag = index;
            block.Rect.anchorMin = block.Rect.anchorMax = new Vector2(0f, 1f);
            bool alone = index == RunShop.OFFER_COUNT - 1 && index % COLUMNS == 0;
            block.Rect.anchoredPosition = new Vector2((alone ? (COLUMNS - 1) * 0.5f : index % COLUMNS) * blockGap.x, -(index / COLUMNS) * blockGap.y);
            block.OnClicked += HandleClicked;
            block.OnHoverEntered += HandleHoverEntered;
            block.OnHoverExited += HandleHoverExited;
            return block;
        }

        /// <summary>누른 블록을 산다.</summary>
        /// <param name="block">누른 블록</param>
        private void HandleClicked(PartBlockView block)
        {
            if (shop.TryBuy(block.Tag)) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_RESOURCE_GET);
        }

        /// <summary>블록 오른쪽에 툴팁을 띄운다.</summary>
        /// <param name="block">마우스를 올린 블록</param>
        private void HandleHoverEntered(PartBlockView block)
        {
            tooltip.Show(block, false);
        }

        /// <summary>툴팁을 닫는다.</summary>
        /// <param name="block">마우스가 나간 블록</param>
        private void HandleHoverExited(PartBlockView block)
        {
            tooltip.Hide();
        }

        /// <summary>진열을 다시 뽑는다.</summary>
        private void HandleReroll()
        {
            shop.TryReroll();
        }
    }
}
