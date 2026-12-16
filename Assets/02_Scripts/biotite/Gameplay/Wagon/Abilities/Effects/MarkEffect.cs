using System;
using UnityEngine;

namespace WagonSystem
{
    // 적 기물 하나에 표식을 걸어 우리 포탑이 모두 노리게 한다, 부서지면 다음 기물로 옮겨 간다
    [Serializable]
    public class MarkEffect : AbilityEffect
    {
        [SerializeField, Min(0f)] private double damageBonus = 0.25d;   // 표식이 받는 포탑 피해 증가

        /// <summary>표식을 건다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            context.Hostile.WagonEntity.Mark(damageBonus * context.Scale);
        }

        /// <summary>피해 증가를 쓴다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"적 기물 하나에 표식, 우리 포탑이 모두 노리고 피해 +{damageBonus * scale * 100d:0}% (부서지면 다음 기물로)";
        }
    }
}
