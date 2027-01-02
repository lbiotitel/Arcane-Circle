using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 우리 병사에게 이로운 상태(무적·축복·버프)를 건다
    [Serializable]
    public class GrantStatusEffect : TriggerEffect
    {
        [SerializeField] private EStatus status = EStatus.Invincible;   // 걸 상태
        [SerializeField, Min(0.1f)] private float duration = 2f;        // 유지 시간 (초)
        [SerializeField, Min(0f)] private double amount;                // 버프의 크기 (0.15면 15%), 0이면 상태 데이터의 값 그대로

        public override bool IsTargetShown => true;

        /// <summary>받을 병사에게 상태를 건다, 기물은 걸리지 않는다 (같은 스킬이 다시 걸면 시간만 채우고, 다른 스킬의 버프와는 더해진다).</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            double strength = amount > 0d ? amount * context.Scale : 1d;
            object giver = amount > 0d ? this : null;
            foreach (IEffectTarget receiver in context.Receivers) if (receiver is IStatusTarget taker) taker.Status.TryAdd(status, 0d, context.Owner, duration, strength: strength, giver: giver);
        }

        /// <summary>상태가 하는 일과 유지 시간을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>예: "축복 (받는 피해 -10%, 2초)", 버프면 "속도 +15% (1.5초)"</returns>
        public override string Describe(double scale)
        {
            if (amount <= 0d) return $"{StatusStyle.GetName(status)} ({StatusFactory.Get(status).Describe(duration)})";
            List<string> lines = new List<string>();
            foreach (StatModifier stat in StatusFactory.Get(status).Modifiers) lines.Add(EquipmentText.Line(new StatModifier(stat.Type, stat.ModType, stat.Value * amount * scale)));
            return $"{string.Join(", ", lines)} ({duration:0.#}초)";
        }
    }
}
