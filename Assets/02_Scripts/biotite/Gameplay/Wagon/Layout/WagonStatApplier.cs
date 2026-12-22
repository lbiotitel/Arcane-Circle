using System.Collections.Generic;
using Stats;

namespace WagonSystem
{
    // 판자를 뺀 모든 기물의 체력과, 포탑·막사가 아닌 기물(타워 포함)이 마차에 주는 스탯을 대상 스탯에 다시 건다
    public class WagonStatApplier
    {
        private readonly StatContainer target;
        private readonly object source = new object();   // 이 반영기가 거는 수정자의 출처
        private readonly List<StatModifier> buffer = new List<StatModifier>();     // 기물 하나가 마차에 주는 스탯
        private readonly List<StatModifier> received = new List<StatModifier>();   // 기물 하나가 패시브·강화로 받은 스탯

        /// <summary>스탯을 걸 대상을 받는다.</summary>
        /// <param name="target">마차 스탯</param>
        public WagonStatApplier(StatContainer target)
        {
            this.target = target;
        }

        /// <summary>걸어 둔 스탯을 모두 빼고 지금 조립대로 다시 건다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        public void Apply(WagonLayout layout)
        {
            target.RemoveModifier(source);
            foreach (PlacedPart part in layout.Placed)
            {
                if (!part.Data.IsPlank) target.AddModifier(new StatModifier(EStatType.MaxHp, EStatModType.Flat, layout.EffectBank.Of(part).MaxHp), source);
                CollectWagonStats(layout, part);
                foreach (StatModifier stat in buffer) target.AddModifier(stat, source);
            }
        }

        /// <summary>기물 자기 스탯과 패시브·강화로 받은 스탯 가운데 마차로 가는 것만 모은다 (어디로 갈지는 StatRoute가 정한다).</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="part">놓인 기물</param>
        private void CollectWagonStats(WagonLayout layout, PlacedPart part)
        {
            EffectAccount account = layout.EffectBank.Of(part);
            buffer.Clear();
            account.AppendOwnStats(buffer);
            buffer.RemoveAll(stat => !StatRoute.OwnStatReachesWagon(part.Data, stat.Type));
            received.Clear();
            layout.EffectBank.GetReceivedBonuses(layout.Board, part, received);
            account.PartBoosts.AppendTo(received);
            foreach (StatModifier stat in received) if (StatRoute.ReceivedStatReachesWagon(part.Data, stat.Type)) buffer.Add(stat);
        }
    }
}
