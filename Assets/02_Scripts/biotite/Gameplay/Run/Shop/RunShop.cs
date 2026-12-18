using System;
using System.Collections.Generic;
using Currencies;
using WagonSystem;

namespace RunSystem
{
    // 매 판 준비 때 여는 상점: 덱에서 뽑힌 기물을 골드로 사서 창고에 넣는다 (다시 뽑기·되팔기 가능)
    public class RunShop
    {
        public const int OFFER_COUNT = 5;    // 진열 기물 수
        public const int REROLL_COST = 1;    // 다시 뽑기 비용 (골드)
        private const double SELL_RATE = 0.5d;   // 되팔 때 가격 비율
        public const int PLANK_GAP = 2;      // 판자 없이 지나갈 수 있는 최대 판 수

        private readonly RunDeck deck;
        private readonly CurrencyContainer wallet;
        private readonly WagonLayout layout;
        private readonly List<WagonPartData> offers = new List<WagonPartData>();   // 팔린 칸은 null
        private int round;   // 지금 진열의 판 번호
        private int usedFree;   // 이번 준비에서 쓴 무료 다시 뽑기 수
        private int lastPlankRound;   // 판자를 마지막으로 진열한 판

        public IReadOnlyList<WagonPartData> Offers => offers;
        public double Gold => wallet.Get(ECurrencyType.Gold);

        public int FreeRerolls => Math.Max(0, (int)layout.SumTrait(ETrait.FreeReroll) - usedFree);   // 남은 무료 다시 뽑기 수
        public bool CanReroll => FreeRerolls > 0 || Gold >= REROLL_COST;

        public event Action OnChanged;   // 진열이나 골드가 바뀜

        /// <summary>기물을 뽑을 덱, 값을 낼 지갑, 산 기물을 넣을 조립을 받는다.</summary>
        /// <param name="deck">이번 판 덱</param>
        /// <param name="wallet">지갑</param>
        /// <param name="layout">마차 조립</param>
        public RunShop(RunDeck deck, CurrencyContainer wallet, WagonLayout layout)
        {
            this.deck = deck;
            this.wallet = wallet;
            this.layout = layout;
        }

        /// <summary>그 판의 등급 확률로 기물을 새로 진열한다 (판자가 오래 안 나왔으면 새 판의 첫 진열에 하나 넣는다).</summary>
        /// <param name="targetRound">판 번호</param>
        public void Roll(int targetRound)
        {
            bool isNewRound = round != targetRound;
            if (isNewRound) usedFree = 0;
            round = targetRound;
            offers.Clear();
            for (int i = 0; i < OFFER_COUNT; i++) offers.Add(deck.Draw(round));
            if (isNewRound && !HasPlank() && round - lastPlankRound > PLANK_GAP) offers[OFFER_COUNT - 1] = deck.DrawPlank(round);
            if (HasPlank()) lastPlankRound = round;
            OnChanged?.Invoke();
        }

        /// <summary>지금 진열에 판자가 있는지 본다.</summary>
        /// <returns>판자가 있는지</returns>
        private bool HasPlank()
        {
            return offers.Exists(piece => piece != null && piece.Kind == EWagonPartKind.Plank);
        }

        /// <summary>무료 횟수나 골드를 써서 진열을 다시 뽑는다.</summary>
        /// <returns>다시 뽑았는지</returns>
        public bool TryReroll()
        {
            if (FreeRerolls > 0) usedFree++;
            else if (!wallet.TrySpend(ECurrencyType.Gold, REROLL_COST)) return false;
            Roll(round);
            return true;
        }

        /// <summary>골드를 내고 진열 기물을 사서 창고에 넣는다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <returns>샀는지</returns>
        public bool TryBuy(int index)
        {
            if (index < 0 || index >= offers.Count || offers[index] == null) return false;
            WagonPartData piece = offers[index];
            if (!wallet.TrySpend(ECurrencyType.Gold, piece.Price)) return false;
            offers[index] = null;
            layout.AddToStorage(piece);
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>기물을 팔 때 받는 골드를 구한다 (놓아 둔 판마다 비싸지는 기물은 그만큼 더한다).</summary>
        /// <param name="piece">기물</param>
        /// <param name="growth">성장 횟수 (놓을 때 1)</param>
        /// <returns>골드 (소수점 버림)</returns>
        public static double GetSellPrice(WagonPartData piece, int growth = 1)
        {
            double grown = 0d;
            foreach (PieceRule rule in piece.Rules) if (rule is TraitRule trait && trait.Trait == ETrait.SellGrow) grown += trait.Value * (growth - 1);
            return Math.Floor(piece.Price * SELL_RATE + grown);
        }

        /// <summary>마차에 놓인 기물을 판다.</summary>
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
