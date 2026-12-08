using UnityEngine;

namespace Skills
{
    // 시전되는 스킬의 공통 데이터, 마나를 쓰고 VFX를 낸다
    public abstract class ActiveSkillData : SkillData
    {
        [SerializeField, Min(0f)] private float manaCost;
        [SerializeField] private SkillVfxData vfx;

        public float ManaCost => manaCost;
        public SkillVfxData Vfx => vfx;
    }
}
