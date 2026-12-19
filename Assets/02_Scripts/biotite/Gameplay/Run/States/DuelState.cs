using Combat;
using RunSystem;
using StateMachineSystem;
using UnityEngine;

namespace RunStates
{
    // 마차 대결: 매칭된 적 요새와 나란해지면 둘 다 앉아 문을 열고 자동으로 싸우고, 먼저 부서진 쪽에 따라 이겼는지 적어 결과로 넘긴다
    public class DuelState : State
    {
        private const float BRAKE = 14f;   // 멈춰 설 때 속도가 줄어드는 빠르기 (m/초²)
        private readonly RunContext context;
        private bool fighting;
        private bool decided;   // 승패가 정해졌는지
        private bool leaving;   // 이기고 일어서 다시 걷는지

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
            leaving = false;
            context.Treadmill.Speed = context.WalkSpeed();
            context.WagonEntity.Refill();
            context.Duel.OnEnemyWrecked += HandleEnemyWrecked;
            context.WagonEntity.OnDied += HandleWagonDied;
            context.Camera.SetDuelView(context.Duel.Center, context.Duel.Width);
            context.SpeedUI.Show();
            context.EnemyHud.Show(context.Duel.EnemyEntity);
            context.ClockUI.Show(context.Duel);
            context.LogUI.Show(context.Duel);
        }

        /// <summary>적 요새가 나란해지면 멈춰 앉고 문이 열리면 싸움을 켜며, 이긴 뒤 다 일어서면 다시 걷는다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            if (decided)
            {
                if (!leaving && context.Won && context.Wagon.Animation.IsSettled) Leave();
                return;
            }
            if (fighting || !context.Duel.Approach(deltaTime)) return;
            context.Treadmill.Speed = Mathf.MoveTowards(context.Treadmill.Speed, 0f, BRAKE * deltaTime);
            if (!context.Duel.SitDown() || context.Treadmill.Speed > 0f) return;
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
            context.LogUI.Hide();
        }

        /// <summary>이기면 늦게 온 투사체에 지지 않게 체력을 채우고 적을 무너뜨린 뒤 일어선다.</summary>
        private void HandleEnemyWrecked()
        {
            if (decided) return;
            decided = true;
            context.PartGold = context.Layout.GetRoundGold();   // 기물을 고치기 전에 부서졌는지 본다
            context.Won = true;
            context.Duel.SetFighting(false);
            context.WagonEntity.Refill();
            context.Duel.Collapse();
            context.Wagon.Animation.SetSeated(false);
        }

        /// <summary>부서진 적을 두고 다시 걸으며, 적이 멀어지면 결과로 넘긴다.</summary>
        private void Leave()
        {
            leaving = true;
            context.Treadmill.Speed = context.WalkSpeed();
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
