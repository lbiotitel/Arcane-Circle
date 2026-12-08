using UnityEngine;

namespace Skills
{
    // 클릭할 때마다 확률로 발동하는 스킬
    [CreateAssetMenu(fileName = "NewClickSkillData", menuName = "Skills/Click Skill Data")]
    public class ClickSkillData : ActiveSkillData
    {
        [SerializeField, Range(0f, 1f)] private float procChance;   // 클릭 1회당 발동 확률

        public float ProcChance => procChance;
    }
}
