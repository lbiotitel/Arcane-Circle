using System;
using System.Collections.Generic;
using Currencies;
using CastleSystem;

namespace RunSystem
{
    // 매 판 준비 때 여는 상점: 덱에서 뽑힌 기물을 골드로 사서 창고에 넣는다 (다시 뽑기·되팔기·할인·잠금)
    public class RunShop
    {
        public const int OFFER_COUNT = 5;    // 진열 기물 수
        public const int REROLL_COST = 1;    // 다시 뽑기 비용 (골드)
        private const double SELL_RATE = 0.5d;   // 되팔 때 가격 비율
        private const double DISCOUNT_RATE = 0.5d;   // 할인된 기물의 가격 비율 (소수점 올림)

        private readonly RunDeck deck;
        private readonly CurrencyContainer wallet;
        private readonly CastleLayout layout;

        private readonly List<PieceData> offers = new List<PieceData>(new PieceData[OFFER_COUNT]);   // 팔린 칸은 null
        private readonly int[] prices = new int[OFFER_COUNT];        // 칸마다 파는 값 (할인 반영)
        private readonly bool[] isLocked = new bool[OFFER_COUNT];    // 칸마다 새로 뽑아도 남길지

        private int round;   // 지금 진열의 판 번호

        public IReadOnlyList<PieceData> Offers => offers;
        public double Gold => wallet.Get(ECurrencyType.Gold);

        public bool CanReroll => Gold >= REROLL_COST && Array.IndexOf(isLocked, false) >= 0;   // 모두 잠갔으면 뽑을 칸이 없다

        public event Action OnChanged;   // 진열이나 골드가 바뀜

        /// <summary>기물을 뽑을 덱, 값을 낼 지갑, 산 기물을 넣을 조립을 받는다.</summary>
        /// <param name="deck">이번 판 덱</param>
        /// <param name="wallet">지갑</param>
        /// <param name="layout">성 조립</param>
        public RunShop(RunDeck deck, CurrencyContainer wallet, CastleLayout layout)
        {
            this.deck = deck;
            this.wallet = wallet;
            this.layout = layout;
        }

        /// <summary>그 판의 등급 확률로 잠그지 않은 칸을 새로 진열한다.</summary>
        /// <param name="targetRound">판 번호</param>
        public void Roll(int targetRound)
        {
            round = targetRound;
            for (int i = 0; i < OFFER_COUNT; i++) if (!isLocked[i]) SetOffer(i, deck.Draw(round));
            OnChanged?.Invoke();
        }

        /// <summary>저장한 진열로 되돌린다.</summary>
        /// <param name="savedRound">진열의 판 번호</param>
        /// <param name="savedOffers">칸마다 기물, 팔린 칸은 null</param>
        /// <param name="savedPrices">칸마다 파는 값</param>
        /// <param name="savedLocks">칸마다 잠갔는지</param>
        public void Restore(int savedRound, IReadOnlyList<PieceData> savedOffers, IReadOnlyList<int> savedPrices, IReadOnlyList<bool> savedLocks)
        {
            round = savedRound;
            for (int i = 0; i < OFFER_COUNT; i++)
            {
                offers[i] = savedOffers[i];
                prices[i] = savedPrices[i];
                isLocked[i] = savedLocks[i];
            }
            OnChanged?.Invoke();
        }

        /// <summary>칸에 기물을 놓고 할인할지 뽑아 값을 정한다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <param name="piece">기물, 없으면 null</param>
        private void SetOffer(int index, PieceData piece)
        {
            offers[index] = piece;
            if (piece == null) prices[index] = 0;
            else prices[index] = deck.RollDiscount(round) ? (int)Math.Ceiling(piece.Price * DISCOUNT_RATE) : piece.Price;
        }

        /// <summary>진열 기물을 지금 파는 값을 준다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <returns>골드 (할인 반영)</returns>
        public int PriceOf(int index)
        {
            return prices[index];
        }

        /// <summary>새로 뽑아도 남게 잠근 칸인지 본다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <returns>잠갔는지</returns>
        public bool IsLocked(int index)
        {
            return isLocked[index];
        }

        /// <summary>진열 기물을 새로 뽑아도 남게 잠그거나 푼다 (팔린 칸은 그대로).</summary>
        /// <param name="index">진열 칸 번호</param>
        public void ToggleLock(int index)
        {
            if (offers[index] == null) return;
            isLocked[index] = !isLocked[index];
            OnChanged?.Invoke();
        }

        /// <summary>골드를 써서 잠그지 않은 칸을 다시 뽑는다 (모두 잠갔으면 뽑지 않는다).</summary>
        /// <returns>다시 뽑았는지</returns>
        public bool TryReroll()
        {
            if (!CanReroll || !wallet.TrySpend(ECurrencyType.Gold, REROLL_COST)) return false;
            Roll(round);
            return true;
        }

        /// <summary>골드를 내고 진열 기물을 사서 창고에 넣는다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <returns>샀는지</returns>
        public bool TryBuy(int index)
        {
            if (index < 0 || index >= offers.Count || offers[index] == null) return false;
            PieceData piece = offers[index];
            if (!wallet.TrySpend(ECurrencyType.Gold, prices[index])) return false;
            offers[index] = null;
            isLocked[index] = false;
            layout.AddToStorage(piece);
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>기물을 팔 때 받는 골드를 구한다 (놓아 둔 판마다 비싸지는 기물은 그만큼 더한다).</summary>
        /// <param name="piece">기물</param>
        /// <param name="growth">성장 횟수 (놓을 때 1)</param>
        /// <returns>골드 (소수점 버림)</returns>
        public static double GetSellPrice(PieceData piece, int growth = 1)
        {
            double grown = 0d;
            foreach (PassiveAbility passive in piece.Passives) foreach (PassiveEffect effect in passive.Effects) if (effect is SellPriceGrowthPassiveEffect sell) grown += sell.Gold * (growth - 1);
            return Math.Floor(piece.Price * SELL_RATE + grown);
        }

        /// <summary>성에 놓인 기물을 판다.</summary>
        /// <param name="part">팔 기물</param>
        /// <returns>팔았는지 (타워나 들 수 없는 판자면 false)</returns>
        public bool TrySell(PlacedPart part)
        {
            if (part.Data.IsTower || !layout.TryRemove(part)) return false;
            Earn(GetSellPrice(part.Data, part.Growth));
            return true;
        }

        /// <summary>창고 기물을 판다.</summary>
        /// <param name="storageIndex">창고 칸 번호</param>
        /// <returns>팔았는지 (타워면 false)</returns>
        public bool TrySellStored(int storageIndex)
        {
            if (storageIndex < 0 || storageIndex >= layout.Storage.Count) return false;
            StoredPart stored = layout.Storage[storageIndex];
            if (stored.Data.IsTower || !layout.TryRemoveStored(storageIndex)) return false;
            Earn(GetSellPrice(stored.Data, stored.Growth));
            return true;
        }

        /// <summary>판 값을 지갑에 넣고 알린다.</summary>
        /// <param name="gold">받을 골드</param>
        private void Earn(double gold)
        {
            wallet.Add(ECurrencyType.Gold, gold);
            OnChanged?.Invoke();
        }
    }
}
