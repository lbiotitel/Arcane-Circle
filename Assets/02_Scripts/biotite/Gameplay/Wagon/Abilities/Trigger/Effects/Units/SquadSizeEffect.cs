using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace WagonSystem
{
    // 대상 막사가 이번 대결 동안 부르는 부대를 늘린다
    [Serializable]
    public class SquadSizeEffect : TriggerEffect
    {
        [SerializeField, Min(0)] private int add = 1;   // 부대에 더할 병사 수
        [SerializeField, Min(0)] private int max;    // 늘릴 수 있는 최대, 0이면 제한 없음
        [SerializeField, FormerlySerializedAs("doubles")] private bool isDoubling;       // 더하는 대신 부대를 2배로 할지

        public override bool IsTargetShown => true;

        /// <summary>부대 인원을 늘린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (PartBody body in context.Targets)
            {
                if (!(body.PartAction is Barracks)) continue;
                int bonus = body.Part.PartDuelState.SquadBonus + (isDoubling ? body.EffectAccount.UnitPiece.SquadSize : (int)(add * context.Scale));
                body.Part.PartDuelState.SquadBonus = max > 0 ? Mathf.Min(max, bonus) : bonus;
            }
        }

        /// <summary>늘어나는 인원을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            if (isDoubling) return "부대 2배";
            return $"다음 부대부터 +{(int)(add * scale)}명{(max > 0 ? $" (최대 +{max})" : string.Empty)}";
        }
    }
}
