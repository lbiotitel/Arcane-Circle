using System;
using UnityEngine;

namespace CastleSystem
{
    // 우리 병사들에게 체력보다 먼저 깎이는 보호막을 나눠 준다
    [Serializable]
    public class ShieldEffect : TriggerEffect
    {
        [SerializeField, Min(0f)] private double amount = 10d;   // 줄 보호막 양, 병사에게 줄 때는 최대 체력 비율 (개수를 곱하면 하나마다의 양)

        public override bool IsTargetShown => true;
        public override bool IsArmyShared => true;
        public override EBlessing Blessing => EBlessing.Shield;

        /// <summary>보호막을 주고 알린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            if (context.Receivers.Count == 0) return;
            context.EnqueueEvent(ETrigger.Recovered, context.Position);
            if (context.Receivers[0] is Unit)
            {
                foreach (IEffectTarget receiver in context.Receivers) if (receiver is Unit unit) unit.AddShield(unit.MaxHp * amount * context.Scale);
                return;
            }
            if (context.Targets.Count > 0) context.Targets[0].AddShield(amount * context.Scale);   // 우리 병사들이 나눠 갖는다
        }

        /// <summary>보호막 양을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"보호막 {(amount < 1d ? $"{amount * scale * 100d:0}%" : $"{amount * scale:0.#}")}";
        }
    }
}
