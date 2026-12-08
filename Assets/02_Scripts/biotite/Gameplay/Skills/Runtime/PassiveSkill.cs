namespace Skills
{
    // 등록해 두면 계속 적용되는 패시브 스킬 (나중에 구현)
    public class PassiveSkill : SkillBase
    {
        /// <summary>패시브 스킬 데이터로 만든다.</summary>
        /// <param name="data">패시브 스킬 데이터</param>
        /// <param name="caster">투사체를 만들어 줄 시전기</param>
        public PassiveSkill(PassiveSkillData data, SkillCaster caster) : base(data, caster)
        {
        }
    }
}
