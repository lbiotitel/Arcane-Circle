using System.Collections.Generic;
using Combat;
using RunSystem;
using Skills;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 마차 포탑·성, 카드 스탯으로 만든 자기 스탯으로 사거리 안 가장 가까운 적을 쏜다 (성은 조준점이 있으면 그쪽을 쏜다)
    public class RunnerTurret : Entity
    {
        private const float AIM_PICK_RADIUS = 1.5f;   // 조준점에서 이 거리 안의 적을 노린다 (m)
        private static readonly List<SkillData> NoSkills = new List<SkillData>();

        private Transform head;     // 적을 향해 도는 머리
        private Transform muzzle;   // 투사체가 나가는 곳

        private IReadOnlyList<RunnerEnemy> enemies;
        private readonly object statSource = new object();   // 부품 스탯·이웃 보너스·마차 성장분 수정자의 출처
        private bool firing;
        private Vector3? aimPoint;   // 성 조준점, 없으면 자동

        public override Transform CastPoint => muzzle != null ? muzzle : transform;

        /// <summary>카드 스탯·평타로 포탑을 준비한다.</summary>
        /// <param name="card">포탑·성 카드</param>
        /// <param name="targets">노릴 적 목록</param>
        /// <param name="headTransform">도는 머리</param>
        /// <param name="muzzleTransform">총구</param>
        public void Init(TurretCardData card, IReadOnlyList<RunnerEnemy> targets, Transform headTransform, Transform muzzleTransform)
        {
            enemies = targets;
            head = headTransform;
            muzzle = muzzleTransform;
            InitStats(card.TurretStats);
            Stats.Increase(EStatType.Hp, MaxHp);   // 죽은 개체로 보이지 않게
            Caster.SetSkills(NoSkills);
            Caster.SetBasicAttack(card.Attack);
            Caster.BuildIfDirty();
        }

        /// <summary>부품 스탯·보너스와 마차의 피해·치명타 성장분을 다시 건다.</summary>
        /// <param name="bonuses">카드·레벨·마법·이웃 보너스·강화 스탯</param>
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
        }

        /// <summary>조준점을 정한다.</summary>
        /// <param name="point">노릴 곳, null이면 자동으로 가까운 적</param>
        public void SetAim(Vector3? point)
        {
            aimPoint = point;
        }

        /// <summary>조준점이 있으면 그쪽을, 없으면 사거리 안 가장 가까운 적을 쏜다.</summary>
        private void Update()
        {
            Caster.Tick(Time.deltaTime);
            if (!firing || enemies == null) return;
            if (aimPoint.HasValue)
            {
                Vector3 point = aimPoint.Value;
                RunnerEnemy picked = FindNearest(point, AIM_PICK_RADIUS);
                Face(picked != null ? picked.Position : point);
                Caster.TryBasicAttack(point, picked, null);
                return;
            }
            RunnerEnemy target = FindNearest(transform.position, (float)Stats.GetValue(EStatType.AttackRange));
            if (target == null) return;
            Face(target.Position);
            Caster.TryBasicAttack(target.Position, target, null);
        }

        /// <summary>머리를 그 점 쪽으로 돌린다.</summary>
        /// <param name="point">바라볼 곳</param>
        private void Face(Vector3 point)
        {
            Vector3 look = point - head.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f) head.rotation = Quaternion.LookRotation(look);
        }

        /// <summary>중심에서 반경 안의 가장 가까운 살아 있는 적을 찾는다.</summary>
        /// <param name="center">중심</param>
        /// <param name="radius">반경 (m)</param>
        /// <returns>적, 없으면 null</returns>
        private RunnerEnemy FindNearest(Vector3 center, float radius)
        {
            float nearestSqr = radius * radius;
            RunnerEnemy nearest = null;
            foreach (RunnerEnemy enemy in enemies)
            {
                if (enemy.IsDead) continue;
                float sqr = (enemy.Position - center).sqrMagnitude;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = enemy;
            }
            return nearest;
        }
    }
}
