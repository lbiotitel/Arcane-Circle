using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 대상 기물의 체력을 고정 수치만큼 채우거나 최대 체력 비율만큼 깎는다
    [Serializable]
    [MovedFrom(false, sourceClassName: "HealthEffect")]   // 에셋에 저장된 옛 이름
    public class ChangeHpEffect : TriggerEffect
    {
        [SerializeField, Min(0f)] private float amount;         // 채울 체력 (시트 체력 단위)
        [SerializeField, Range(-1f, 1f)] private float ratio;   // 최대 체력 비율로 채울 양, 음수면 대가로 잃는다

        public override bool ShowsTarget => true;

        /// <summary>대상의 체력을 바꾸고, 양으로 채웠으면 회복했다고 알린다 (비율로 채운 것은 회복 사건으로 세지 않는다).</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            if (ratio < 0f) foreach (PartBody body in context.Targets) body.Lose(body.MaxHp * -ratio);
            foreach (IStatusTarget receiver in context.Receivers)
            {
                double healed = amount * context.Scale * receiver.HpScale + receiver.MaxHp * Math.Max(0f, ratio);
                if (healed > 0d) receiver.Heal(healed);
            }
            if (amount > 0f) context.Raise(ETrigger.Healed, context.Position);
        }

        /// <summary>채우는 양이나 깎는 비율을 쓴다 (비율은 수치 배율을 따르지 않는다).</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            if (ratio >= 1f) return "체력을 가득 회복";
            if (ratio > 0f) return $"최대 체력 {ratio * 100f:0.#}% 회복";
            return ratio < 0f ? $"체력 {-ratio * 100f:0.#}% 잃음" : $"체력 {amount * scale:0.#} 회복";
        }
    }
}
