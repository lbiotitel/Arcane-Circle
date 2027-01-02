using System;
using UnityEngine;

namespace CastleSystem
{
    // 대상 포탑이나 막사의 병사가 이번 대결 동안 노리는 적을 바꾼다
    [Serializable]
    public class AimEffect : TriggerEffect
    {
        [SerializeField] private EAim aim;   // 노릴 대상

        public override bool IsTargetShown => true;
        public override EStartStep StartStep => EStartStep.Boost;

        /// <summary>받는 기물의 조준을 바꾼다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (PartBody body in context.Targets) body.EffectAccount.Aim |= aim;
        }

        /// <summary>노리는 대상을 쓴다.</summary>
        /// <param name="scale">수치 배율 (쓰지 않는다)</param>
        /// <returns>예: "적 뒷줄 병사를 먼저 노린다"</returns>
        public override string Describe(double scale)
        {
            return aim switch
            {
                EAim.BackRow => "적 뒷줄 병사를 먼저 노린다",
                EAim.GuardFort => $"병사가 처음 {UnitTargeting.GUARD_TIME:0}초 동안 우리 성 앞을 지키며 공중군도 막는다",
                EAim.Shooters => "적 원거리 병사를 먼저 노린다",
                EAim.Weakest => "체력이 가장 낮은 적을 먼저 노린다",
                EAim.WithUnits => "우리 병사가 때리는 적을 먼저 쏜다",
                EAim.Strongest => "체력이 가장 높은 적을 먼저 노린다",
                _ => string.Empty,
            };
        }
    }
}
