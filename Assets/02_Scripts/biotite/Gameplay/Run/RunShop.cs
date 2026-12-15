using System;
using System.Collections.Generic;
using Currencies;
using WagonSystem;

namespace RunSystem
{
    // 매 판 준비 때 여는 상점: 덱에서 뽑힌 카드를 골드로 사서 창고에 넣는다 (다시 뽑기 가능)
    public class RunShop
    {
        public const int OFFER_COUNT = 5;    // 진열 카드 수
        public const int REROLL_COST = 10;   // 다시 뽑기 비용 (골드)

        private readonly RunDeck deck;
        private readonly CurrencyContainer wallet;
        private readonly WagonLayout layout;
        private readonly List<WagonPartData> offers = new List<WagonPartData>();   // 팔린 칸은 null
        private int round;   // 지금 진열의 판 번호

        public IReadOnlyList<WagonPartData> Offers => offers;
        public double Gold => wallet.Get(ECurrencyType.Gold);

        public event Action OnChanged;   // 진열이나 골드가 바뀜

        /// <summary>카드를 뽑을 덱, 값을 낼 지갑, 산 카드를 넣을 조립을 받는다.</summary>
        /// <param name="deck">이번 판 덱</param>
        /// <param name="wallet">지갑</param>
        /// <param name="layout">마차 조립</param>
        public RunShop(RunDeck deck, CurrencyContainer wallet, WagonLayout layout)
        {
            this.deck = deck;
            this.wallet = wallet;
            this.layout = layout;
        }

        /// <summary>그 판의 등급 확률로 카드를 새로 진열한다.</summary>
        /// <param name="targetRound">판 번호</param>
        public void Roll(int targetRound)
        {
            round = targetRound;
            offers.Clear();
            for (int i = 0; i < OFFER_COUNT; i++) offers.Add(deck.Draw(round));
            OnChanged?.Invoke();
        }

        /// <summary>골드를 내고 진열을 다시 뽑는다.</summary>
        /// <returns>다시 뽑았는지</returns>
        public bool TryReroll()
        {
            if (!wallet.TrySpend(ECurrencyType.Gold, REROLL_COST)) return false;
            Roll(round);
            return true;
        }

        /// <summary>골드를 내고 진열 카드를 사서 창고에 넣는다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <returns>샀는지</returns>
        public bool TryBuy(int index)
        {
            if (index < 0 || index >= offers.Count || offers[index] == null) return false;
            WagonPartData card = offers[index];
            if (!wallet.TrySpend(ECurrencyType.Gold, card.Price)) return false;
            offers[index] = null;
            layout.AddToStorage(card);
            OnChanged?.Invoke();
            return true;
        }
    }
}
