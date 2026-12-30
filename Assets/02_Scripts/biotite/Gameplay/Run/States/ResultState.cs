using Currencies;
using RunSystem;
using StateMachineSystem;

namespace RunStates
{
    // 대결 결과: 이기면 트로피를 얻고, 지면 하트를 잃고 위로금을 받으며, 비기면 그대로 두고, 결과를 다 보면 다음 준비로 (끝났으면 정산으로) 넘긴다
    public class ResultState : State
    {
        protected readonly RunContext context;
        protected virtual bool IsRunOver => context.Record.IsOver;   // 판이 끝나 정산할지

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public ResultState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>성적과 재화를 반영하고 성장형 기물을 키우고 합체·변신시킨 뒤 결과 창을 띄운다.</summary>
        public override void Enter()
        {
            Pvp.PvpServer.RecordDuel(Pvp.DuelRecord.From(context));   // 트로피·하트 반영 전 상태로 통계 기록
            if (context.Won) ApplyWin();
            else if (context.Outcome == EDuelOutcome.Lose) ApplyLose();
            else ApplyDraw();
            context.Layout.Grow();
            context.Layout.Evolve(context.Map.Fusions, context.Deck.DrawOf);
            context.OutcomeUI.OnNextClicked += HandleNext;
            context.Saver.EndDuel();
        }

        /// <summary>구독을 풀고 결과 창을 닫는다.</summary>
        public override void Exit()
        {
            context.OutcomeUI.OnNextClicked -= HandleNext;
            context.OutcomeUI.Hide();
        }

        /// <summary>트로피를 준다.</summary>
        protected virtual void ApplyWin()
        {
            context.Record.Win();
            context.OutcomeUI.ShowWin(context.Record);
        }

        /// <summary>하트를 빼고 위로금을 준다.</summary>
        protected virtual void ApplyLose()
        {
            context.Record.Lose();
            context.Wallet.Add(ECurrencyType.Gold, context.Map.LoseGold);
            context.OutcomeUI.ShowLose(context.Record, context.Map.LoseGold);
        }

        /// <summary>비긴 결과를 띄운다.</summary>
        protected virtual void ApplyDraw()
        {
            context.OutcomeUI.ShowDraw(context.Record);
        }

        /// <summary>판이 끝났으면 정산으로, 아니면 다음 준비로 넘긴다.</summary>
        private void HandleNext()
        {
            if (IsRunOver) context.Machine.ChangeState<RunEndState>();
            else GoNext();
        }

        /// <summary>다음 준비로 넘긴다.</summary>
        protected virtual void GoNext()
        {
            context.Machine.ChangeState<PrepState>();
        }
    }
}
