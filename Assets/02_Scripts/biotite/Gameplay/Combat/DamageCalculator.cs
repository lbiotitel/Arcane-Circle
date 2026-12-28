using UnityEngine;

namespace Combat
{
    // 피해 공식: 공격력 × 마법서 배율 × 1.6^등급 × 데미지 배율 × 추가 배율, 크리티컬이면 × 크리티컬 데미지
    public static class DamageCalculator
    {
        private const double GRADE_STEP = 1.6;

        /// <summary>공격 정보로 크리티컬·넉백을 판정하고 최종 피해를 계산한다.</summary>
        /// <param name="context">공격 정보</param>
        /// <returns>최종 피해량과 크리티컬·넉백 여부</returns>
        public static DamageResult Calculate(DamageContext context)
        {
            double amount = context.Attack * context.SkillMultiplier
                * System.Math.Pow(GRADE_STEP, (int)context.Grade)
                * context.DamageRate * context.Multiplier;
            bool isCritical = Random.value < context.CritChance;
            if (isCritical)
            {
                amount *= context.CritDamage;
            }
            bool isKnockback = Random.value < context.KnockbackChance;
            return new DamageResult(amount, isCritical, isKnockback, context.Attacker, context.IsStatus, context.Kind, context.HitWeight);
        }
    }
}
