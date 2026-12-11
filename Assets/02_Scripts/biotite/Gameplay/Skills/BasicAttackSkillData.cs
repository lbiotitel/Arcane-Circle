using UnityEngine;

namespace Skills
{
    // 평타 슬롯에 끼우는 스킬, 공격 간격마다 나가고 나갈 때마다 등록 스킬을 충전한다
    [CreateAssetMenu(fileName = "NewBasicAttackSkillData", menuName = "Skills/Basic Attack Skill Data")]
    public class BasicAttackSkillData : ActiveSkillData
    {
        [SerializeField, Min(0f)] private double skillDamage = 1d;          // 피해 배율, 피해 = 공격력 × 이 값 × ...
        [SerializeField, Min(0.1f)] private float attackInterval = 0.4f;   // 공격 속도 1일 때 평타 간격 (초)

        public double SkillDamage => skillDamage;
        public float AttackInterval => attackInterval;
    }
}
