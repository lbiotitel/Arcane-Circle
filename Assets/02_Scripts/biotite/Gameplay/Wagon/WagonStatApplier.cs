using System.Collections.Generic;
using Stats;

namespace WagonSystem
{
    // 판자를 뺀 모든 부품의 체력과, 포탑·막사가 아닌 부품(성 포함)의 스탯과 그 부품이 받는 이웃 보너스를 대상 스탯에 다시 건다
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

        /// <summary>지난 수정자를 지우고 지금 조립으로 부품 체력과 스탯을 다시 건다 (스탯은 건물은 전부, 성은 카드 스탯만, 포탑·막사는 건너뛴다).</summary>
        /// <param name="layout">마차 조립</param>
        public void Apply(WagonLayout layout)
        {
            target.RemoveModifier(source);
            foreach (PlacedPart part in layout.Placed)
            {
                if (part.Data.Kind != EWagonPartKind.Plank) target.AddModifier(EStatType.MaxHp, new StatModifier(part.MaxHp, EStatModType.Flat, source));
                CollectWagonStats(layout, part, buffer);
                foreach (EquipmentStat stat in buffer) target.AddModifier(stat.Type, new StatModifier(stat.Value, stat.ModType, source));
            }
        }

        /// <summary>부품 하나가 마차에 주는 스탯을 모은다 (건물은 전부, 성은 카드 스탯만, 포탑·막사는 없음).</summary>
        /// <param name="layout">마차 조립</param>
        /// <param name="part">놓인 부품</param>
        /// <param name="result">스탯을 담을 목록 (비우고 채운다)</param>
        public static void CollectWagonStats(WagonLayout layout, PlacedPart part, List<EquipmentStat> result)
        {
            result.Clear();
            EWagonPartKind kind = part.Data.Kind;
            if (kind == EWagonPartKind.Turret || kind == EWagonPartKind.Barracks) return;
            layout.GetCardStats(part, result);
            if (kind == EWagonPartKind.Castle) return;
            layout.AppendBoostStats(part, result);
            layout.GetReceivedBonuses(part, result);
        }
    }
}
