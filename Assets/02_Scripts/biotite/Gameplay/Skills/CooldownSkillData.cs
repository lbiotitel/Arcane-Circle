using UnityEngine;

namespace Skills
{
    // 쿨타임마다 자동 시전하는 스킬
    [CreateAssetMenu(fileName = "NewCooldownSkillData", menuName = "Skills/Cooldown Skill Data")]
    public class CooldownSkillData : ActiveSkillData
    {
        [SerializeField, Min(0f)] private float cooldown;   // 기본 쿨타임 (초)

        public float Cooldown => cooldown;
    }
}
