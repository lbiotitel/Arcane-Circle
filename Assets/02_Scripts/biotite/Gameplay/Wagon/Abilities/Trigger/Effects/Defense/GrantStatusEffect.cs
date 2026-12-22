using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 대상 우리 기물이나 병사에게 이로운 상태(무적·축복)를 건다
    [Serializable]
    [MovedFrom(true, sourceClassName: "InvincibleEffect")]
    public class GrantStatusEffect : TriggerEffect
    {
        [SerializeField] private EStatus status = EStatus.Invincible;   // 걸 상태
        [SerializeField, Min(0.1f)] private float duration = 2f;        // 유지 시간 (초)

        public override bool IsTargetShown => true;

        /// <summary>대상에게 상태를 건다 (걸려 있으면 시간만 다시 채운다).</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (IStatusTarget receiver in context.Receivers) receiver.Status.TryAdd(status, 0d, context.Owner, duration);
        }

        /// <summary>상태가 하는 일과 유지 시간을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>예: "축복 (받는 피해 -10%, 2초)"</returns>
        public override string Describe(double scale)
        {
            return $"{StatusStyle.GetName(status)} ({StatusFactory.Get(status).Describe(duration)})";
        }
    }
}
