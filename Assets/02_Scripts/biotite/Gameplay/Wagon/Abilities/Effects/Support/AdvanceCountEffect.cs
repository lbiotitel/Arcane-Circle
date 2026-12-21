using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 우리 편 그 종류 기물의 "N번마다" 횟수를 채운다
    [Serializable]
    [MovedFrom(false, sourceClassName: "ChargeEffect")]   // 에셋에 저장된 옛 이름
    public class AdvanceCountEffect : TriggerEffect
    {
        [SerializeField] private EWagonPartKind kind = EWagonPartKind.Support;   // 횟수를 채워 줄 기물 종류
        [SerializeField, Min(0f)] private double amount = 5d;   // 채울 횟수

        /// <summary>횟수를 채운다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            context.Abilities.AdvanceCount(context.Team, kind, amount * context.Scale);
        }

        /// <summary>채울 대상과 양을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"모든 {EquipmentText.KindName(kind)}의 N번마다 횟수를 {amount * scale:0} 채운다";
        }
    }
}
