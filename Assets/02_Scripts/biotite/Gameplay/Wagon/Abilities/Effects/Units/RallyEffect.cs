using System;
using UnityEngine;

namespace WagonSystem
{
    // 우리 병사가 모두 한 적에게 돌격하게 한다
    [Serializable]
    public class RallyEffect : AbilityEffect
    {
        [SerializeField, Min(0.1f)] private float duration = 3f;        // 돌격 시간 (초)
        [SerializeField, Min(0f)] private double damageBonus = 0.5d;   // 돌격 중 피해 증가

        /// <summary>적 앞 기물로 돌격시킨다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            context.Wagon.Army.Rally(context.Hostile.WagonEntity.GetTarget(context.OwnerBody.Position), duration, damageBonus * context.Scale);
        }

        /// <summary>돌격 시간과 피해 증가를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"우리 병사가 모두 한 적에게 돌격 ({duration:0.#}초 동안 피해 +{damageBonus * scale * 100d:0}%)";
        }
    }
}
