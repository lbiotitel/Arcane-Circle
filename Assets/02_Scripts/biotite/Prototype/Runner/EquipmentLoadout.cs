using System.Collections.Generic;
using Stats;

namespace Prototype.Runner
{
    // 장비 5칸을 들고 끼운 장비의 스탯 수정자를 플레이어 스탯에 건다
    public class EquipmentLoadout
    {
        private readonly StatContainer stats;
        private readonly Dictionary<EEquipSlot, EquipmentData> equipped = new Dictionary<EEquipSlot, EquipmentData>();

        /// <summary>수정자를 걸 스탯을 받아 만든다.</summary>
        /// <param name="stats">플레이어 스탯</param>
        public EquipmentLoadout(StatContainer stats)
        {
            this.stats = stats;
        }

        /// <summary>칸에 끼운 장비를 돌려준다.</summary>
        /// <param name="slot">장비 칸</param>
        /// <returns>끼운 장비, 비었으면 null</returns>
        public EquipmentData Get(EEquipSlot slot)
        {
            return equipped.TryGetValue(slot, out EquipmentData data) ? data : null;
        }

        /// <summary>같은 칸의 이전 장비 수정자를 빼고 새 장비 수정자를 건다.</summary>
        /// <param name="data">끼울 장비</param>
        /// <returns>그 칸에 있던 이전 장비, 없으면 null</returns>
        public EquipmentData Equip(EquipmentData data)
        {
            EquipmentData old = Get(data.Slot);
            if (old != null) stats.RemoveModifier(old);
            foreach (EquipmentStat stat in data.Stats) stats.AddModifier(stat.Type, new StatModifier(stat.Value, stat.ModType, data));
            equipped[data.Slot] = data;
            return old;
        }

        /// <summary>모든 장비를 벗기고 수정자를 뺀다.</summary>
        public void Clear()
        {
            foreach (EquipmentData data in equipped.Values) stats.RemoveModifier(data);
            equipped.Clear();
        }
    }
}
