using RunSystem;
using StateMachineSystem;

namespace RunStates
{
    // 낮: 마차가 달리며 싸우고, 지역 보스 거리에 닿으면 보스, 하루 거리를 채우면 밤이 된다
    public class DayState : State
    {
        private readonly RunContext context;
        private float nightDistance;   // 밤이 되는 거리 (m)

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public DayState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>날을 넘기고 밤 거리를 정한 뒤 포탑·적 생성·체력 재생을 켠다.</summary>
        public override void Enter()
        {
            context.Day++;
            nightDistance = context.Spawner.Distance + context.DayLength;
            context.Wagon.SetFiring(true);
            context.Spawner.enabled = true;
            context.WagonEntity.SetRegenerating(true);
        }

        /// <summary>체력 재생을 끈다.</summary>
        public override void Exit()
        {
            context.WagonEntity.SetRegenerating(false);
        }

        /// <summary>배경을 흘리고 보스 거리면 보스로, 하루 거리를 채우면 밤으로 넘긴다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            context.Treadmill.Speed = context.WalkSpeed();
            float distance = context.Spawner.Distance;
            if (distance >= context.Route.BossDistance)
            {
                context.Machine.ChangeState<LordState>();
                return;
            }
            if (distance >= nightDistance) context.Machine.ChangeState<NightState>();
        }
    }
}
