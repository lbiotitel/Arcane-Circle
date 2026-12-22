using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace WagonSystem
{
    // 사건에서 준 피해만큼 마차나 자기 체력을 회복한다 (흡혈)
    [Serializable]
    public class LifestealEffect : TriggerEffect
    {
        [SerializeField, Min(0f)] private float ratio = 1f;   // 준 피해에 곱할 회복 비율
        [SerializeField, FormerlySerializedAs("toWagon")] private bool isWagonHealed = true;          // 마차(다친 기물부터)를 회복할지, 아니면 자기만

        /// <summary>준 피해만큼 회복하고 흡혈·회복 사건을 알린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            double amount = context.Event.Amount * ratio * context.Scale;
            if (amount <= 0d) return;
            double healed;
            if (isWagonHealed) healed = context.WagonController.Wagon.Heal(amount);
            else
            {
                PartBody body = context.OwnerBody;
                if (body == null) return;
                double before = body.Hp;
                body.Heal(amount);
                healed = body.Hp - before;
            }
            if (healed <= 0d) return;
            context.Raise(ETrigger.Leeched, context.Position, amount: healed);
            context.Raise(ETrigger.Healed, context.Position);
        }

        /// <summary>회복할 비율과 대상을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            double rate = ratio * scale;
            string amount = Math.Abs(rate - 1d) < 0.001d ? "준 피해만큼" : $"준 피해의 {rate * 100d:0}%만큼";
            return $"{amount} {(isWagonHealed ? "마차 " : string.Empty)}체력 회복";
        }
    }
}
