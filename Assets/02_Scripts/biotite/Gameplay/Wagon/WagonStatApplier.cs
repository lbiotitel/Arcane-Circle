using System.Collections.Generic;
using Stats;

namespace WagonSystem
{
    // 포탑·막사가 아닌 부품(성 포함)의 스탯과 그 부품이 받는 이웃 보너스·강화를 대상 스탯에 다시 건다
    public class WagonStatApplier
    {
        private readonly StatContainer target;
        private readonly object source = new object();   // 이 반영기가 거는 수정자의 출처
        private readonly List<EquipmentStat> buffer = new List<EquipmentStat>();

        /// <summary>수정자를 걸 스탯을 받는다.</summary>
        /// <param name="target">마차 스탯</param>
        public WagonStatApplier(StatContainer target)
        {
            this.target = target;
        }

        /// <summary>지난 수정자를 지우고 지금 조립·강화로 다시 건다 (건물은 전부, 성은 카드 스탯만, 포탑·막사는 건너뛴다).</summary>
        /// <param name="layout">마차 조립</param>
        /// <param name="upgrades">부품 강화</param>
        public void Apply(WagonLayout layout, PartUpgrades upgrades)
        {
            target.RemoveModifier(source);
            foreach (PlacedPart part in layout.Placed)
            {
                EWagonPartKind kind = part.Data.Kind;
                if (kind == EWagonPartKind.Turret || kind == EWagonPartKind.Barracks) continue;
                layout.GetCardStats(part, buffer);
                if (kind != EWagonPartKind.Castle)
                {
                    layout.AppendBoostStats(part, buffer);
                    layout.GetReceivedBonuses(part, buffer);
                    upgrades.AppendStats(part.Data, buffer);
                }
                foreach (EquipmentStat stat in buffer) target.AddModifier(stat.Type, new StatModifier(stat.Value, stat.ModType, source));
            }
        }
    }
}
