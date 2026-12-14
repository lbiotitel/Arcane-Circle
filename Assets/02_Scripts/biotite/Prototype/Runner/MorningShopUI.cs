using System;
using System.Collections.Generic;
using Currencies;
using Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Prototype.Runner
{
    // 아침 길거리 장사 창, 가방 가치·골드·진열 카드를 그리고 판매·구매·다시 뽑기·다음 버튼을 받아 MorningShop을 부른다 (간이판, 1인칭 장사로 바뀔 자리)
    public class MorningShopUI : MonoBehaviour
    {
        private static readonly Color CardBase = new Color(0.14f, 0.13f, 0.2f, 1f);

        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text bagText;
        [SerializeField] private Button sellButton;
        [SerializeField] private TMP_Text goldText;

        [SerializeField] private List<Button> cardButtons = new List<Button>();
        private readonly List<TMP_Text> cardTexts = new List<TMP_Text>();
        [SerializeField] private Button rerollButton;
        [SerializeField] private Button nextButton;

        private MorningShop shop;
        private CurrencyContainer wallet;
        private BackpackGrid bag;
        private WagonLayout layout;
        private IReadOnlyList<WagonPartData> deck;
        private Action onDone;

        /// <summary>버튼 글자를 찾고 클릭을 구독한 뒤 닫아 둔다.</summary>
        private void Awake()
        {
            for (int i = 0; i < cardButtons.Count; i++)
            {
                int index = i;
                cardTexts.Add(cardButtons[i].GetComponentInChildren<TMP_Text>(true));
                cardButtons[i].onClick.AddListener(() => shop.TryBuy(index, wallet, layout));
            }
            sellButton.onClick.AddListener(HandleSell);
            rerollButton.onClick.AddListener(HandleReroll);
            nextButton.onClick.AddListener(HandleNext);
            root.SetActive(false);
        }

        /// <summary>버튼과 모델 구독을 푼다.</summary>
        private void OnDestroy()
        {
            foreach (Button button in cardButtons) button.onClick.RemoveAllListeners();
            sellButton.onClick.RemoveListener(HandleSell);
            rerollButton.onClick.RemoveListener(HandleReroll);
            nextButton.onClick.RemoveListener(HandleNext);
            Unsubscribe();
        }

        /// <summary>장사 모델·지갑·가방·마차·덱을 받아 진열을 새로 뽑고 창을 띄운다.</summary>
        /// <param name="target">장사 모델</param>
        /// <param name="currency">지갑</param>
        /// <param name="backpack">팔 가방</param>
        /// <param name="wagonLayout">산 카드를 넣을 마차</param>
        /// <param name="cards">이번 판 덱</param>
        /// <param name="done">다음(마차 손질)을 누르면 부를 콜백</param>
        public void Show(MorningShop target, CurrencyContainer currency, BackpackGrid backpack, WagonLayout wagonLayout, IReadOnlyList<WagonPartData> cards, Action done)
        {
            Unsubscribe();
            shop = target;
            wallet = currency;
            bag = backpack;
            layout = wagonLayout;
            deck = cards;
            onDone = done;
            shop.OnChanged += Refresh;
            wallet.OnCurrencyChanged += HandleCurrencyChanged;
            bag.OnChanged += Refresh;
            shop.Roll(deck);
            root.SetActive(true);
            Refresh();
        }

        /// <summary>가방 가치·골드·진열 카드(이름·설명·가격, 팔린 칸은 비활성)를 다시 그린다.</summary>
        private void Refresh()
        {
            if (shop == null) return;
            int value = MorningShop.BagValue(bag);
            bagText.text = $"가방 전리품 {bag.Items.Count}종 · 판매 가치 <color=#FFD54A>{value} 골드</color>";
            sellButton.interactable = value > 0;
            double gold = wallet.Get(ECurrencyType.Gold);
            goldText.text = $"보유 <color=#FFD54A>{gold:0} 골드</color>";
            for (int i = 0; i < cardButtons.Count; i++)
            {
                WagonPartData data = i < shop.Offers.Count ? shop.Offers[i] : null;
                cardButtons[i].interactable = data != null && gold >= data.Price;
                cardButtons[i].image.color = data != null ? Color.Lerp(CardBase, data.Color, 0.3f) : CardBase;
                cardTexts[i].text = data == null ? "<color=#888888>팔림</color>" : $"<b>{data.DisplayName}</b>\n<size=70%>{EquipmentText.PartSummary(data)}</size>\n\n<color=#FFD54A>{data.Price} 골드</color>";
            }
            rerollButton.interactable = gold >= MorningShop.REROLL_COST;
        }

        /// <summary>골드가 바뀌면 다시 그린다.</summary>
        /// <param name="type">바뀐 재화</param>
        /// <param name="oldValue">바뀌기 전</param>
        /// <param name="newValue">바뀐 뒤</param>
        private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
        {
            if (type == ECurrencyType.Gold) Refresh();
        }

        /// <summary>가방을 모두 판다.</summary>
        private void HandleSell()
        {
            shop.SellAll(bag, wallet);
        }

        /// <summary>진열을 다시 뽑는다.</summary>
        private void HandleReroll()
        {
            shop.TryReroll(deck, wallet);
        }

        /// <summary>창을 닫고 다음 단계(마차 손질)를 부른다.</summary>
        private void HandleNext()
        {
            root.SetActive(false);
            Unsubscribe();
            Action callback = onDone;
            onDone = null;
            callback?.Invoke();
        }

        /// <summary>모델·지갑·가방 구독을 푼다.</summary>
        private void Unsubscribe()
        {
            if (shop != null) shop.OnChanged -= Refresh;
            if (wallet != null) wallet.OnCurrencyChanged -= HandleCurrencyChanged;
            if (bag != null) bag.OnChanged -= Refresh;
            shop = null;
        }
    }
}
