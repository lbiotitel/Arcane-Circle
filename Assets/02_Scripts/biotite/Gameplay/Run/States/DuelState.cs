using Combat;
using RunSystem;
using StateMachineSystem;

namespace RunStates
{
    // 마차 대결: 매칭된 적 마차와 나란히 달리며 자동으로 싸우고, 먼저 부서진 쪽에 따라 이겼는지 적어 결과로 넘긴다
    public class DuelState : State
    {
        private readonly RunContext context;
        private bool fighting;
        private bool decided;   // 승패가 정해져 부서지는 연출 중인지

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public DuelState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>달리기 시작하며 체력을 채우고 두 마차가 보이는 시점으로 바꾸고 적 체력·행동력을 띄운다.</summary>
        public override void Enter()
        {
            fighting = false;
            decided = false;
            context.Treadmill.Speed = context.WalkSpeed();
            context.WagonEntity.Refill();
            context.Duel.OnEnemyWrecked += HandleEnemyWrecked;
            context.WagonEntity.OnDied += HandleWagonDied;
            context.Camera.SetDuelView(context.Duel.Center, context.Duel.Width);
            context.SpeedUI.Show();
            context.EnemyHud.Show(context.Duel.EnemyEntity);
            context.ClockUI.Show(context.Duel);
        }

        /// <summary>적 마차가 나란해지면 싸움을 켠다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            if (fighting || !context.Duel.Approach(deltaTime)) return;
            fighting = true;
            context.Duel.SetFighting(true);
        }

        /// <summary>구독을 풀고 싸움을 끄고 달리기 시점으로 돌린다.</summary>
        public override void Exit()
        {
            context.Duel.OnEnemyWrecked -= HandleEnemyWrecked;
            context.WagonEntity.OnDied -= HandleWagonDied;
            context.Duel.SetFighting(false);
            context.Camera.SetRunView();
            context.SpeedUI.Hide();
            context.EnemyHud.Hide();
            context.ClockUI.Hide();
        }

        /// <summary>이기면 늦게 온 투사체에 지지 않게 체력을 채우고 적이 부서지는 연출 뒤 결과로 넘긴다.</summary>
        private void HandleEnemyWrecked()
        {
            if (decided) return;
            decided = true;
            context.PartGold = context.Layout.GetRoundGold();   // 기물을 고치기 전에 부서졌는지 본다
            context.Won = true;
            context.Duel.SetFighting(false);
            context.WagonEntity.Refill();
            context.Duel.PlayWreck(Finish);
        }

        /// <summary>마차가 부서지면 진 것으로 적고 결과로 넘긴다.</summary>
        /// <param name="entity">부서진 마차</param>
        private void HandleWagonDied(Entity entity)
        {
            if (decided) return;
            decided = true;
            context.PartGold = context.Layout.GetRoundGold();   // 기물을 고치기 전에 부서졌는지 본다
            context.Won = false;
            Finish();
        }

        /// <summary>결과로 넘긴다.</summary>
        private void Finish()
        {
            context.Machine.ChangeState<ResultState>();
        }
    }
}
