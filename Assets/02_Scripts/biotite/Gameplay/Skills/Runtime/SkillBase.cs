using Combat;
using UnityEngine;

namespace Skills
{
    // 배틀존에서 슬롯 데이터로 만들어지는 스킬, 발동 방식별로 상속한다
    public abstract class SkillBase
    {
        protected readonly SkillCaster caster;

        public SkillData Data { get; }
        public virtual int HitsRemaining => 0;          // 시전까지 남은 평타 수
        public virtual float CooldownRatio => 0f;       // 남은 충전 비율 (1 = 방금 씀, 0 = 준비됨)

        /// <summary>스킬 데이터와 투사체를 낼 시전기를 받아 만든다.</summary>
        /// <param name="data">스킬 데이터</param>
        /// <param name="caster">투사체를 만들어 줄 시전기</param>
        protected SkillBase(SkillData data, SkillCaster caster)
        {
            Data = data;
            this.caster = caster;
        }

        /// <summary>시간에 따른 상태(평타 간격, 여러 발 간격)를 갱신한다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="self">시전자</param>
        public virtual void Tick(float deltaTime, Entity self)
        {
        }

        /// <summary>평타가 한 번 나갔을 때 충전을 쌓는다.</summary>
        /// <param name="self">시전자</param>
        public virtual void OnBasicAttack(Entity self)
        {
        }

        /// <summary>대상(없으면 조준점)으로 시전을 시도한다. 시전하지 않는 스킬은 false를 반환한다.</summary>
        /// <param name="self">시전자</param>
        /// <param name="target">노린 대상, 없으면 null</param>
        /// <param name="aimPoint">대상이 없을 때 쏠 조준점</param>
        /// <returns>시전했는지</returns>
        public virtual bool TryCast(Entity self, ITargetable target, Vector3 aimPoint)
        {
            return false;
        }
    }
}
