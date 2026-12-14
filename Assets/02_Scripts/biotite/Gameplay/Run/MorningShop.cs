using System.Collections.Generic;
using System;
using Currencies;
using Items;
using WagonSystem;

namespace RunSystem
{
    // 아침 길거리 장사: 가방 전리품을 골드로 팔고, 덱에서 뽑힌 카드를 골드로 사서 창고에 넣는다 (다시 뽑기 가능)
    public class MorningShop
    {
        private const int OFFER_COUNT = 4;   // 진열 카드 수
        public const int REROLL_COST = 10;   // 다시 뽑기 비용 (골드)

        private readonly List<WagonPartData> offers = new List<WagonPartData>();   // 팔린 칸은 null
        private readonly Random random = new Random();

        public IReadOnlyList<WagonPartData> Offers => offers;

        public event Action OnChanged;   // 진열이 바뀜

        /// <summary>가방 전리품의 판매 가치를 더한다.</summary>
        /// <param name="bag">가방</param>
        /// <returns>가치 (골드)</returns>
        public static int BagValue(BackpackGrid bag)
        {
            int value = 0;
            foreach (BackpackItem item in bag.Items) value += item.Loot.Price * item.Count;
            return value;
        }

        /// <summary>가방 전리품을 모두 팔아 골드를 더하고 가방을 비운다.</summary>
        /// <param name="bag">가방</param>
        /// <param name="wallet">골드를 받을 지갑</param>
        /// <returns>번 골드</returns>
        public int SellAll(BackpackGrid bag, CurrencyContainer wallet)
        {
            int value = BagValue(bag);
            bag.Clear();
            if (value > 0) wallet.Add(ECurrencyType.Gold, value);
            return value;
        }

        /// <summary>덱에서 진열 카드를 새로 뽑는다 (같은 카드가 여러 칸에 나올 수 있다).</summary>
        /// <param name="deck">이번 판 덱</param>
        public void Roll(IReadOnlyList<WagonPartData> deck)
        {
            offers.Clear();
            for (int i = 0; i < OFFER_COUNT && deck.Count > 0; i++) offers.Add(deck[random.Next(deck.Count)]);
            OnChanged?.Invoke();
        }

        /// <summary>골드를 내고 진열을 다시 뽑는다.</summary>
        /// <param name="deck">이번 판 덱</param>
        /// <param name="wallet">지갑</param>
        /// <returns>다시 뽑았는지</returns>
        public bool TryReroll(IReadOnlyList<WagonPartData> deck, CurrencyContainer wallet)
        {
            if (!wallet.TrySpend(ECurrencyType.Gold, REROLL_COST)) return false;
            Roll(deck);
            return true;
        }

        /// <summary>골드를 내고 진열 카드를 사서 마차 창고에 넣는다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <param name="wallet">지갑</param>
        /// <param name="layout">카드를 받을 마차 조립</param>
        /// <returns>샀는지</returns>
        public bool TryBuy(int index, CurrencyContainer wallet, WagonLayout layout)
        {
            if (index < 0 || index >= offers.Count || offers[index] == null) return false;
            if (!wallet.TrySpend(ECurrencyType.Gold, offers[index].Price)) return false;
            layout.AddToStorage(offers[index]);
            offers[index] = null;
            OnChanged?.Invoke();
            return true;
        }
    }
}
