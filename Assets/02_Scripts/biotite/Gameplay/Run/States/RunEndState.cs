using System;
using Currencies;
using RunSystem;
using StateMachineSystem;

namespace RunStates
{
    // 정산: 판 안의 골드를 비우고 모은 트로피와 판 수를 띄운 뒤, "타이틀로"를 누르면 끝낸다
    public class RunEndState : State
    {
        protected readonly RunContext context;
        private readonly Action finish;

        /// <summary>판 묶음과 판을 끝낼 콜백을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="finish">정산을 닫으면 부를 콜백 (타이틀로 돌아감)</param>
        public RunEndState(RunContext context, Action finish)
        {
            this.context = context;
            this.finish = finish;
        }

        /// <summary>골드를 비우고 정산을 띄운다.</summary>
        public override void Enter()
        {
            double gold = context.Wallet.Get(ECurrencyType.Gold);
            if (gold > 0d) context.Wallet.TrySpend(ECurrencyType.Gold, gold);
            ShowEnd();
            context.OutcomeUI.OnNextClicked += HandleConfirmed;
        }

        /// <summary>구독을 풀고 정산을 닫는다.</summary>
        public override void Exit()
        {
            context.OutcomeUI.OnNextClicked -= HandleConfirmed;
            context.OutcomeUI.Hide();
        }

        /// <summary>모은 트로피와 판 수를 띄운다.</summary>
        protected virtual void ShowEnd()
        {
            context.OutcomeUI.ShowEnd(context.Record);
        }

        /// <summary>정산을 닫으면 판을 끝낸다.</summary>
        private void HandleConfirmed()
        {
            context.OutcomeUI.OnNextClicked -= HandleConfirmed;
            finish();
        }
    }
}
