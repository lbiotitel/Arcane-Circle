using UnityEngine;

namespace Skills
{
    // 평타 횟수만큼 충전되면 자동 시전하는 스킬
    [CreateAssetMenu(fileName = "NewCooldownSkillData", menuName = "Skills/Cooldown Skill Data")]
    public class CooldownSkillData : ActiveSkillData
    {
        [SerializeField, Min(1)] private int hitsRequired = 1;   // 시전에 필요한 평타 수 (쿨타임)
        [SerializeField, Min(0f)] private double skillDamage = 1d;   // 마법서 배율, 피해 = 공격력 × 이 값 × ...

        [SerializeField, Min(1)] private int shotCount = 1;           // 한 번 시전에 쏘는 발 수, 피해는 발 수로 나눈다
        [SerializeField, Min(0f)] private float shotInterval = 0.1f;   // 발 사이 간격 (초)

        public int HitsRequired => hitsRequired;
        public double SkillDamage => skillDamage;

        public int ShotCount => shotCount;
        public float ShotInterval => shotInterval;
    }
}
