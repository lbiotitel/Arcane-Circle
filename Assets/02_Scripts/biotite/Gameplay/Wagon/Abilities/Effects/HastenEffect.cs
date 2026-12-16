using System;
using UnityEngine;

namespace WagonSystem
{
    // 대상 막사의 소환 대기 시간을 줄인다
    [Serializable]
    public class HastenEffect : AbilityEffect
    {
        [SerializeField, Min(0.1f)] private float seconds = 1f;

        /// <summary>남은 대기 시간을 줄인다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            foreach (RunnerPart body in context.Targets) if (body.Barracks != null) body.Barracks.Hasten(seconds * (float)context.Scale);
        }

        /// <summary>줄이는 시간을 쓴다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"소환 대기 시간 {seconds * scale:0.#}초 단축";
        }
    }
}
