using Combat;
using UnityEngine;

namespace Skills
{
    // 스킬 한 번의 시전 정보, 투사체를 거쳐 효과까지 전달된다
    public readonly struct SkillContext
    {
        public readonly Entity Self;
        public readonly ActiveSkillData Data;
        public readonly double SkillDamage;   // 마법서 배율
        public readonly Vector3 AimPoint;     // 조준한 바닥 지점
        public readonly IDamageable Target;   // 맞은 적, 판정 전에는 null

        /// <summary>시전 정보를 담아 만든다.</summary>
        /// <param name="self">시전자</param>
        /// <param name="data">시전한 스킬 데이터</param>
        /// <param name="skillDamage">마법서 배율</param>
        /// <param name="aimPoint">조준한 바닥 지점</param>
        /// <param name="target">맞은 적, 판정 전이면 null</param>
        public SkillContext(Entity self, ActiveSkillData data, double skillDamage, Vector3 aimPoint, IDamageable target = null)
        {
            Self = self;
            Data = data;
            SkillDamage = skillDamage;
            AimPoint = aimPoint;
            Target = target;
        }

        /// <summary>맞은 적과 그 한 번의 배율을 넣은 시전 정보를 만든다.</summary>
        /// <param name="target">맞은 적</param>
        /// <param name="skillDamage">이번 한 번의 마법서 배율</param>
        /// <returns>효과에 넘길 시전 정보</returns>
        public SkillContext WithHit(IDamageable target, double skillDamage)
        {
            return new SkillContext(Self, Data, skillDamage, AimPoint, target);
        }
    }
}
