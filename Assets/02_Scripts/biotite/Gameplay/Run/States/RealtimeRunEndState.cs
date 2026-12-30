using System;
using RunSystem;

namespace RunStates
{
    // 실시간 정산: 트로피 대신 최종 순위를 띄운다
    public class RealtimeRunEndState : RunEndState
    {
        private readonly Lobby lobby;

        /// <summary>판 묶음과 방, 판을 끝낼 콜백을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="lobby">방</param>
        /// <param name="finish">정산을 닫으면 부를 콜백</param>
        public RealtimeRunEndState(RunContext context, Lobby lobby, Action finish) : base(context, finish)
        {
            this.lobby = lobby;
        }

        /// <summary>최종 순위와 버틴 판 수를 띄운다.</summary>
        protected override void ShowEnd()
        {
            int rank = lobby.Player.Rank;
            context.OutcomeUI.ShowStanding($"{rank}위", $"{context.Record.Round}판까지 겨룸", "타이틀로", rank == 1);
        }
    }
}
