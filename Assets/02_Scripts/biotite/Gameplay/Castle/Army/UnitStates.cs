using StateMachineSystem;
using UnityEngine;

namespace CastleSystem
{
    // 병사의 행동 하나, 언제 이 행동을 할지는 UnitBrain이 정한다
    public abstract class UnitState : State
    {
        protected readonly Unit self;
        protected readonly UnitMover mover;

        public virtual bool IsWalking => false;   // 걷는 동작을 보일지

        /// <summary>움직일 병사와 그 이동을 받는다.</summary>
        /// <param name="self">움직일 병사</param>
        /// <param name="mover">병사의 이동</param>
        protected UnitState(Unit self, UnitMover mover)
        {
            this.self = self;
            this.mover = mover;
        }

        /// <summary>이번 프레임만큼 행동한다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public abstract void Tick(float deltaTime);
    }

    // 싸우는 병사들이 겹치지 않게 떨어뜨린다
    public class UnitSpacing
    {
        private readonly Unit self;
        private readonly UnitMover mover;
        private readonly RivalField allies;
        private readonly RivalField rivals;

        /// <summary>떨어질 병사와 두 진영을 받는다.</summary>
        /// <param name="self">떨어질 병사</param>
        /// <param name="mover">병사의 이동</param>
        /// <param name="allies">우리 진영</param>
        /// <param name="rivals">상대 진영</param>
        public UnitSpacing(Unit self, UnitMover mover, RivalField allies, RivalField rivals)
        {
            this.self = self;
            this.mover = mover;
            this.allies = allies;
            this.rivals = rivals;
        }

