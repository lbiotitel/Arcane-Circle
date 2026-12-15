using System;
using Stats;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WagonSystem
{
    // 맞은 대상에게 상태이상을 건다 (명중 사건에만 쓴다)
    [Serializable]
    public class StatusEffect : AbilityEffect
    {
        [SerializeField] private EStatus status;
        [SerializeField, Min(0f)] private double burnMultiplier = 0.5d;   // 화상 초당 피해, 마차 공격력에 곱할 배율

        public string Name => StatusStyle.GetName(status);

        /// <summary>맞은 대상이 남아 있으면 상태이상을 걸고 마차에 알린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            if (context.Target as Object == null || !context.Target.IsTargetable) return;
            StatContainer stats = context.Wagon.WagonEntity.Stats;
            double damage = stats.GetValue(EStatType.Attack) * stats.GetValue(EStatType.Damage) * burnMultiplier * context.Scale;
            if (context.Target.Status.TryAdd(status, damage, context.Owner)) context.Wagon.NotifyStatusApplied(context.Owner, context.Target.Position);
        }

        /// <summary>효과를 문구로 쓴다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"{Name} ({Detail(scale)})";
        }

        /// <summary>상태이상이 하는 일을 수치와 함께 쓴다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>예: "초당 피해 40%"</returns>
        public string Detail(double scale)
        {
            return status switch
            {
                EStatus.Burn => $"초당 피해 {burnMultiplier * scale * 100d:0}%",
                EStatus.Slow => "속도 -30%",
                EStatus.Corrode => "받는 피해 +20%",
                _ => $"{StatusHolder.GetDuration(status):0}초",
            };
        }
    }
}
