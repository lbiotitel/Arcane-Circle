using System;
using System.Collections.Generic;
using Combat;
using UnityEngine;

namespace CastleSystem
{
    // 사건에서 잃은 체력의 몇 배를 적 앞줄 병사들에게 나눠 피해로 준다
    [Serializable]
    public class RetaliateEffect : TriggerEffect
    {
        [SerializeField, Min(0f)] private double multiplier = 2d;   // 잃은 체력에 곱할 배율

        /// <summary>잃은 양에 배율을 곱해 적 앞줄에 준다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            double amount = context.Event.Amount * multiplier * context.Scale;
            if (amount <= 0d) return;
            List<Unit> front = context.Hostile.Army.FindFrontUnits();
            foreach (Unit unit in front) unit.TakeDamage(DamageContext.Fixed(amount / front.Count, context.Owner));
        }

        /// <summary>돌려줄 피해를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"적 앞줄 병사들에게 잃은 체력의 {multiplier * scale:0.#}배 피해를 나눠 준다";
        }
    }
}
