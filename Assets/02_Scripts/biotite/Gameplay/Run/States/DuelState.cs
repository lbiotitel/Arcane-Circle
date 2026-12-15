using Currencies;
using RunSystem;
using StateMachineSystem;

namespace RunStates
{
    // 마차 대결: 체력을 가득 채우고 준비할 때 옆에 서 있던 적 마차(상단 4번 뒤에는 영주)와 나란히 달리며 자동으로 싸우고, 이기면 정수와 화물을 얻는다 (지면 DeadState)
    public class DuelState : State
    {
        private readonly RunContext context;
        private bool lord;       // 영주 마차와 싸우는지
        private bool fighting;

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public DuelState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>달리기 시작하며 체력을 채우고 두 마차가 보이는 시점으로 바꾼다.</summary>
        public override void Enter()
        {
            lord = context.Route.AtCity;
            fighting = false;
            context.Treadmill.Speed = context.WalkSpeed();
            context.WagonEntity.Refill();
            context.Duel.OnEnemyWrecked += HandleEnemyWrecked;
            context.Camera.SetDuelView(context.Duel.Center, context.Duel.Width);
        }

        /// <summary>적 마차가 나란해지면 싸움을 켜고, 상단이면 적 체력이 깎인 만큼 길을 나아간다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            if (fighting)
            {
                if (!lord) context.Route.Progress(1f - context.Duel.EnemyHpRatio);
                return;
            }
            if (!context.Duel.Approach(deltaTime)) return;
            fighting = true;
            context.Duel.SetFighting(true);
        }

        /// <summary>싸움을 끄고 옆 패널을 다시 넣고 달리기 시점으로 돌린다.</summary>
        public override void Exit()
        {
            context.Duel.OnEnemyWrecked -= HandleEnemyWrecked;
            context.Duel.SetFighting(false);
            context.ScreenLayout.SetSidePanelShown(true);
            context.Camera.SetRunView();
        }

        /// <summary>이기면 늦게 온 투사체에 지지 않게 체력을 채우고, 정수·화물을 준 뒤 부서지는 연출을 튼다.</summary>
        private void HandleEnemyWrecked()
        {
            context.Duel.SetFighting(false);
            context.WagonEntity.Refill();
            context.Wins++;
            context.Wallet.Add(ECurrencyType.Essence, context.Map.Essence(context.Day, lord));
            context.RollCargo();
            context.Duel.PlayWreck(Finish);
        }

        /// <summary>적 종족 카드 보상으로 넘긴다.</summary>
        private void Finish()
        {
            context.Machine.ChangeState<RewardState>();
        }
    }
}
