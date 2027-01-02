using System;
using UnityEngine;

namespace CastleSystem
{
    // 우리 병사들이나 병사 하나의 체력을 고정 수치만큼 채우거나 최대 체력 비율만큼 깎는다
    [Serializable]
    public class ChangeHpEffect : TriggerEffect
    {
        [SerializeField] private float amount;                  // 채울 체력, 음수면 대가로 잃는다
        [SerializeField, Range(-1f, 1f)] private float ratio;   // 최대 체력 비율로 채울 양, 음수면 대가로 잃는다

        public override bool IsTargetShown => true;
        public override bool IsArmyShared => true;
        public override EBlessing Blessing => amount < 0f || ratio < 0f ? EBlessing.Cost : EBlessing.Power;

        /// <summary>대상의 체력을 바꾸고, 부대를 채웠거나 양으로 채웠으면 회복했다고 알린다 (병사만 비율로 채운 것은 회복·보호막으로만 센다).</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            if (ratio < 0f && context.Targets.Count > 0) context.Targets[0].Lose(context.Targets[0].MaxHp * -ratio);
            if (amount < 0f && context.Targets.Count > 0) context.Targets[0].Lose(-amount * context.Scale);
            double healing = Math.Max(0f, amount) * context.Scale;
            bool isHealed = false;
            bool isArmyHealed = false;
            foreach (IEffectTarget receiver in context.Receivers)
            {
                double healed = healing + receiver.MaxHp * Math.Max(0f, ratio);
                if (healed > 0d) receiver.Heal(healed);
                isHealed |= healed > 0d;
                isArmyHealed |= healed > 0d && receiver is PartBody;
                if (receiver is PartBody) break;   // 우리 병사들이 나눠 받으니 기물이 여럿이어도 한 번만 회복한다
            }
            if (isArmyHealed || amount > 0f) context.EnqueueEvent(ETrigger.Healed, context.Position);
            if (isHealed) context.EnqueueEvent(ETrigger.Recovered, context.Position);
        }

        /// <summary>채우는 양이나 깎는 비율을 쓴다 (비율은 수치 배율을 따르지 않는다).</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            if (ratio >= 1f) return "체력을 가득 회복";
            if (ratio > 0f) return $"최대 체력 {ratio * 100f:0.#}% 회복";
            if (amount < 0f) return $"체력 {-amount * scale:0.#} 잃음";
            return ratio < 0f ? $"체력 {-ratio * 100f:0.#}% 잃음" : $"체력 {amount * scale:0.#} 회복";
        }
    }
}
