using System;
using UnityEngine;

namespace WagonSystem
{
    // 대상 기물의 체력을 최대 체력 비율로 채우거나 깎는다
    [Serializable]
    public class HealthEffect : AbilityEffect
    {
        [SerializeField, Range(-1f, 1f)] private float ratio;   // 최대 체력 비율, 음수면 깎는다

        /// <summary>대상 기물의 체력을 바꾸고, 채웠으면 회복했다고 알린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            foreach (RunnerPart body in context.Targets)
            {
                if (ratio < 0f) body.Lose(body.MaxHp * -ratio);
                else body.Heal(body.MaxHp * ratio * context.Scale);
            }
            if (ratio > 0f) context.Runner.Raise(new DuelEvent(ETrigger.Healed, context.Runner.SideOf(context.Team), context.Owner, context.Position));
        }

        /// <summary>채우거나 깎는 비율을 쓴다 (대가로 잃는 체력은 레벨을 따르지 않는다).</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return ratio < 0f ? $"체력 {-ratio * 100f:0.#}% 잃음" : $"체력 {ratio * scale * 100d:0.#}% 회복";
        }
    }
}
