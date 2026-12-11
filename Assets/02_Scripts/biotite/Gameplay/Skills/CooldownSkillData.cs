using UnityEngine;

namespace Skills
{
    // 쿨타임마다 자동 시전하는 스킬
    [CreateAssetMenu(fileName = "NewCooldownSkillData", menuName = "Skills/Cooldown Skill Data")]
    public class CooldownSkillData : ActiveSkillData
    {
        [SerializeField, Min(0f)] private float cooldown;   // 기본 쿨타임 (초)
        [SerializeField, Min(0f)] private double skillDamage = 1d;   // 마법서 배율, 피해 = 공격력 × 이 값 × ...

        [SerializeField, Min(1)] private int shotCount = 1;           // 한 번 시전에 쏘는 발 수, 피해는 발 수로 나눈다
        [SerializeField, Min(0f)] private float shotInterval = 0.1f;   // 발 사이 간격 (초)

        public float Cooldown => cooldown;
        public double SkillDamage => skillDamage;

        public int ShotCount => shotCount;
        public float ShotInterval => shotInterval;
    }
}
