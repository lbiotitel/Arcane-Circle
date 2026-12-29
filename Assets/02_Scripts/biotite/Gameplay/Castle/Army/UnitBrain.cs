using Combat;
using StateMachineSystem;

namespace CastleSystem
{
    // 병사가 지금 할 행동을 고른다: 끼어드는 일의 우선순위는 여기 한곳에만 두고, 행동은 상태가 한다
    public class UnitBrain
    {
        private readonly Unit self;
        private readonly UnitMover mover;
        private readonly UnitTargeting targeting;
        private readonly UnitAttacker attacker;

        private readonly StateMachine machine;
        public UnitState Current => (UnitState)machine.Current;   // 지금 하는 행동

        /// <summary>병사와 이동·대상·공격, 겹치지 않게 떨어질 두 진영을 받아 상태를 만든다.</summary>
        /// <param name="self">움직일 병사</param>
        /// <param name="mover">병사의 이동</param>
        /// <param name="targeting">병사의 대상 고르기</param>
        /// <param name="attacker">병사의 공격</param>
        /// <param name="allies">우리 진영</param>
        /// <param name="rivals">상대 진영</param>
        public UnitBrain(Unit self, UnitMover mover, UnitTargeting targeting, UnitAttacker attacker, RivalField allies, RivalField rivals)
        {
            this.self = self;
            this.mover = mover;
            this.targeting = targeting;
            this.attacker = attacker;
            UnitSpacing spacing = new UnitSpacing(self, mover, allies, rivals);
            machine = new StateMachine(new HeldState(self, mover));
            machine.AddState(new ThrownState(self, mover));
            machine.AddState(new SpentState(self, mover));
            machine.AddState(new LineUpState(self, mover));
            machine.AddState(new WanderState(self, mover, spacing));
            machine.AddState(new IdleState(self, mover, spacing));
            machine.AddState(new ChaseState(self, mover, spacing));
            machine.AddState(new AttackState(self, mover, spacing, attacker));
        }

        /// <summary>높이를 맞추고, 할 행동을 골라 이번 프레임만큼 한다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (!mover.IsThrown) mover.TickHeight(deltaTime);
            PickState();
            Current.Tick(deltaTime);
        }

        /// <summary>먼저 해야 하는 일부터 보고 행동을 고른다.</summary>
        private void PickState()
        {
            if (mover.IsThrown) machine.ChangeState<ThrownState>();
            else if (attacker.IsSpent) machine.ChangeState<SpentState>();
            else if (self.IsDead || mover.IsPushed || self.Status.HasFlag(EStatusFlag.StopsAction)) machine.ChangeState<HeldState>();
            else if (mover.IsHolding) machine.ChangeState<LineUpState>();
            else if (!mover.Emerge()) machine.ChangeState<HeldState>();
            else if (self.Status.HasFlag(EStatusFlag.RunsAway | EStatusFlag.Lured)) machine.ChangeState<WanderState>();
            else PickFight();
        }

        /// <summary>대상을 골라 없으면 쉬고, 사거리 밖이면 다가가고, 안이면 때린다.</summary>
        private void PickFight()
        {
            ITargetable target = self.Target = targeting.Choose();
            if (target == null) machine.ChangeState<IdleState>();
            else if (mover.IsInReach(target, self.Range)) machine.ChangeState<AttackState>();
            else machine.ChangeState<ChaseState>();
        }
    }
}
