using System;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 부서진 적 기물에 쌓여 있던 독을 그 주변 8칸 적 기물에 모두 옮긴다
    [Serializable]
    public class SpreadPoisonEffect : AbilityEffect
    {
        [SerializeField, Min(0f)] private double damageMultiplier = 0.1d;   // 독 1겹의 초당 피해, 마차 공격력에 곱할 배율

        /// <summary>부서진 적 기물의 독을 주변 적 기물에 쌓는다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            PartBody broken = context.Source != null ? context.Rival.FindBody(context.Source) : null;
            int stacks = broken != null ? broken.Status.ClearedStacks(EStatus.Poison) : 0;
            if (stacks <= 0) return;
            StatContainer stats = context.Wagon.WagonEntity.Stats;
            double damage = stats.GetValue(EStatType.Attack) * stats.GetValue(EStatType.Damage) * damageMultiplier * context.Scale;
            EDuelSide side = context.Runner.SideOf(context.Team);
            foreach (PartBody body in context.Rival.Bodies)
            {
                if (body == broken || body.Part.Duel.IsBroken || !WagonLayout.IsInArea(context.Source, body.Part, ENeighborArea.Around)) continue;
                body.Status.TryAdd(EStatus.Poison, damage, context.Owner, stacks: stacks);
                context.Events.Raise(new DuelEvent(ETrigger.StatusApplied, side, context.Owner, body.Position, body, 1d, EStatus.Poison));
            }
        }

        /// <summary>옮기는 독을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "걸려 있던 독을 주변 8칸 기물에 모두 옮김";
        }
    }
}
