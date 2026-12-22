using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace WagonSystem
{
    // 대상 기물에 체력보다 먼저 깎이는 보호막을 준다
    [Serializable]
    public class ShieldEffect : TriggerEffect
    {
        [SerializeField, Min(0f)] private double amount = 10d;   // 줄 보호막 양 (개수를 곱하면 하나마다의 양)
        [SerializeField, FormerlySerializedAs("toSource")] private bool isSourceTargeted;   // 대상 대신 사건을 일으킨 기물에 줄지

        public override bool IsTargetShown => true;

        /// <summary>보호막을 준다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            if (!isSourceTargeted)
            {
                foreach (PartBody body in context.Targets) body.AddShield(amount * context.Scale);
                return;
            }
            PartBody source = context.Team.FindBody(context.Source);
            if (source != null) source.AddShield(amount * context.Scale);
        }

        /// <summary>보호막 양을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"{(isSourceTargeted ? "그 기물에 " : string.Empty)}보호막 {(amount < 1d ? $"{amount * scale * 100d:0}%" : $"{amount * scale:0.#}")}";
        }
    }
}
