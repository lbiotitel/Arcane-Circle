using RunSystem;

namespace RunStates
{
    // 실시간 대결: 멈춤과 배속이 없고, 승패가 정해지면 방의 하트와 순위에 반영한다
    public class RealtimeDuelState : DuelState
    {
        private readonly Lobby lobby;

        /// <summary>판 묶음과 방을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="lobby">방</param>
        public RealtimeDuelState(RunContext context, Lobby lobby) : base(context)
        {
            this.lobby = lobby;
        }

        /// <summary>종족 패시브 대신 두 사람이 고른 칙령을 걸고 대결을 시작한다.</summary>
        public override void Enter()
        {
            context.Duel.PlayerTraits = lobby.Player.Traits;
            context.Duel.EnemyTraits = lobby.Opponent.Traits;
            base.Enter();
        }

        /// <summary>모두 같은 속도로 보도록 배속 버튼을 숨긴다.</summary>
        protected override void ShowSpeed()
        {
            context.SpeedUI.Hide();
        }

        /// <summary>결과를 적고 방에 알린다.</summary>
        /// <param name="outcome">대결 결과</param>
        protected override void Record(EDuelOutcome outcome)
        {
            base.Record(outcome);
            lobby.Finish(outcome);
        }
    }
}
