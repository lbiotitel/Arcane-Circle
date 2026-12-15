using System.Collections.Generic;

namespace WagonSystem
{
    // 부품 하나에 능력으로 쌓인 강화: 판이 끝날 때까지 남는 것과 이번 대결에만 쓰는 것
    public class PartBoosts
    {
        private readonly List<EquipmentStat> run = new List<EquipmentStat>();
        private readonly List<EquipmentStat> duel = new List<EquipmentStat>();
        private readonly List<(EquipmentStat stat, float remaining)> timed = new List<(EquipmentStat stat, float remaining)>();

        public IReadOnlyList<EquipmentStat> Run => run;

        /// <summary>판이 끝날 때까지 남는 강화를 쌓는다.</summary>
        /// <param name="stat">쌓을 스탯</param>
        public void AddRun(EquipmentStat stat)
        {
            Merge(run, stat);
        }

        /// <summary>이번 대결에만 쓰는 강화를 건다.</summary>
        /// <param name="stat">걸 스탯</param>
        /// <param name="duration">유지 시간 (초), 0이면 대결이 끝날 때까지</param>
        public void AddDuel(EquipmentStat stat, float duration)
        {
            if (duration > 0f) timed.Add((stat, duration));
            else Merge(duel, stat);
        }

        /// <summary>시간이 정해진 강화를 줄이고 끝난 것을 뺀다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        /// <returns>끝난 강화가 있는지</returns>
        public bool Tick(float deltaTime)
        {
            bool expired = false;
            for (int i = timed.Count - 1; i >= 0; i--)
            {
                timed[i] = (timed[i].stat, timed[i].remaining - deltaTime);
                if (timed[i].remaining > 0f) continue;
                timed.RemoveAt(i);
                expired = true;
            }
            return expired;
        }

        /// <summary>이번 대결에만 쓰는 강화를 모두 뺀다.</summary>
        public void ClearDuel()
        {
            duel.Clear();
            timed.Clear();
        }

        /// <summary>지금 걸린 강화를 모두 덧붙인다.</summary>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendTo(List<EquipmentStat> result)
        {
            result.AddRange(run);
            result.AddRange(duel);
            foreach ((EquipmentStat stat, float _) in timed) result.Add(stat);
        }

        /// <summary>같은 스탯이 있으면 값을 더하고 없으면 새로 넣는다.</summary>
        /// <param name="list">쌓을 목록</param>
        /// <param name="stat">쌓을 스탯</param>
        private static void Merge(List<EquipmentStat> list, EquipmentStat stat)
        {
            int index = list.FindIndex(other => other.Type == stat.Type && other.ModType == stat.ModType);
            if (index < 0) list.Add(stat);
            else list[index] = new EquipmentStat(stat.Type, stat.ModType, list[index].Value + stat.Value);
        }
    }
}
