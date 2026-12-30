using Currencies;
using RunSystem;

namespace RunStates
{
    // 실시간 결과: 트로피 없이 남은 사람 수를 보이고, 순위가 정해지면 정산으로 넘긴다 (하트는 방이 이미 뺐다)
    public class RealtimeResultState : ResultState
    {
        private readonly Lobby lobby;
        protected override bool IsRunOver => lobby.IsOver;

        /// <summary>판 묶음과 방을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="lobby">방</param>
        public RealtimeResultState(RunContext context, Lobby lobby) : base(context)
        {
            this.lobby = lobby;
        }

        /// <summary>승리와 남은 사람 수를 띄운다.</summary>
        protected override void ApplyWin()
        {
            context.OutcomeUI.ShowStanding("승리", $"남은 성 {lobby.AliveCount}곳", "다음", true);
        }

        /// <summary>위로금을 주고 깨지는 하트를 띄운다.</summary>
        protected override void ApplyLose()
        {
            context.Wallet.Add(ECurrencyType.Gold, context.Map.LoseGold);
            context.OutcomeUI.ShowLose(context.Record, context.Map.LoseGold);
        }

        /// <summary>다음 판 앞에 칙령이나 공동 시장이 있으면 그쪽으로, 없으면 준비로 넘긴다.</summary>
        protected override void GoNext()
        {
            int next = context.Record.Round + 1;
            if (lobby.IsEdictRound(next)) context.Machine.ChangeState<EdictState>();
            else if (lobby.IsMarketRound(next)) context.Machine.ChangeState<MarketState>();
            else base.GoNext();
        }

        /// <summary>무승부와 남은 사람 수를 띄운다.</summary>
        protected override void ApplyDraw()
        {
            context.OutcomeUI.ShowStanding("무승부", $"남은 성 {lobby.AliveCount}곳", "다음", true);
        }
    }
}
