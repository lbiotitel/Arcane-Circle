using System;
using UnityEngine;

namespace WagonSystem
{
    // 대상 기물의 체력을 고정 수치만큼 채우거나 최대 체력 비율만큼 깎는다
    [Serializable]
    public class HealthEffect : AbilityEffect
    {
        [SerializeField, Min(0f)] private float amount;         // 채울 체력 (시트 체력 단위)
        [SerializeField, Range(-1f, 0f)] private float ratio;   // 대가로 잃을 최대 체력 비율 (음수)

        /// <summary>대상 기물의 체력을 바꾸고, 채웠으면 회복했다고 알린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            foreach (RunnerPart body in context.Targets)
            {
                if (ratio < 0f) body.Lose(body.MaxHp * -ratio);
                if (amount > 0f) body.Heal(amount * context.Scale * body.HpScale);
            }
            if (amount > 0f) context.Runner.Raise(new DuelEvent(ETrigger.Healed, context.Runner.SideOf(context.Team), context.Owner, context.Position));
        }

        /// <summary>채우는 양이나 깎는 비율을 쓴다 (대가로 잃는 체력은 수치 배율을 따르지 않는다).</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return ratio < 0f ? $"체력 {-ratio * 100f:0.#}% 잃음" : $"체력 {amount * scale:0.#} 회복";
        }
    }
}
