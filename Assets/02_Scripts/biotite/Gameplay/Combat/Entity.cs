using System;
using Skills;
using Stats;
using UnityEngine;
using UnityEngine.Serialization;

namespace Combat
{
    // 스탯과 스킬 시전기를 가진 전투 개체, 피해 계산·체력 감소·죽음 알림은 여기서 하고 맞았을 때의 연출만 자식이 정한다
    public abstract class Entity : MonoBehaviour, IDamageable, ITargetable, ISkillUser
    {
        [SerializeField, FormerlySerializedAs("enemyMask"), FormerlySerializedAs("radarMask")] private LayerMask targetMask;   // 스킬로 맞힐 상대 레이어

        public StatContainer Stats { get; private set; }
        private bool ownsStats;   // 스스로 만든 스탯인지, 빌린 스탯은 정리하지 않는다
        public SkillCaster Caster { get; private set; }
        public LayerMask TargetMask { get => targetMask; protected set => targetMask = value; }
        public double Hp => Stats != null ? Stats.GetValue(EStatType.Hp) : 0d;
        public double MaxHp => Stats != null ? Stats.GetValue(EStatType.MaxHp) : 0d;
        public bool IsDead => Hp <= 0d;
        public virtual Transform TargetPoint => transform;   // 단일 투사체가 날아가 맞힐 지점
        public virtual Transform CastPoint => null;          // 스킬이 나가는 손, null이면 발밑 + 스킬 데이터의 시작 오프셋
        public virtual float BodyRadius => 0f;               // 몸 둘레 반지름 (m), 노리는 쪽이 거리에서 뺀다
        protected virtual double DamageTakenRate => 1d;      // 받는 피해 배율 (부식)
        public Vector3 Position => transform.position;
        public bool IsTargetable => !IsDead && gameObject.activeInHierarchy;
        protected virtual string DefaultStatsKey => Defines.Resource.Data.DEFAULT_STATS;   // 빠진 스탯을 채울 기본 스탯 에셋 주소

        public event Action<Entity, DamageResult> OnDamaged;   // 피해를 받음
        public event Action<Entity> OnDied;                    // 체력이 0이 됨

        /// <summary>받은 스탯 묶음과 자기 종류의 기본값으로 스탯을 새로 만들고, 시전기가 없으면 만든다.</summary>
        /// <param name="block">이 개체의 스탯 초기값</param>
        protected void InitStats(StatBlock block)
        {
            DisposeStats();
            DefaultStats defaults = Managers.Resource.Get<DefaultStats>(DefaultStatsKey);
            Stats = block.CreateStats(defaults != null ? defaults.Stats : null);
            ownsStats = true;
            Caster ??= new SkillCaster(this);
        }

        /// <summary>남이 만든 스탯을 함께 쓰고, 시전기가 없으면 만든다 (정리는 만든 쪽이 한다).</summary>
        /// <param name="shared">함께 쓸 스탯</param>
        protected void ShareStats(StatContainer shared)
        {
            DisposeStats();
            Stats = shared;
            Caster ??= new SkillCaster(this);
        }

        /// <summary>계산한 피해만큼 체력을 줄이고 실제로 깎인 양으로 연출·알림을 낸다. 체력이 0이 되면 죽음을 알린다.</summary>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public void TakeDamage(DamageContext context)
        {
            if (IsDead || !gameObject.activeInHierarchy) return;   // 풀에 돌아간 개체는 늦게 온 투사체에 맞지 않는다
            DamageResult result = DamageCalculator.Calculate(context);
            double before = Hp;
            ApplyDamage(result.Amount * DamageTakenRate);
            result = new DamageResult(before - Hp, result.IsCritical, result.IsKnockback, context.Attacker, context.IsStatus, context.Kind, context.HitWeight);
            PlayHitFeedback(result);
            OnDamaged?.Invoke(this, result);
            if (IsDead) OnDied?.Invoke(this);
        }

        /// <summary>체력을 깎는다, 체력을 나눠 가진 자식은 바꾼다.</summary>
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

        /// <summary>맞았을 때의 연출, 자식이 필요하면 바꾼다.</summary>
        /// <param name="result">받은 피해</param>
        protected virtual void PlayHitFeedback(DamageResult result)
        {
        }

        /// <summary>플레이어가 조준하고 있는지 표시를 켜거나 끈다. 표시할 게 없는 개체는 아무것도 하지 않는다.</summary>
        /// <param name="highlighted">조준 중인지</param>
        public virtual void SetHighlighted(bool highlighted)
        {
        }

        /// <summary>시전기와 스탯을 정리한다.</summary>
        protected virtual void OnDestroy()
        {
            Caster?.Dispose();
            Caster = null;
            DisposeStats();
        }

        /// <summary>스스로 만든 스탯이면 정리하고 비운다.</summary>
        private void DisposeStats()
        {
            if (ownsStats) Stats?.Dispose();
            ownsStats = false;
            Stats = null;
        }
    }
}
