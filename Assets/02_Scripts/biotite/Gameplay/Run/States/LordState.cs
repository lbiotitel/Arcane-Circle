using RunSystem;
using StateMachineSystem;

namespace RunStates
{
    // 보스: 마차를 세우고 다른 적을 치운 뒤 지역 영주를 세우고, 쓰러뜨리면 보상으로 넘긴다 (포탑·호위병은 계속 싸운다)
    public class LordState : State
    {
        private const float LORD_HP = 25f;   // 영주 체력 배율 (보통 적 대비)

        private readonly RunContext context;
        private RunnerEnemy lord;   // 지금 싸우는 영주

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public LordState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>마차를 세우고 체력 재생을 켠 뒤 영주를 세운다 (영주가 없는 지역이면 바로 보상).</summary>
        public override void Enter()
        {
            context.Treadmill.Speed = 0f;
            context.Spawner.ClearAlive();
            context.Spawner.enabled = false;
            context.WagonEntity.SetRegenerating(true);
            RunnerRegion region = context.Route.Current;
            if (region == null || region.Lord == null)
            {
                context.Machine.ChangeState<RewardState>();
                return;
            }
            lord = context.Spawner.SpawnLord(region.Lord, LORD_HP);
            context.Spawner.OnEnemyKilled += HandleEnemyKilled;
        }

        /// <summary>처치 구독과 체력 재생을 끄고 영주를 잊는다.</summary>
        public override void Exit()
        {
            context.WagonEntity.SetRegenerating(false);
            context.Spawner.OnEnemyKilled -= HandleEnemyKilled;
            lord = null;
        }

        /// <summary>죽은 적이 영주면 보상으로 넘긴다.</summary>
        /// <param name="enemy">죽은 적</param>
        private void HandleEnemyKilled(RunnerEnemy enemy)
        {
            if (enemy == lord) context.Machine.ChangeState<RewardState>();
        }
    }
}
