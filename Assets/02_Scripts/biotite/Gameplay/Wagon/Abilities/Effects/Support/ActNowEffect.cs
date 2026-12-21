using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 포탑·성은 기다리지 않고 쏘게 하고 막사는 부대를 부르게 한다
    [Serializable]
    [MovedFrom(false, sourceClassName: "ActivateEffect")]   // 에셋에 저장된 옛 이름
    public class ActNowEffect : AbilityEffect
    {
        [SerializeField, Min(1)] private int count = 1;   // 대상을 즉시 발동시킬 횟수
        [SerializeField, Min(0f)] private double damageMultiplier = 1d;   // 즉시 쏘는 공격의 피해 배율
        [SerializeField, Min(0f)] private float stagger;                  // 대상마다 차례로 늦출 시간 (초)

        public override bool ShowsTarget => true;

        /// <summary>대상 기물을 즉시 발동시킨다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            for (int i = 0; i < context.Targets.Count; i++) context.Targets[i].Activate(count, damageMultiplier, i * stagger);
        }

        /// <summary>횟수와 피해 배율을 쓴다 (배율은 그대로 쓴다).</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string power = damageMultiplier != 1d ? $"{damageMultiplier:0.#}배 피해로 " : string.Empty;
            string order = stagger > 0f ? $"{stagger:0.#}초 간격으로 차례로 " : string.Empty;
            return count > 1 ? $"{order}{power}{count}번 즉시 발동" : $"{order}{power}즉시 발동";
        }
    }
}
