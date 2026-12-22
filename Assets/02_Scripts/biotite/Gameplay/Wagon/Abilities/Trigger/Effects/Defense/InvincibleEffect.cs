using System;
using UnityEngine;

namespace WagonSystem
{
    // 대상 기물이나 병사가 잠깐 피해를 받지 않게 한다
    [Serializable]
    public class InvincibleEffect : TriggerEffect
    {
        [SerializeField, Min(0.1f)] private float duration = 2f;   // 유지 시간 (초)

        public override bool IsTargetShown => true;

        /// <summary>무적을 건다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (IStatusTarget receiver in context.Receivers) receiver.Status.TryAdd(EStatus.Invincible, 0d, context.Owner, duration);
        }

        /// <summary>유지 시간을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"무적 ({duration:0.#}초)";
        }
    }
}
