using System;
using UnityEngine;

namespace WagonSystem
{
    // 맞은 적 기물의 보호막을 빼앗아 자기 보호막으로 삼는다
    [Serializable]
    public class StealShieldEffect : AbilityEffect
    {
        [SerializeField, Min(0f)] private double amount = 10d;   // 빼앗을 보호막의 최대 양

        /// <summary>맞은 기물의 보호막을 빼앗아 자기에게 준다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            if (!(context.Target is RunnerPart victim) || victim == null) return;
            double taken = victim.TakeShield(amount * context.Scale);
            RunnerPart owner = context.OwnerBody;
            if (owner != null) owner.AddShield(taken);
        }

        /// <summary>빼앗는 양을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"맞은 적 보호막 {amount * scale:0.#}을 빼앗는다";
        }
    }
}
