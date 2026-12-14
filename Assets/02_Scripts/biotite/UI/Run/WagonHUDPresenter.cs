using System;
using System.Collections.Generic;
using Combat;
using Currencies;
using Stats;
using UnityEngine;

namespace UISystem
{
    // 마차·재화와 HUD를 잇는다: 체력·재화가 바뀌면 다시 그리고, 마차가 맞으면 받은 피해 숫자를 띄운다 (스킬 칸은 비운다)
    public class WagonHUDPresenter : IDisposable
    {
        private readonly Entity wagon;
        private readonly CurrencyContainer currency;
        private readonly PlayerHUD view;

        /// <summary>지금 값을 그리고 마차·재화 이벤트를 구독한다.</summary>
        /// <param name="wagon">마차</param>
        /// <param name="currency">플레이어 지갑</param>
        /// <param name="view">HUD</param>
        public WagonHUDPresenter(Entity wagon, CurrencyContainer currency, PlayerHUD view)
        {
            this.wagon = wagon;
            this.currency = currency;
            this.view = view;
            view.SetBattleVisible(true);
            view.SetBasicAttack(null);
            view.SetSkills(new List<Sprite>());
            DrawHp();
            foreach (ECurrencyType type in Enum.GetValues(typeof(ECurrencyType))) if (type != ECurrencyType.None) view.SetCurrency(type, currency.Get(type));
            wagon.Stats.OnStatChanged += HandleStatChanged;
            wagon.OnDamaged += HandleDamaged;
            currency.OnCurrencyChanged += HandleCurrencyChanged;
        }

        /// <summary>체력을 그린다.</summary>
        private void DrawHp()
        {
            view.SetHp(wagon.Hp, wagon.MaxHp);
        }

        /// <summary>체력이나 최대 체력이 바뀌면 다시 그린다.</summary>
        /// <param name="type">바뀐 스탯</param>
        /// <param name="oldValue">바뀌기 전</param>
        /// <param name="newValue">바뀐 뒤</param>
        private void HandleStatChanged(EStatType type, double oldValue, double newValue)
        {
            if (type == EStatType.Hp || type == EStatType.MaxHp) DrawHp();
        }

        /// <summary>받은 피해 숫자를 띄운다.</summary>
        /// <param name="entity">맞은 마차</param>
        /// <param name="result">받은 피해</param>
        private void HandleDamaged(Entity entity, DamageResult result)
        {
            view.ShowDamage(result);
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
            if (wagon != null && wagon.Stats != null) wagon.Stats.OnStatChanged -= HandleStatChanged;
            if (wagon != null) wagon.OnDamaged -= HandleDamaged;
            currency.OnCurrencyChanged -= HandleCurrencyChanged;
        }
    }
}
