using System.Collections.Generic;
using Stats;

namespace WagonSystem
{
    // 판자를 뺀 모든 기물의 체력과, 포탑·막사가 아닌 기물(타워 포함)이 마차에 주는 스탯을 대상 스탯에 다시 건다
    public class WagonStatApplier
    {
        private readonly StatContainer target;
        private readonly object source = new object();   // 이 반영기가 거는 수정자의 출처
        private readonly List<EquipmentStat> buffer = new List<EquipmentStat>();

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
                if (part.Data.Kind != EWagonPartKind.Plank) target.AddModifier(EStatType.MaxHp, new StatModifier(part.MaxHp, EStatModType.Flat, source));
                CollectWagonStats(layout, part, buffer);
                foreach (EquipmentStat stat in buffer) target.AddModifier(stat.Type, new StatModifier(stat.Value, stat.ModType, source));
            }
        }

        /// <summary>기물이 마차에 주는 스탯을 모은다 (포탑·막사는 행동력만, 가시처럼 기물에 남는 것은 뺀다).</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="part">놓인 기물</param>
        /// <param name="result">담을 목록</param>
        public static void CollectWagonStats(WagonLayout layout, PlacedPart part, List<EquipmentStat> result)
        {
            EWagonPartKind kind = part.Data.Kind;
            bool tower = part.Data.IsTower;
            bool fights = !tower && kind is EWagonPartKind.Turret or EWagonPartKind.Barracks;
            List<EquipmentStat> extra = new List<EquipmentStat>();
            layout.GetReceivedBonuses(part, extra);
            part.Boosts.AppendTo(extra);
            extra.RemoveAll(stat => !IsEnergyStat(stat.Type) && (fights || tower || WagonLayout.IsPartStat(stat.Type)));
            layout.GetPieceStats(part, result);
            result.RemoveAll(stat => fights ? !IsEnergyStat(stat.Type) : WagonLayout.IsPartStat(stat.Type) && stat.Type != EStatType.MaxHp);
            result.AddRange(extra);
        }

        /// <summary>어느 기물이 받아도 마차에 쌓이는 행동력 스탯인지 확인한다.</summary>
        /// <param name="type">스탯</param>
        /// <returns>행동력 스탯인지</returns>
        private static bool IsEnergyStat(EStatType type)
        {
            return type == EStatType.MaxEnergy || type == EStatType.EnergyRegen;
        }
    }
}