        /// <summary>겹친 아군과 적에게서 떨어진다, 큰 병사는 밀리지 않는다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (self.IsGiant) return;
            mover.Separate(allies.GetSeparation(self) + rivals.GetSeparation(self), deltaTime);
        }
    }

    // 던져짐: 포물선으로 날고, 내려앉으면 할 일을 한다
    public class ThrownState : UnitState
    {
        /// <summary>움직일 병사와 그 이동을 받는다.</summary>
        /// <param name="self">움직일 병사</param>
        /// <param name="mover">병사의 이동</param>
        public ThrownState(Unit self, UnitMover mover) : base(self, mover)
        {
        }

        /// <summary>날아가는 만큼 옮기고, 다 날았으면 내려앉는다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Tick(float deltaTime)
        {
            mover.TickThrow(deltaTime);
            if (!mover.IsThrown) self.Land();
        }
    }

    // 마지막 공격을 마침: 공격이 다 닿으면 쓰러진다
    public class SpentState : UnitState
    {
        /// <summary>움직일 병사와 그 이동을 받는다.</summary>
        /// <param name="self">움직일 병사</param>
        /// <param name="mover">병사의 이동</param>
        public SpentState(Unit self, UnitMover mover) : base(self, mover)
        {
        }

        /// <summary>날아가는 공격이 없으면 쓰러진다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Tick(float deltaTime)
        {
            if (!self.Caster.HasPendingHit) self.Perish();
        }
    }

    // 멈춤: 기절하거나 밀리거나 떠오르는 중이라 아무것도 못 한다
    public class HeldState : UnitState
    {
        /// <summary>움직일 병사와 그 이동을 받는다.</summary>
        /// <param name="self">움직일 병사</param>
        /// <param name="mover">병사의 이동</param>
        public HeldState(Unit self, UnitMover mover) : base(self, mover)
        {
        }

        /// <summary>살아 있고 밀리는 중이면 이번 프레임만큼 밀린다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Tick(float deltaTime)
        {
            if (!self.IsDead) mover.TickKnockback(deltaTime);
        }
    }

    // 줄서기: 줄 자리로 뛰어가 돌격을 기다린다
    public class LineUpState : UnitState
    {
        public override bool IsWalking => !mover.IsInLine;

        /// <summary>움직일 병사와 그 이동을 받는다.</summary>
        /// <param name="self">움직일 병사</param>
        /// <param name="mover">병사의 이동</param>
        public LineUpState(Unit self, UnitMover mover) : base(self, mover)
        {
        }

        /// <summary>줄 자리로 뛴다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Tick(float deltaTime)
        {
            mover.March(deltaTime);
        }
    }

    // 도망·홀림: 대상 없이 한쪽으로 걷는다
    public class WanderState : UnitState
    {
        private readonly UnitSpacing spacing;

        public override bool IsWalking => true;

        /// <summary>움직일 병사와 그 이동, 간격 두기를 받는다.</summary>
        /// <param name="self">움직일 병사</param>
        /// <param name="mover">병사의 이동</param>
        /// <param name="spacing">간격 두기</param>
        public WanderState(Unit self, UnitMover mover, UnitSpacing spacing) : base(self, mover)
        {
            this.spacing = spacing;
        }

        /// <summary>공격 동작이 끝났으면 도망은 상대 성 반대로, 홀림은 상대 성 쪽으로 걷는다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Tick(float deltaTime)
        {
            float side = self.Status.HasFlag(EStatusFlag.RunsAway) ? 1f : -1f;
            if (!self.IsAttacking) mover.Wander(self.GetKnockbackDirection() * (side * self.Pace * deltaTime));
            spacing.Tick(deltaTime);
        }
    }

    // 대상 없음: 때릴 수 있는 적이 없어 제자리에 선다
    public class IdleState : UnitState
    {
        private readonly UnitSpacing spacing;

        /// <summary>움직일 병사와 그 이동, 간격 두기를 받는다.</summary>
        /// <param name="self">움직일 병사</param>
        /// <param name="mover">병사의 이동</param>
        /// <param name="spacing">간격 두기</param>
        public IdleState(Unit self, UnitMover mover, UnitSpacing spacing) : base(self, mover)
        {
            this.spacing = spacing;
        }

        /// <summary>제자리에 멈춘다.</summary>
        public override void Enter()
        {
            mover.Stop();
        }

        /// <summary>겹친 이웃에게서만 비킨다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Tick(float deltaTime)
        {
            spacing.Tick(deltaTime);
        }
    }

    // 다가가기: 대상이 사거리에 들 때까지 걷는다
    public class ChaseState : UnitState
    {
        private readonly UnitSpacing spacing;

        public override bool IsWalking => true;

        /// <summary>움직일 병사와 그 이동, 간격 두기를 받는다.</summary>
        /// <param name="self">움직일 병사</param>
        /// <param name="mover">병사의 이동</param>
        /// <param name="spacing">간격 두기</param>
        public ChaseState(Unit self, UnitMover mover, UnitSpacing spacing) : base(self, mover)
        {
            this.spacing = spacing;
        }

        /// <summary>공격 동작이 끝났고 발이 묶이지 않았으면 대상에게 다가간다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Tick(float deltaTime)
        {
            bool isRooted = self.IsAttacking || self.Status.HasFlag(EStatusFlag.StopsMove);
            mover.MoveTo(self.Target, self.Range, isRooted ? 0f : self.Pace * deltaTime);
            spacing.Tick(deltaTime);
        }
    }

    // 때리기: 사거리에 든 대상을 바라보며 때린다
    public class AttackState : UnitState
    {
        private readonly UnitSpacing spacing;
        private readonly UnitAttacker attacker;

        /// <summary>움직일 병사와 그 이동, 간격 두기와 공격을 받는다.</summary>
        /// <param name="self">움직일 병사</param>
        /// <param name="mover">병사의 이동</param>
        /// <param name="spacing">간격 두기</param>
        /// <param name="attacker">병사의 공격</param>
        public AttackState(Unit self, UnitMover mover, UnitSpacing spacing, UnitAttacker attacker) : base(self, mover)
        {
            this.spacing = spacing;
            this.attacker = attacker;
        }

        /// <summary>대상을 바라보고 옆으로만 비키며, 공격 간격이 지났으면 때린다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Tick(float deltaTime)
        {
            mover.MoveTo(self.Target, self.Range, 0f);
            spacing.Tick(deltaTime);
            if (self.Target is IStatusTarget rival) attacker.Clash(rival);
            if (attacker.TryAttack(self.Target, self.IsStandUsed)) self.NotifyAttacked();
        }
    }
}
