using System;
using UnityEngine;

namespace CastleSystem
{
    // 기물이나 고른 병사를 기다리지 않고 행동하게 한다
    [Serializable]
    public class ActNowEffect : TriggerEffect
    {
        private const string ACT_NOW = "즉시 발동";   // 문구 끝말

        [SerializeField, Min(1)] private int count = 1;   // 대상을 즉시 발동시킬 횟수
        [SerializeField, Min(0f)] private double damageMultiplier = 1d;   // 즉시 쏘는 공격의 피해 배율

        public override bool IsTargetShown => true;

        /// <summary>대상 기물을 즉시 발동시키고, 병사를 골랐으면 그 병사만 더 때리게 한다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (IEffectTarget receiver in context.Receivers)
            {
                if (receiver is PartBody body) body.Activate(count, damageMultiplier);
                else if (receiver is Unit unit) for (int i = 0; i < count; i++) unit.AddStrike(damageMultiplier);
            }
        }

        /// <summary>횟수와 피해 배율을 쓴다 (배율은 그대로 쓴다).</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string power = damageMultiplier != 1d ? $"{damageMultiplier:0.#}배 피해로 " : string.Empty;
            return count > 1 ? $"{power}{count}번 {ACT_NOW}" : $"{power}{ACT_NOW}";
        }
    }
}
