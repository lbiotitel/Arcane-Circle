using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 대상 중 가장 싼 기물을 부수고 그 능력을 이번 대결 동안 이어받는다
    [Serializable]
    [MovedFrom(false, sourceClassName: "SacrificeEffect")]   // 에셋에 저장된 옛 이름
    public class SacrificeCheapestEffect : TriggerEffect
    {
        [SerializeField, Min(1f)] private double multiplier = 2d;   // 이어받은 능력의 배율
        [SerializeField] private bool inherits = true;              // 부순 기물의 능력을 이어받을지

        public override bool ShowsTarget => true;

        /// <summary>가장 싼 기물의 능력을 이어받고 부순다 (성은 제외).</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            PartBody victim = null;
            foreach (PartBody body in context.Targets)
            {
                if (body.Part == context.Owner || body.Part.Data.IsTower) continue;
                if (victim == null || body.Part.Data.Price < victim.Part.Data.Price) victim = body;
            }
            if (victim == null) return;
            if (inherits) context.Abilities.Copy(context.Team, context.Owner, victim.Part, multiplier);
            victim.Lose(victim.Hp);
        }

        /// <summary>이어받는 배율을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return inherits ? $"가장 싼 하나를 부수고 그 능력을 {multiplier:0.#}배로 이어받음" : "가장 싼 하나를 부숨";
        }
    }
}
