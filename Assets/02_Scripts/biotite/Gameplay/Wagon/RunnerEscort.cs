using System.Collections.Generic;
using Combat;
using RunSystem;
using Skills;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 막사가 부른 호위병, 정해진 시간 동안 자리 근처에서 가장 가까운 적에게 다가가 평타를 치고 사라진다 (공격력은 마차를 따른다)
    public class RunnerEscort : Entity
    {
        private const float MOVE_SPEED = 4f;   // 움직이는 속도 (m/초)
        private const float LEASH = 9f;        // 자리에서 이만큼까지만 쫓아간다 (m)

        private IReadOnlyList<RunnerEnemy> enemies;
        private Transform anchor;   // 지키는 자리 (마차 옆)
        private float range;
        private float lifeLeft;
        private readonly object statSource = new object();

        public bool Expired => lifeLeft <= 0f;

        /// <summary>평타·노릴 적·지킬 자리·공격 거리·싸우는 시간을 받아 스탯과 시전기를 만든다.</summary>
        /// <param name="attack">호위병 평타</param>
        /// <param name="targets">노릴 적 목록</param>
        /// <param name="guardPoint">지킬 자리</param>
        /// <param name="attackRange">공격 거리 (m)</param>
        /// <param name="lifetime">싸우는 시간 (초)</param>
        public void Init(BasicAttackSkillData attack, IReadOnlyList<RunnerEnemy> targets, Transform guardPoint, float attackRange, float lifetime)
        {
            enemies = targets;
            anchor = guardPoint;
            range = attackRange;
            lifeLeft = lifetime;
            InitStats(new StatBlock());
            Stats.Increase(EStatType.Hp, MaxHp);
            Caster.SetSkills(new List<SkillData>());
            Caster.SetBasicAttack(attack);
            Caster.BuildIfDirty();
        }

        /// <summary>공격력을 마차와 같게 맞추고 막사가 주는 스탯을 다시 건다.</summary>
        /// <param name="wagonAttack">마차 공격력</param>
        /// <param name="bonuses">걸 스탯 (막사 자기 스탯·이웃 보너스·강화)</param>
        public void Configure(double wagonAttack, IReadOnlyList<EquipmentStat> bonuses)
        {
            Stats.RemoveModifier(statSource);
            double baseAttack = Stats.GetValue(EStatType.Attack);
            Stats.AddModifier(EStatType.Attack, new StatModifier(wagonAttack - baseAttack, EStatModType.Flat, statSource));
            foreach (EquipmentStat stat in bonuses) Stats.AddModifier(stat.Type, new StatModifier(stat.Value, stat.ModType, statSource));
        }

        /// <summary>시간을 줄이고, 자리 근처 가장 가까운 적에게 다가가 거리 안이면 평타를 치며, 적이 없으면 자리로 돌아간다.</summary>
        private void Update()
        {
            Caster.Tick(Time.deltaTime);
            lifeLeft -= Time.deltaTime;
            if (Expired || anchor == null) return;
            RunnerEnemy target = FindTarget();
            Vector3 goal = target != null ? target.Position : anchor.position;
            Vector3 offset = goal - transform.position;
            offset.y = 0f;
            float stop = target != null ? range * 0.8f : 0.1f;
            if (offset.magnitude > stop) transform.position += offset.normalized * Mathf.Min(MOVE_SPEED * Time.deltaTime, offset.magnitude - stop);
            if (offset.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(offset);
            if (target != null && offset.magnitude <= range) Caster.TryBasicAttack(target.Position, target, null);
        }

        /// <summary>자리에서 줄 끝(LEASH) 안의 가장 가까운 살아 있는 적을 찾는다.</summary>
        /// <returns>노릴 적, 없으면 null</returns>
        private RunnerEnemy FindTarget()
        {
            float nearestSqr = float.MaxValue;
            RunnerEnemy nearest = null;
            foreach (RunnerEnemy enemy in enemies)
            {
                if (enemy.IsDead || (enemy.Position - anchor.position).sqrMagnitude > LEASH * LEASH) continue;
                float sqr = (enemy.Position - transform.position).sqrMagnitude;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = enemy;
            }
            return nearest;
        }
    }
}
