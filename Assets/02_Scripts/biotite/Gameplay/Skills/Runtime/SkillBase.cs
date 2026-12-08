using Combat;

namespace Skills
{
    // 배틀존에서 슬롯 데이터로 만들어지는 스킬, 발동 방식별로 상속한다
    public abstract class SkillBase
    {
        protected readonly SkillCaster caster;

        public SkillData Data { get; }

        /// <summary>스킬 데이터와 투사체를 낼 시전기를 받아 만든다.</summary>
        /// <param name="data">스킬 데이터</param>
        /// <param name="caster">투사체를 만들어 줄 시전기</param>
        protected SkillBase(SkillData data, SkillCaster caster)
        {
            Data = data;
            this.caster = caster;
        }

        /// <summary>매 프레임 발동 조건을 검사한다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="self">시전자</param>
        /// <param name="target">현재 대상, 없으면 null</param>
        public virtual void Tick(float deltaTime, Player self, ITargetable target)
        {
        }

        /// <summary>스킬을 발동한다.</summary>
        /// <param name="self">시전자</param>
        /// <param name="target">대상</param>
        protected virtual void DoSkill(Player self, ITargetable target)
        {
        }
    }
}
