using System;
using UnityEngine;

namespace CastleSystem
{
    // 사건에서 준 피해만큼 우리 병사들의 체력을 회복한다 (흡혈)
    [Serializable]
    public class LifestealEffect : TriggerEffect
    {
        [SerializeField, Min(0f)] private float ratio = 1f;   // 준 피해에 곱할 회복 비율

        public override bool IsArmyShared => true;

        /// <summary>준 피해만큼 회복하고 흡혈·회복 사건을 알린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            double amount = context.Event.Amount * ratio * context.Scale;
            if (amount <= 0d) return;
            PartBody body = context.OwnerBody;
            if (body == null) return;
            double healed = context.CastleController.Army.Health.Heal(body, amount);
            if (healed <= 0d) return;
            context.EnqueueEvent(ETrigger.Leeched, context.Position, amount: healed);
            context.EnqueueEvent(ETrigger.Healed, context.Position);
        }

        /// <summary>회복할 비율을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            double rate = ratio * scale;
            string amount = Math.Abs(rate - 1d) < 0.001d ? "준 피해만큼" : $"준 피해의 {rate * 100d:0}%만큼";
            return $"{amount} 체력 회복";
        }
    }
}
