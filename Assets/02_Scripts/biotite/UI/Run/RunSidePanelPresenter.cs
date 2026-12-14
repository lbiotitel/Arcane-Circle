using System;
using Currencies;
using Items;

namespace UISystem
{
    // 지갑과 짐 더미가 바뀌면 옆 패널에 정수·골드와 짐 칸·개수를 다시 그린다
    public class RunSidePanelPresenter : IDisposable
    {
        private readonly CurrencyContainer wallet;
        private readonly LootContainer pile;   // 낮에 쌓이는 짐 더미
        private readonly RunnerSidePanel view;

        /// <summary>지금 값을 그리고 지갑·짐 더미 이벤트를 구독한다.</summary>
        /// <param name="wallet">플레이어 지갑</param>
        /// <param name="pile">짐 더미</param>
        /// <param name="view">옆 패널</param>
        public RunSidePanelPresenter(CurrencyContainer wallet, LootContainer pile, RunnerSidePanel view)
        {
            this.wallet = wallet;
            this.pile = pile;
            this.view = view;
            DrawCurrency();
            DrawPileCount();
            wallet.OnCurrencyChanged += HandleCurrencyChanged;
            pile.OnLootChanged += HandleLootChanged;
        }

        /// <summary>보유 정수와 골드를 그린다.</summary>
        private void DrawCurrency()
        {
            view.SetCurrency(wallet.Get(ECurrencyType.Essence), wallet.Get(ECurrencyType.Gold));
        }

        /// <summary>짐 더미 전체 개수를 그린다.</summary>
        private void DrawPileCount()
        {
            int total = 0;
            foreach (int count in pile.Counts.Values) total += count;
            view.SetPile(total);
        }

        /// <summary>재화가 바뀌면 다시 그린다.</summary>
        /// <param name="type">바뀐 재화</param>
        /// <param name="oldValue">바뀌기 전</param>
        /// <param name="newValue">바뀐 뒤</param>
        private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
        {
            DrawCurrency();
        }

        /// <summary>짐 더미가 바뀌면 그 칸과 전체 개수를 다시 그린다.</summary>
        /// <param name="loot">바뀐 전리품</param>
        /// <param name="oldCount">바뀌기 전 개수</param>
        /// <param name="newCount">바뀐 뒤 개수</param>
        private void HandleLootChanged(LootData loot, int oldCount, int newCount)
        {
            view.SetLoot(loot, newCount);
            DrawPileCount();
        }

        /// <summary>구독을 푼다.</summary>
        public void Dispose()
        {
            wallet.OnCurrencyChanged -= HandleCurrencyChanged;
            pile.OnLootChanged -= HandleLootChanged;
        }
    }
}
