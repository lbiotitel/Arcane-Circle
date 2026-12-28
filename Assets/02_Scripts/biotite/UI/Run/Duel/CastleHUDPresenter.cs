using System;
using Combat;
using Currencies;
using Stats;
using WagonSystem;

namespace UISystem
{
    // 부대 체력·재화와 HUD를 잇는다: 체력·보호막·재화가 바뀌면 다시 그린다
    public class CastleHUDPresenter : IDisposable
    {
        private readonly Castle castle;
        private readonly CurrencyContainer currency;
        private readonly PlayerHUD view;

        /// <summary>지금 값을 그리고 성·재화 이벤트를 구독한다.</summary>
        /// <param name="castle">성</param>
        /// <param name="currency">플레이어 지갑</param>
        /// <param name="view">HUD</param>
        public CastleHUDPresenter(Castle castle, CurrencyContainer currency, PlayerHUD view)
        {
            this.castle = castle;
            this.currency = currency;
            this.view = view;
            view.SetBattleVisible(true);
            DrawHp();
            foreach (ECurrencyType type in Enum.GetValues(typeof(ECurrencyType))) if (type != ECurrencyType.None) view.SetCurrency(type, currency.Get(type));
            castle.OnHpChanged += DrawHp;
            currency.OnCurrencyChanged += HandleCurrencyChanged;
        }

        /// <summary>부대의 체력과 보호막을 그린다.</summary>
        private void DrawHp()
        {
            view.SetHp(castle.Hp, castle.MaxHp);
            view.SetShield(castle.Shield);
        }

        /// <summary>재화가 늘면 획득 연출로, 줄면 바로 다시 그린다.</summary>
        /// <param name="type">바뀐 재화</param>
        /// <param name="oldValue">바뀌기 전</param>
        /// <param name="newValue">바뀐 뒤</param>
        private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
        {
            if (newValue > oldValue) view.PlayGain(type, newValue);
            else view.SetCurrency(type, newValue);
        }

        /// <summary>구독을 푼다.</summary>
        public void Dispose()
        {
            if (castle != null) castle.OnHpChanged -= DrawHp;
            currency.OnCurrencyChanged -= HandleCurrencyChanged;
        }
    }
}
