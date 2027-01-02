using System;
using UnityEngine;

namespace CastleSystem
{
    // 대상 기물과 그 병사가 이번 대결 동안 조건에 맞는 공격을 할 때마다 보너스를 받게 한다
    [Serializable]
    public class GrantModifierEffect : TriggerEffect
    {
        [SerializeField] private AttackBonus modifier = new AttackBonus();   // 걸어 줄 조건부 공격 보너스

        public override bool IsTargetShown => true;
        public override EStartStep StartStep => EStartStep.Boost;

        /// <summary>대상 기물의 효과 통장에 보너스를 건다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (PartBody body in context.Targets) body.EffectAccount.AddAttackBonus(modifier, context.Scale);
        }

        /// <summary>어떤 공격에 무엇이 붙는지 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>예: "화상에 걸린 적에게 피해 +15%"</returns>
        public override string Describe(double scale)
        {
            return modifier.Describe(scale);
        }
    }
}
