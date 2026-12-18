using System.Collections.Generic;
using UnityEngine;

namespace Skills
{
    // 시전되는 스킬의 공통 데이터, VFX·효과음·효과를 낸다
    public abstract class ActiveSkillData : SkillData
    {
        [SerializeField] private SkillVfxData vfx;
        [SerializeField] private string castSfxKey;   // 시전할 때 효과음 주소, 비우면 무음
        [SerializeField] private string hitSfxKey;    // 도착할 때 효과음 주소, 비우면 무음
        [SerializeReference] private List<SkillEffect> skillEffects = new List<SkillEffect>();   // 모션이 끝난 뒤 차례로 실행, 스킬마다 따로 갖는다

        public SkillVfxData Vfx => vfx;
        public string CastSfxKey => castSfxKey;
        public string HitSfxKey => hitSfxKey;
        public IReadOnlyList<SkillEffect> Effects => skillEffects;
    }
}
