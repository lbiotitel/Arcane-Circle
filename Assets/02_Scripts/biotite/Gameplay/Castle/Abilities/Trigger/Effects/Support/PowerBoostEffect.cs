using System;
using UnityEngine;

namespace CastleSystem
{
    // 대상 기물의 능력 수치 배율을 이번 대결 동안 올린다
    [Serializable]
    public class PowerBoostEffect : TriggerEffect
    {
        [SerializeField, Min(0f)] private float ratio;   // 올릴 배율

        public override bool IsTargetShown => true;
        public override EStartStep StartStep => EStartStep.Power;

        /// <summary>받는 기물의 배율을 올린다 (배율끼리는 곱하지 않는다).</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (PartBody body in context.Targets) body.EffectAccount.Power += ratio * context.Count;
        }

        /// <summary>올릴 배율을 쓴다.</summary>
        /// <param name="scale">수치 배율 (쓰지 않는다)</param>
        /// <returns>예: "능력 수치 +60%"</returns>
        public override string Describe(double scale)
        {
            return $"능력 수치 +{ratio * 100f:0.#}%";
        }
    }
}
