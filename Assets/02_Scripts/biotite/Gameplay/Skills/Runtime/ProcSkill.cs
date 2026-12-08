namespace Skills
{
    // 클릭할 때 확률로 발동하는 스킬 (나중에 구현)
    public class ProcSkill : SkillBase
    {
        /// <summary>확률 스킬 데이터로 만든다.</summary>
        /// <param name="data">확률 스킬 데이터</param>
        /// <param name="caster">투사체를 만들어 줄 시전기</param>
        public ProcSkill(ClickSkillData data, SkillCaster caster) : base(data, caster)
        {
        }
    }
}
