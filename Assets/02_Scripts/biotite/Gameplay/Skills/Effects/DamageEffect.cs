using System;
using Combat;
using Stats;
using UnityEngine;

namespace Skills
{
    // 시전자 스탯과 스킬 배율로 피해 정보를 만들어 대상에게 피해를 준다
    [Serializable]
    public class DamageEffect : SkillEffect
    {
        /// <summary>맞은 적이 살아 있으면 피해 정보를 넘긴다.</summary>
        /// <param name="context">시전자·맞은 적·스킬 정보</param>
        public override void Apply(SkillContext context)
        {
            IDamageable damageable = context.Target;
            if (damageable == null || (damageable as UnityEngine.Object) == null) return;
            StatContainer stats = context.Self.Stats;
            damageable.TakeDamage(new DamageContext(
                stats.GetValue(EStatType.Attack),
                context.SkillDamage,
                context.Data.Grade,
                stats.GetValue(EStatType.Damage),
                1d,
                context.CritChance >= 0d ? context.CritChance : stats.GetValue(EStatType.CritChance),
                stats.GetValue(EStatType.CritDamage),
                stats.GetValue(EStatType.KnockbackChance),
                context.Self,
                hitWeight: context.HitWeight));
        }
    }
}
