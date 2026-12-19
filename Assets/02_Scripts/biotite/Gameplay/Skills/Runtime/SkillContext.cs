using Combat;
using UnityEngine;

namespace Skills
{
    // 스킬 한 번의 시전 정보, 투사체를 거쳐 효과까지 전달된다
    public readonly struct SkillContext
    {
        public readonly ISkillUser Self;
        public readonly ActiveSkillData Data;
        public readonly double SkillDamage;   // 마법서 배율
        public readonly Vector3 AimPoint;     // 조준한 지점 (노린 대상이 없을 때 쓴다)
        public readonly ITargetable AimTarget;   // 노린 대상, 없으면 조준점으로 쏜다
        public readonly IDamageable Target;   // 맞은 적, 판정 전에는 null
        public readonly double CritChance;    // 이번 시전의 크리티컬 확률, 음수면 시전자 스탯을 쓴다
        public readonly int HitWeight;        // 명중으로 세는 무게 (빔의 이어 때리기는 0)

        /// <summary>시전 정보를 담아 만든다.</summary>
        /// <param name="self">시전자</param>
        /// <param name="data">시전한 스킬 데이터</param>
        /// <param name="skillDamage">마법서 배율</param>
        /// <param name="aimPoint">조준한 지점</param>
        /// <param name="aimTarget">노린 대상, 없으면 null</param>
        /// <param name="target">맞은 적, 판정 전이면 null</param>
        /// <param name="critChance">크리티컬 확률, 음수면 시전자 스탯</param>
        /// <param name="hitWeight">명중으로 세는 무게</param>
        public SkillContext(ISkillUser self, ActiveSkillData data, double skillDamage, Vector3 aimPoint, ITargetable aimTarget, IDamageable target = null, double critChance = -1d, int hitWeight = 1)
        {
            Self = self;
            Data = data;
            SkillDamage = skillDamage;
            AimPoint = aimPoint;
            AimTarget = aimTarget;
            Target = target;
            CritChance = critChance;
            HitWeight = hitWeight;
        }

        /// <summary>맞은 적과 그 한 번의 배율을 넣은 시전 정보를 만든다.</summary>
        /// <param name="target">맞은 적</param>
        /// <param name="skillDamage">이번 한 번의 마법서 배율</param>
        /// <param name="hitWeight">명중으로 세는 무게</param>
        /// <returns>효과에 넘길 시전 정보</returns>
        public SkillContext WithHit(IDamageable target, double skillDamage, int hitWeight)
        {
            return new SkillContext(Self, Data, skillDamage, AimPoint, AimTarget, target, CritChance, hitWeight);
        }
    }
}
