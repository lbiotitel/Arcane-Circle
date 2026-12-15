using System;
using System.Collections.Generic;
using Combat;
using Skills;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 마차 포탑·성, 카드 스탯으로 만든 자기 스탯으로 사거리 안 가장 가까운 상대 전투원을 쏜다 (마차면 상대 쪽 줄의 부품부터)
    public class RunnerTurret : Entity, IPartAttacker
    {
        private static readonly List<SkillData> NoSkills = new List<SkillData>();

        private Transform head;     // 적을 향해 도는 머리
        private Transform muzzle;   // 투사체가 나가는 곳

        private IReadOnlyList<Entity> hostiles;   // 상대 진영 전투원
        private readonly object statSource = new object();   // 부품 스탯·이웃 보너스·마차 성장분 수정자의 출처
        private bool firing;

        private const float EXTRA_INTERVAL = 0.1f;   // 능력으로 이어 쏘는 간격 (초)
        private readonly Queue<double> extraShots = new Queue<double>();   // 능력으로 더 쏠 공격의 피해 배율
        private float extraWait;

        public event Action<PlacedPart, Vector3> OnFired;   // 쏨 (부품, 노린 자리)

        public PlacedPart Part { get; private set; }

        public override Transform CastPoint => muzzle != null ? muzzle : transform;

        /// <summary>카드 스탯·평타로 포탑을 준비한다.</summary>
        /// <param name="part">포탑·성 부품</param>
        /// <param name="targets">노릴 상대 전투원 목록</param>
        /// <param name="headTransform">도는 머리</param>
        /// <param name="muzzleTransform">총구</param>
        public void Init(PlacedPart part, IReadOnlyList<Entity> targets, Transform headTransform, Transform muzzleTransform)
        {
            Part = part;
            TurretCardData card = (TurretCardData)part.Data;
            hostiles = targets;
            head = headTransform;
            muzzle = muzzleTransform;
            InitStats(card.TurretStats);
            Stats.Increase(EStatType.Hp, MaxHp);   // 죽은 개체로 보이지 않게
            Caster.SetSkills(NoSkills);
            Caster.SetBasicAttack(card.Attack);
            Caster.BuildIfDirty();
        }

        /// <summary>부품 스탯·보너스와 마차의 피해·치명타 성장분을 다시 건다.</summary>
        /// <param name="bonuses">카드·레벨·이웃 보너스 스탯</param>
        /// <param name="wagon">성장분을 줄 마차</param>
        public void Configure(IReadOnlyList<EquipmentStat> bonuses, Wagon wagon)
        {
            Stats.RemoveModifier(statSource);
            foreach (EquipmentStat stat in bonuses) Stats.AddModifier(stat.Type, new StatModifier(stat.Value, stat.ModType, statSource));
            foreach (EStatType type in Wagon.GrowthStats)
            {
                double growth = wagon.GetGrowth(type);
                if (growth != 0d) Stats.AddModifier(type, new StatModifier(growth, EStatModType.Flat, statSource));
            }
        }

        /// <summary>쏠지 정한다.</summary>
        /// <param name="on">쏠지</param>
        public void SetFiring(bool on)
        {
            firing = on;
            if (!on) extraShots.Clear();
        }

        /// <summary>노릴 적이 있으면 기다리지 않고 이어 쏜다.</summary>
        /// <param name="count">쏠 횟수</param>
        /// <param name="multiplier">피해 배율</param>
        public void FireNow(int count, double multiplier)
        {
            ITargetable target = firing ? FindTarget() : null;
            if (target == null) return;
            for (int i = 0; i < count; i++)
            {
                extraShots.Enqueue(multiplier);
                OnFired?.Invoke(Part, target.Position);
            }
        }

        /// <summary>쏘는 중이면 노린 적을 보고 평타와 능력으로 더 쏠 공격을 쏜다.</summary>
        private void Update()
        {
            Caster.Tick(Time.deltaTime, Part.Status.SpeedRate);
            extraWait -= Time.deltaTime;
            ITargetable target = firing && !Part.Status.Has(EStatus.Stun) ? FindTarget() : null;
            if (target == null) return;
            Face(target.Position);
            if (extraShots.Count > 0 && extraWait <= 0f)
            {
                extraWait = EXTRA_INTERVAL;
                Caster.FireExtra(target, extraShots.Dequeue());
            }
            if (Caster.TryBasicAttack(target.Position, target, null)) OnFired?.Invoke(Part, target.Position);
        }

        /// <summary>사거리 안 가장 가까운 상대 전투원을, 마차면 그 앞줄 부품을 고른다.</summary>
        /// <returns>쏠 대상, 없으면 null</returns>
        private ITargetable FindTarget()
        {
            if (hostiles == null) return null;
            Entity nearest = FindNearest(transform.position, (float)Stats.GetValue(EStatType.AttackRange));
            return nearest is Wagon wagon ? wagon.GetTarget(transform.position) : nearest;
        }

        /// <summary>머리를 그 점 쪽으로 돌린다.</summary>
        /// <param name="point">바라볼 곳</param>
        private void Face(Vector3 point)
        {
            Vector3 look = point - head.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f) head.rotation = Quaternion.LookRotation(look);
        }

        /// <summary>중심에서 반경 안의 가장 가까운 살아 있는 상대 전투원을 찾는다.</summary>
        /// <param name="center">중심</param>
        /// <param name="radius">반경 (m)</param>
        /// <returns>상대, 없으면 null</returns>
        private Entity FindNearest(Vector3 center, float radius)
        {
            float nearestSqr = radius * radius;
            Entity nearest = null;
            foreach (Entity enemy in hostiles)
            {
                if (enemy == null || !enemy.IsTargetable) continue;
                float gap = Mathf.Max(0f, (enemy.Position - center).magnitude - enemy.BodyRadius);
                float sqr = gap * gap;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = enemy;
            }
            return nearest;
        }
    }
}
