using System.Threading;
using Cysharp.Threading.Tasks;
using RunSystem;
using StateMachineSystem;

namespace RunStates
{
    // 성 대결: 적 성이 솟으면 두 부대가 줄을 섰다가 돌격해 자동으로 싸우고, 성벽이 부서진 쪽에 따라 결과를 적고 넘긴다
    public class DuelState : State
    {
        protected readonly RunContext context;
        private CancellationTokenSource flow;   // 시작·마무리 진행, 상태를 나가면 멈춘다

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public DuelState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>대결 배경음을 틀고 체력을 채우고 두 성이 보이는 시점으로 바꾼 뒤 적 성을 솟게 하며 부대를 줄 세운다.</summary>
        public override void Enter()
        {
            Managers.Audio.PlayBgm(Defines.Resource.Audio.BGM_DUEL);
            flow = CancellationTokenSource.CreateLinkedTokenSource(context.CastleController.destroyCancellationToken);
            context.CastleController.Refill();
            context.Duel.OnDecided += HandleDecided;
            context.Camera.SetDuelView(context.Duel.Center, context.Duel.Width);
            ShowSpeed();
            context.ClockUI.Show(context.Duel);
            context.LogUI.Show(context.Duel);
            context.Duel.PlayEnemyRise();
            context.Duel.MusterAsync(flow.Token).Forget();
        }

        /// <summary>배경음을 멈추고 구독을 풀고 싸움을 끄고 대결 화면을 닫는다.</summary>
        public override void Exit()
        {
            Managers.Audio.StopBgm();
            flow.Cancel();
            flow.Dispose();
            context.Duel.OnDecided -= HandleDecided;
            context.Duel.StopFighting();
            context.SpeedUI.Hide();
            context.ClockUI.Hide();
            context.LogUI.Hide();
        }

        /// <summary>결과와 받을 골드를 적고 싸움을 끈 뒤, 이겼으면 적 성을 무너뜨리고 아니면 바로 결과로 넘긴다.</summary>
        /// <param name="outcome">대결 결과</param>
        private void HandleDecided(EDuelOutcome outcome)
        {
            context.Duel.OnDecided -= HandleDecided;
            Record(outcome);
            if (!context.Won)
            {
                Finish();
                return;
            }
            context.Duel.StopFighting();
            context.CastleController.Refill();
            CollapseAsync(flow.Token).Forget();
        }


        /// <summary>대결 배속 버튼을 보인다.</summary>
        protected virtual void ShowSpeed()
        {
            context.SpeedUI.Show();
        }

        /// <summary>결과와 다음 준비 때 받을 골드를 적는다.</summary>
        /// <param name="outcome">대결 결과</param>
        protected virtual void Record(EDuelOutcome outcome)
        {
            context.Outcome = outcome;
            context.PartGold = context.Layout.GetRoundGold(context.Won);
        }

        /// <summary>적 성이 다 가라앉으면 결과로 넘긴다.</summary>
        /// <param name="token">진행을 멈출 토큰</param>
        private async UniTaskVoid CollapseAsync(CancellationToken token)
        {
            await context.Duel.PlayCollapseAsync(token);
            Finish();
        }

        /// <summary>결과로 넘긴다.</summary>
        private void Finish()
        {
            context.Machine.ChangeState<ResultState>();
        }
    }
}
