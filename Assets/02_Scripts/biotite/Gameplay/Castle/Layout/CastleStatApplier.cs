using System.Collections.Generic;
using Stats;

namespace CastleSystem
{
    // 판자를 뺀 모든 기물의 체력과, 포탑·막사가 아닌 기물(타워 포함)이 성에 주는 스탯을 대상 스탯에 다시 건다
    public class CastleStatApplier
    {
        private readonly StatContainer target;
        private readonly object source = new object();   // 이 반영기가 거는 수정자의 출처
        private readonly List<StatModifier> buffer = new List<StatModifier>();     // 기물 하나가 성에 주는 스탯
        private readonly List<StatModifier> received = new List<StatModifier>();   // 기물 하나가 패시브·강화로 받은 스탯

        /// <summary>스탯을 걸 대상을 받는다.</summary>
        /// <param name="target">성 스탯</param>
        public CastleStatApplier(StatContainer target)
        {
            this.target = target;
        }

        /// <summary>걸어 둔 스탯을 모두 빼고 지금 조립대로 다시 건다.</summary>
        /// <param name="layout">성 조립 모델</param>
        public void Apply(CastleLayout layout)
        {
            target.RemoveModifier(source);
            foreach (PlacedPart part in layout.Placed)
            {
                if (!part.Data.IsPlank) target.AddModifier(new StatModifier(EStatType.MaxHp, EStatModType.Flat, layout.EffectBank.Of(part).MaxHp), source);
                CollectCastleStats(layout, part);
                foreach (StatModifier stat in buffer) target.AddModifier(stat, source);
            }
        }

        /// <summary>기물 자기 스탯과 패시브·강화로 받은 스탯 가운데 성으로 가는 것만 모은다 (어디로 갈지는 StatRoute가 정한다).</summary>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="part">놓인 기물</param>
        private void CollectCastleStats(CastleLayout layout, PlacedPart part)
        {
            EffectAccount account = layout.EffectBank.Of(part);
            buffer.Clear();
            account.AppendOwnStats(buffer);
            buffer.RemoveAll(stat => !StatRoute.OwnStatReachesCastle(part.Data, stat.Type));
            received.Clear();
            account.AppendPieceStats(received);
            foreach (StatModifier stat in received) if (StatRoute.ReceivedStatReachesCastle(part.Data, stat.Type)) buffer.Add(stat);
        }
    }
}
