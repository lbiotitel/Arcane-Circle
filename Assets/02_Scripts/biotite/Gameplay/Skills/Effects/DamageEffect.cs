using Combat;
using Stats;
using UnityEngine;

namespace Skills
{
    // 시전자 스탯과 스킬 배율로 피해 정보를 만들어 대상에게 피해를 준다
    [CreateAssetMenu(fileName = "DamageEffect", menuName = "Skills/Effects/Damage Effect")]
    public class DamageEffect : SkillEffect
    {
        /// <summary>대상이 피해를 받을 수 있으면 피해 정보를 넘긴다.</summary>
        /// <param name="context">시전자·대상·스킬 정보</param>
        public override void Apply(SkillContext context)
        {
            if (!(context.Target is IDamageable damageable) || (context.Target as Object) == null)
            {
                return;
            }
            StatContainer stats = context.Self.Stats;
            damageable.TakeDamage(new DamageContext(
                stats.GetValue(EStatType.SpellPower),
                context.SkillDamage,
                context.Data.Grade,
                stats.GetValue(EStatType.Damage),
                1f,
                stats.GetValue(EStatType.CritChance),
                stats.GetValue(EStatType.CritDamage)));
        }
    }
}
