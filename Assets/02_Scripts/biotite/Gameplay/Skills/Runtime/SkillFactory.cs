using System;
using System.Collections.Generic;

namespace Skills
{
    // 스킬 데이터 타입별 생성 함수를 미리 등록해 두고 슬롯 데이터로 런타임 스킬을 만든다
    public static class SkillFactory
    {
        private static readonly Dictionary<Type, Func<SkillData, SkillCaster, SkillBase>> creators = new Dictionary<Type, Func<SkillData, SkillCaster, SkillBase>>
        {
            { typeof(CooldownSkillData), (data, caster) => new CooldownSkill((CooldownSkillData)data, caster) },
            { typeof(ClickSkillData), (data, caster) => new ProcSkill((ClickSkillData)data, caster) },
            { typeof(PassiveSkillData), (data, caster) => new PassiveSkill((PassiveSkillData)data, caster) },
        };

        /// <summary>데이터 타입에 등록된 생성 함수로 스킬을 만든다.</summary>
        /// <param name="data">슬롯의 스킬 데이터</param>
        /// <param name="caster">투사체를 만들어 줄 시전기</param>
        /// <returns>만든 스킬, 빈 슬롯이거나 등록되지 않은 타입이면 null</returns>
        public static SkillBase Create(SkillData data, SkillCaster caster)
        {
            if (data == null)
            {
                return null;
            }
            if (!creators.TryGetValue(data.GetType(), out Func<SkillData, SkillCaster, SkillBase> create))
            {
                Logger.LogWarning($"[SkillFactory] {data.GetType().Name} has no registered creator.");
                return null;
            }
            return create(data, caster);
        }
    }
}
