using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WagonSystem
{
    // 맞은 대상이나 적 기물에게 상태이상을 건다
    [Serializable]
    public class StatusEffect : AbilityEffect
    {
        [SerializeField] private EStatus status;
        [SerializeField] private EStatusPlace place;
        [SerializeField, Min(0f)] private double burnMultiplier = 0.5d;   // 화상 초당 피해, 마차 공격력에 곱할 배율

        public string Name => StatusStyle.GetName(status);
        public bool HitsTarget => place == EStatusPlace.Target;   // 사건의 대상 하나에게 거는지

        /// <summary>남아 있는 대상에게 상태이상을 걸고 알린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            StatContainer stats = context.Wagon.WagonEntity.Stats;
            double damage = stats.GetValue(EStatType.Attack) * stats.GetValue(EStatType.Damage) * burnMultiplier * context.Scale;
            foreach (IStatusTarget target in CollectTargets(context))
            {
                IStatusTarget taker = Redirect(context.Rival, target);
                if (taker as Object == null || !taker.IsTargetable || !taker.Status.TryAdd(status, damage, context.Owner)) continue;
                context.Runner.Raise(new DuelEvent(ETrigger.StatusApplied, context.Runner.SideOf(context.Team), context.Owner, taker.Position, taker, 1d, status));
            }
        }

        /// <summary>걸 대상을 모은다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>대상 목록</returns>
        private List<IStatusTarget> CollectTargets(AbilityContext context)
        {
            List<IStatusTarget> targets = new List<IStatusTarget>();
            if (place == EStatusPlace.Target) targets.Add(context.Target);
            else if (place == EStatusPlace.EnemyFront) targets.AddRange(context.Hostile.WagonEntity.GetFrontRow());
            else foreach (RunnerPart body in context.Rival.Bodies) if (body.Turret != null) targets.Add(body);
            return targets;
        }

        /// <summary>상태이상을 대신 받아 줄 기물이 있으면 그 기물로 바꾼다.</summary>
        /// <param name="team">걸릴 쪽</param>
        /// <param name="target">걸 대상</param>
        /// <returns>실제로 걸릴 대상</returns>
        private static IStatusTarget Redirect(DuelTeam team, IStatusTarget target)
        {
            if (!(target is RunnerPart body)) return target;
            PlacedPart proxy = body.Part.Traits.FindGiver(ETrait.StatusProxy, body.Part);
            return proxy != null ? team.FindBody(proxy) : target;
        }

        /// <summary>효과를 문구로 쓴다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"{Short()} ({Detail(scale)})";
        }

        /// <summary>누구에게 무엇을 거는지만 쓴다.</summary>
        /// <returns>예: "적 앞줄에 화상을 건다"</returns>
        public string Short()
        {
            string where = place switch
            {
                EStatusPlace.EnemyFront => "적 앞줄에 ",
                EStatusPlace.EnemyTurrets => "모든 적 포탑에 ",
                _ => string.Empty,
            };
            return $"{where}{AbilityText.WithParticle(Name, "을", "를")} 건다";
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
                EStatus.Seal => $"능력을 {StatusHolder.GetDuration(status):0}초 동안 못 씀",
                EStatus.Blind => $"공격이 {StatusHolder.GetDuration(status):0}초 동안 빗나감",
                _ => $"{StatusHolder.GetDuration(status):0}초",
            };
        }
    }
}
