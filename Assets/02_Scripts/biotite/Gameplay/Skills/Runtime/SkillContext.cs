using Combat;

namespace Skills
{
    // 스킬 한 번의 시전 정보, 투사체를 거쳐 효과까지 전달된다
    public readonly struct SkillContext
    {
        public readonly Player Self;
        public readonly ITargetable Target;
        public readonly ActiveSkillData Data;
        public readonly double SkillDamage;   // 마법서 배율

        /// <summary>시전 정보를 담아 만든다.</summary>
        /// <param name="self">시전자</param>
        /// <param name="target">대상</param>
        /// <param name="data">시전한 스킬 데이터</param>
        /// <param name="skillDamage">마법서 배율</param>
        public SkillContext(Player self, ITargetable target, ActiveSkillData data, double skillDamage)
        {
            Self = self;
            Target = target;
            Data = data;
            SkillDamage = skillDamage;
        }
    }
}
