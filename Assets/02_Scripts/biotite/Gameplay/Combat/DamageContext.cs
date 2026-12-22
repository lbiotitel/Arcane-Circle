using Items;

namespace Combat
{
    // 피해 계산에 필요한 공격 정보
    public readonly struct DamageContext
    {
        public readonly double Attack;            // 공격력
        public readonly double SkillMultiplier;   // 마법서 배율
        public readonly EItemGrade Grade;        // 마법서 등급, 한 단계마다 ×1.6
        public readonly double DamageRate;        // 데미지 배율, 기본 1에 데미지·속성·전 속성 증가를 더한 값 (예: 1.1)
        public readonly double Multiplier;        // 키스톤 등 따로 곱하는 배율
        public readonly double CritChance;        // 크리티컬 확률 (0~1)
        public readonly double CritDamage;        // 크리티컬 데미지 배율
        public readonly double KnockbackChance;   // 넉백 확률 (0~1)
        public readonly object Attacker;          // 때린 개체나 기물, 모르면 null
        public readonly bool IsStatus;            // 화상처럼 상태이상이 준 피해인지 (명중으로 세지 않음)
        public readonly EDamageKind Kind;         // 화상·독인지
        public readonly int HitWeight;            // 명중으로 세는 무게, 보통 1이고 빔은 적마다 첫 타격이 타격 횟수, 나머지는 0

        /// <summary>공격 정보를 담아 만든다.</summary>
        /// <param name="attack">공격력</param>
        /// <param name="skillMultiplier">마법서 배율</param>
        /// <param name="grade">마법서 등급</param>
        /// <param name="damageRate">데미지 배율 (기본 1)</param>
        /// <param name="multiplier">추가 곱 배율</param>
        /// <param name="critChance">크리티컬 확률 (0~1)</param>
        /// <param name="critDamage">크리티컬 데미지 배율</param>
        /// <param name="knockbackChance">넉백 확률 (0~1)</param>
        /// <param name="attacker">때린 개체나 기물, 모르면 null</param>
        /// <param name="isStatus">상태이상이 준 피해인지</param>
        /// <param name="kind">화상·독인지</param>
        /// <param name="hitWeight">명중으로 세는 무게</param>
        public DamageContext(double attack, double skillMultiplier, EItemGrade grade, double damageRate, double multiplier, double critChance, double critDamage, double knockbackChance = 0d, object attacker = null, bool isStatus = false, EDamageKind kind = EDamageKind.Normal, int hitWeight = 1)
        {
            Attack = attack;
            SkillMultiplier = skillMultiplier;
            Grade = grade;
            DamageRate = damageRate;
            Multiplier = multiplier;
            CritChance = critChance;
            CritDamage = critDamage;
            KnockbackChance = knockbackChance;
            Attacker = attacker;
            IsStatus = isStatus;
            Kind = kind;
            HitWeight = hitWeight;
        }

        /// <summary>배율·치명타 없이 그대로 들어가고 명중으로 세지 않는 피해를 만든다 (가시·도트·폭주 등).</summary>
        /// <param name="amount">피해량</param>
        /// <param name="attacker">준 개체나 기물, 모르면 null</param>
        /// <param name="kind">화상·독인지</param>
        /// <returns>피해 정보</returns>
        public static DamageContext Fixed(double amount, object attacker, EDamageKind kind = EDamageKind.Normal)
        {
            return new DamageContext(amount, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, attacker, true, kind);
        }
    }
}
