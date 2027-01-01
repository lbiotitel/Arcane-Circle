using System;
using UnityEngine;

namespace CastleSystem
{
    // 적 병사들의 보호막을 빼앗아 우리 보호막으로 삼는다
    [Serializable]
    public class StealShieldEffect : TriggerEffect
    {
        [SerializeField, Min(0f)] private double amount = 10d;   // 빼앗을 보호막의 최대 양

        /// <summary>적의 보호막을 빼앗아 우리 병사들에게 준다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            double taken = context.Hostile.Army.Health.TakeShield(amount * context.Scale);
            PartBody owner = context.OwnerBody;
            if (owner != null) owner.AddShield(taken);
        }

        /// <summary>빼앗는 양을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"적 보호막 {amount * scale:0.#}을 빼앗는다";
        }
    }
}
