using System;
using Currencies;
using RunSystem;
using StateMachineSystem;
using UnityEngine;

namespace RunStates
{
    // 쓰러짐: 세상을 멈추고 판 안의 골드를 잃은 뒤 정산(날·거리·부순 마차·얻은 정수·잃은 골드·마지막 대결에서 준 피해)을 띄우고, "종족 선택으로"를 누르면 판을 끝낸다
    public class DeadState : State
    {
        private readonly RunContext context;
        private readonly Action finish;

        /// <summary>판 묶음과 판을 끝낼 콜백을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="finish">정산을 닫으면 부를 콜백 (종족 선택으로 돌아감)</param>
        public DeadState(RunContext context, Action finish)
        {
            this.context = context;
            this.finish = finish;
        }

        /// <summary>세상을 멈추고 골드를 비운 뒤 정산을 띄운다.</summary>
        public override void Enter()
        {
            Time.timeScale = 1f;
            context.StopWorld();
            double lostGold = context.Wallet.Get(ECurrencyType.Gold);
            if (lostGold > 0d) context.Wallet.TrySpend(ECurrencyType.Gold, lostGold);
            double essence = context.Wallet.Get(ECurrencyType.Essence) - context.StartEssence;
            context.HUD.ShowDeath(context.Day, context.Route.Distance, context.Wins, essence, lostGold, context.Duel.Tally.Total);
            context.HUD.OnDeathConfirmed += HandleConfirmed;
        }

        /// <summary>구독을 풀고 정산을 닫는다.</summary>
        public override void Exit()
        {
            context.HUD.OnDeathConfirmed -= HandleConfirmed;
            context.HUD.HideDeath();
        }

        /// <summary>정산을 닫으면 판을 끝낸다.</summary>
        private void HandleConfirmed()
        {
            context.HUD.OnDeathConfirmed -= HandleConfirmed;
            finish();
        }
    }
}
