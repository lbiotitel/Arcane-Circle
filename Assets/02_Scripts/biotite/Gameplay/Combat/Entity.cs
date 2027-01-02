using System;
using Skills;
using Stats;
using UnityEngine;

namespace Combat
{
    // 스탯과 스킬 시전기를 가진 전투 개체, 피해 계산·체력 감소·죽음 알림은 여기서 하고 맞았을 때의 연출만 자식이 정한다
    public abstract class Entity : MonoBehaviour, IDamageable, ITargetable, ISkillUser
    {
        [SerializeField] private LayerMask targetMask;   // 스킬로 맞힐 상대 레이어

        public StatContainer Stats { get; private set; }
        public SkillCaster Caster { get; private set; }
        public LayerMask TargetMask { get => targetMask; protected set => targetMask = value; }
        public virtual double Hp => Stats != null ? Stats.GetValue(EStatType.Hp) : 0d;
        public virtual double MaxHp => Stats != null ? Stats.GetValue(EStatType.MaxHp) : 0d;
        public bool IsDead => Hp <= 0d;
        public virtual Transform TargetPoint => transform;   // 단일 투사체가 날아가 맞힐 지점
        public virtual Transform CastPoint => null;          // 스킬이 나가는 손, null이면 발밑 + 스킬 데이터의 시작 오프셋
        protected virtual double DamageTakenRate => 1d;      // 받는 피해 배율 (부식)
        public Vector3 Position => transform.position;
        public bool IsTargetable => !IsDead && gameObject.activeInHierarchy;
        public virtual bool IsAirborne => false;
        public virtual bool IsLow => true;
        protected virtual string DefaultStatsKey => Defines.Resource.Data.DEFAULT_STATS;   // 빠진 스탯을 채울 기본 스탯 에셋 주소

        public event Action<Entity, DamageResult> OnDamaged;   // 피해를 받음
        public event Action<Entity> OnDied;                    // 체력이 0이 됨

        /// <summary>받은 스탯 묶음과 자기 종류의 기본값으로 스탯을 새로 만들고, 시전기가 없으면 만든다.</summary>
        /// <param name="block">이 개체의 스탯 초기값</param>
        /// <param name="vfxPool">시전기가 쓸 VFX 보관함</param>
        protected void InitStats(StatBlock block, VfxPool vfxPool)
        {
            DisposeStats();
            DefaultStats defaults = Managers.Resource.Get<DefaultStats>(DefaultStatsKey);
            Stats = block.CreateStats(defaults != null ? defaults.Stats : null);
            Caster ??= new SkillCaster(this, vfxPool);
        }

        protected bool CanTakeDamage => !IsDead && gameObject.activeInHierarchy;   // 풀에 돌아간 개체는 늦게 온 투사체에 맞지 않는다

        /// <summary>공격에 맞는다.</summary>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public virtual void TakeDamage(DamageContext context)
        {
            Receive(context, ApplyDamage);
        }

        /// <summary>피해를 계산해 받은 방법대로 체력을 깎고, 실제로 깎인 양을 알린다.</summary>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        /// <param name="apply">계산한 피해만큼 체력을 깎는 방법</param>
        protected void Receive(DamageContext context, Action<double> apply)
        {
            if (!CanTakeDamage) return;
            DamageResult rolled = DamageCalculator.Calculate(context);
            double before = Hp;
            apply(rolled.Amount * DamageTakenRate);
            NotifyDamaged(rolled.WithAmount(before - Hp));
        }

        /// <summary>깎인 양으로 연출·알림을 내고, 체력이 0이 됐으면 죽음을 알린다.</summary>
        /// <param name="result">실제로 깎인 피해</param>
        protected void NotifyDamaged(DamageResult result)
        {
            PlayHitFeedback(result);
            OnDamaged?.Invoke(this, result);
            if (IsDead) OnDied?.Invoke(this);
        }

        /// <summary>막거나 피하는 것을 따진 뒤 체력을 깎는다, 방어가 있는 자식은 바꾼다.</summary>
        /// <param name="amount">받은 피해</param>
        protected virtual void ApplyDamage(double amount)
        {
            Stats.Decrease(EStatType.Hp, amount);
        }

        /// <summary>자기 공격이 그 적에게 피해를 주는지 확인한다, 노리는 상대가 정해진 자식은 바꾼다.</summary>
        /// <param name="hit">공격이 닿은 적</param>
        /// <returns>피해를 주는지</returns>
        public virtual bool CanHit(IDamageable hit)
        {
            return true;
        }

        /// <summary>위에서 볼 때 그 자리의 반경 안에 몸이 닿는지 확인한다.</summary>
        /// <param name="point">중심 자리</param>
        /// <param name="radius">반경 (m)</param>
        /// <returns>닿는지</returns>
        public abstract bool IsWithin(Vector3 point, float radius);

        /// <summary>높이를 빼고 두 자리의 거리를 잰다.</summary>
        /// <param name="from">한 자리</param>
        /// <param name="to">다른 자리</param>
        /// <returns>거리 (m)</returns>
        protected static float GetFlatDistance(Vector3 from, Vector3 to)
        {
            Vector3 offset = to - from;
            offset.y = 0f;
            return offset.magnitude;
        }

        /// <summary>맞았을 때의 연출, 자식이 필요하면 바꾼다.</summary>
        /// <param name="result">받은 피해</param>
        protected virtual void PlayHitFeedback(DamageResult result)
        {
        }

        /// <summary>시전기와 스탯을 정리한다.</summary>
        protected virtual void OnDestroy()
        {
            Caster?.Dispose();
            Caster = null;
            DisposeStats();
        }

        /// <summary>스탯을 정리하고 비운다.</summary>
        private void DisposeStats()
        {
            Stats?.Dispose();
            Stats = null;
        }
    }
}
