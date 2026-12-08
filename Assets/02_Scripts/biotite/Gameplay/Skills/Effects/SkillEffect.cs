using UnityEngine;

namespace Skills
{
    // 스킬 모션이 끝난 뒤 실행되는 효과, 종류별로 상속해 에셋으로 만든다
    public abstract class SkillEffect : ScriptableObject
    {
        /// <summary>스킬 정보로 효과를 적용한다.</summary>
        /// <param name="context">시전자·대상·스킬 정보</param>
        public abstract void Apply(SkillContext context);
    }
}
