using System;
using UnityEngine;

namespace WagonSystem
{
    // 대상 부품의 체력을 최대 체력 비율로 채우거나 깎는다
    [Serializable]
    public class HealthEffect : AbilityEffect
    {
        [SerializeField, Range(-1f, 1f)] private float ratio;   // 최대 체력 비율, 음수면 깎는다

        /// <summary>대상 부품의 체력을 바꾼다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            foreach (PlacedPart part in context.Targets) context.Wagon.ChangePartHp(part, GetRatio(context.Scale));
        }

        /// <summary>채우거나 깎는 비율을 쓴다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            double percent = Math.Abs(GetRatio(scale)) * 100d;
            return ratio < 0f ? $"체력 {percent:0.#}% 잃음" : $"체력 {percent:0.#}% 회복";
        }

        /// <summary>회복만 레벨 배율을 곱한다 (대가로 잃는 체력은 늘지 않는다).</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>체력 비율</returns>
        private double GetRatio(double scale)
        {
            return ratio < 0f ? ratio : ratio * scale;
        }
    }
}
