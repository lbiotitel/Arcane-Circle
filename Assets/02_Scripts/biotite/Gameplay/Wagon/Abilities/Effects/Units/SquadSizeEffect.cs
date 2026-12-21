using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 대상 막사가 이번 대결 동안 부르는 부대를 늘린다
    [Serializable]
    [MovedFrom(false, sourceClassName: "SquadGrowEffect")]   // 에셋에 저장된 옛 이름
    public class SquadSizeEffect : AbilityEffect
    {
        [SerializeField, Min(0)] private int add = 1;   // 부대에 더할 병사 수
        [SerializeField, Min(0)] private int max;    // 늘릴 수 있는 최대, 0이면 제한 없음
        [SerializeField] private bool doubles;       // 더하는 대신 부대를 2배로 할지

        public override bool ShowsTarget => true;

        /// <summary>부대 인원을 늘린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            foreach (PartBody body in context.Targets)
            {
                if (!(body.Action is Barracks)) continue;
                int bonus = body.Part.Duel.SquadBonus + (doubles ? body.Part.UnitPiece.SquadSize : (int)(add * context.Scale));
                body.Part.Duel.SquadBonus = max > 0 ? Mathf.Min(max, bonus) : bonus;
            }
        }

        /// <summary>늘어나는 인원을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            if (doubles) return "부대 2배";
            return $"다음 부대부터 +{(int)(add * scale)}명{(max > 0 ? $" (최대 +{max})" : string.Empty)}";
        }
    }
}
