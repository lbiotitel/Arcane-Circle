using Combat;
using Stats;
using UnityEngine;

namespace Skills
{
    // 시전자 스탯과 스킬 배율로 피해 정보를 만들어 대상에게 피해를 준다
    [CreateAssetMenu(fileName = "DamageEffect", menuName = "Skills/Effects/Damage Effect")]
    public class DamageEffect : SkillEffect
    {
        /// <summary>맞은 적이 살아 있으면 피해 정보를 넘긴다.</summary>
        /// <param name="context">시전자·맞은 적·스킬 정보</param>
        public override void Apply(SkillContext context)
        {
            IDamageable damageable = context.Target;
            if (damageable == null || (damageable as Object) == null) return;
            StatContainer stats = context.Self.Stats;
            double elementRate = stats.GetValue(EStatType.AllElementDamage) + stats.GetValue(ToElementStat(context.Data.Element)) - 1d;   // 1 + 전 속성% + 자기 속성%
            double damageRate = stats.GetValue(EStatType.Damage) * elementRate;
            damageable.TakeDamage(new DamageContext(
                stats.GetValue(EStatType.Attack),
                context.SkillDamage,
                context.Data.Grade,
                damageRate,
                1d,
                context.CritChance >= 0d ? context.CritChance : stats.GetValue(EStatType.CritChance),
                stats.GetValue(EStatType.CritDamage),
                stats.GetValue(EStatType.KnockbackChance),
                context.Self));
        }

        /// <summary>스킬 원소에 맞는 속성 데미지 스탯을 고른다.</summary>
        /// <param name="element">스킬 원소</param>
        /// <returns>속성 데미지 스탯 종류</returns>
        private static EStatType ToElementStat(EElementType element)
        {
            switch (element)
            {
                case EElementType.Water:
                    return EStatType.WaterDamage;
                case EElementType.Fire:
                    return EStatType.FireDamage;
                case EElementType.Earth:
                    return EStatType.EarthDamage;
                case EElementType.Light:
                    return EStatType.LightDamage;
                default:
                    return EStatType.DarkDamage;
            }
        }
    }
}
