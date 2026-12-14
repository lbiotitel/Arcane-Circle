using System.Collections.Generic;
using Combat;
using Skills;
using Stats;
using UnityEngine;

namespace Prototype.Runner
{
    // 마차 포탑, 부품의 평타·스킬을 자기 시전기로 사거리 안 가장 가까운 적에게 쏘고 머리를 그쪽으로 돌린다 (공격력은 마차를 따른다)
    public class RunnerTurret : Entity
    {
        private Transform head;     // 적을 향해 도는 머리
        private Transform muzzle;   // 투사체가 나가는 곳

        private WagonPartData data;
        private IReadOnlyList<RunnerEnemy> enemies;
        private readonly List<SkillData> skillList = new List<SkillData>();
        private readonly object statSource = new object();   // 마차 공격력 맞춤·부품 스탯·이웃 보너스 수정자의 출처
        private bool firing;

        public override Transform CastPoint => muzzle != null ? muzzle : transform;

        /// <summary>부품과 노릴 적 목록, 머리·포구를 받아 스탯과 시전기를 만든다.</summary>
        /// <param name="part">포탑 부품</param>
        /// <param name="targets">노릴 적 목록</param>
        /// <param name="headTransform">돌릴 머리</param>
        /// <param name="muzzleTransform">포구</param>
        public void Init(WagonPartData part, IReadOnlyList<RunnerEnemy> targets, Transform headTransform, Transform muzzleTransform)
        {
            data = part;
            enemies = targets;
            head = headTransform;
            muzzle = muzzleTransform;
            InitStats(new StatBlock());
            Stats.Increase(EStatType.Hp, MaxHp);   // 죽은 개체로 보이지 않게
            skillList.Clear();
            if (part.TurretSkill != null) skillList.Add(part.TurretSkill);
            Caster.SetSkills(skillList);
            Caster.SetBasicAttack(part.TurretAttack);
            Caster.BuildIfDirty();
        }

        /// <summary>공격력을 마차와 같게 맞추고 자기 스탯(레벨 반영)·받은 이웃 보너스·강화를 다시 건다.</summary>
        /// <param name="wagonAttack">마차 공격력</param>
        /// <param name="bonuses">걸 스탯 전부 (자기 스탯·이웃 보너스·강화)</param>
        public void Configure(double wagonAttack, IReadOnlyList<EquipmentStat> bonuses)
        {
            Stats.RemoveModifier(statSource);
            double baseAttack = Stats.GetValue(EStatType.Attack);
            Stats.AddModifier(EStatType.Attack, new StatModifier(wagonAttack - baseAttack, EStatModType.Flat, statSource));
            foreach (EquipmentStat stat in bonuses) Stats.AddModifier(stat.Type, new StatModifier(stat.Value, stat.ModType, statSource));
        }

        /// <summary>쏠지 정한다.</summary>
        /// <param name="on">쏠지</param>
        public void SetFiring(bool on)
        {
            firing = on;
        }

        /// <summary>날아가는 투사체를 돌리고, 쏘는 중이면 사거리 안 가장 가까운 적에게 머리를 돌려 평타(와 충전된 스킬)를 친다.</summary>
        private void Update()
        {
            Caster.Tick(Time.deltaTime);
            if (!firing || enemies == null) return;
            RunnerEnemy target = FindTarget();
            if (target == null) return;
            Vector3 look = target.Position - head.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f) head.rotation = Quaternion.LookRotation(look);
            Caster.TryBasicAttack(target.Position, target, target);
        }

        /// <summary>사거리 안에서 가장 가까운 살아 있는 적을 찾는다.</summary>
        /// <returns>노릴 적, 없으면 null</returns>
        private RunnerEnemy FindTarget()
        {
            float nearestSqr = data.TurretRange * data.TurretRange;
            RunnerEnemy nearest = null;
            foreach (RunnerEnemy enemy in enemies)
            {
                if (enemy.IsDead) continue;
                float sqr = (enemy.Position - transform.position).sqrMagnitude;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = enemy;
            }
            return nearest;
        }
    }
}
