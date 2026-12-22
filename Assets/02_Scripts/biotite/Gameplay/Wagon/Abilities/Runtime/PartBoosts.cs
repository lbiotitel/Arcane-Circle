using System;
using System.Collections.Generic;
using Stats;

namespace WagonSystem
{
    // 기물이나 마차 하나에 능력으로 쌓인 강화: 판이 끝날 때까지 남는 것과 이번 대결에만 쓰는 것 (바뀌면 알려서 스탯을 다시 걸게 한다)
    public class PartBoosts
    {
        // 이번 대결에만 쓰는 강화 하나
        private class DuelBoost
        {
            public StatModifier Stat;
            public float Remaining;   // 남은 시간 (초), 대결이 끝날 때까지면 무한
            public object Source;     // 건 효과, 최대치를 셀 때 쓴다
        }

        private readonly List<StatModifier> run = new List<StatModifier>();
        private readonly List<DuelBoost> duel = new List<DuelBoost>();

        public IReadOnlyList<StatModifier> Run => run;
        public event Action OnChanged;   // 강화가 붙거나 끝남 (대결 끝 정리는 알리지 않는다)

        /// <summary>판이 끝날 때까지 남는 강화를 쌓는다.</summary>
        /// <param name="stat">쌓을 스탯</param>
        public void AddRun(StatModifier stat)
        {
            int index = run.FindIndex(other => other.Type == stat.Type && other.ModType == stat.ModType);
            if (index < 0) run.Add(stat);
            else run[index] = new StatModifier(stat.Type, stat.ModType, run[index].Value + stat.Value);
            OnChanged?.Invoke();
        }

        /// <summary>이번 대결에만 쓰는 강화를 건다.</summary>
        /// <param name="stat">걸 스탯</param>
        /// <param name="duration">유지 시간 (초), 0이면 대결이 끝날 때까지</param>
        /// <param name="source">건 효과</param>
        /// <param name="max">같은 효과로 쌓을 수 있는 최대, 0이면 제한 없음</param>
        public void AddDuel(StatModifier stat, float duration, object source = null, double max = 0d)
        {
            if (max > 0d) stat = new StatModifier(stat.Type, stat.ModType, Math.Min(stat.Value, max - SumOf(source)));
            if (stat.Value == 0d) return;
            DuelBoost same = duration > 0f ? null : duel.Find(other => other.Source == source && other.Stat.Type == stat.Type && other.Stat.ModType == stat.ModType && float.IsPositiveInfinity(other.Remaining));
            if (same != null) same.Stat = new StatModifier(stat.Type, stat.ModType, same.Stat.Value + stat.Value);
            else duel.Add(new DuelBoost { Stat = stat, Remaining = duration > 0f ? duration : float.PositiveInfinity, Source = source });
            OnChanged?.Invoke();
        }

        /// <summary>시간이 정해진 강화를 줄이고 끝난 것을 빼며, 끝난 것이 있으면 알린다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            foreach (DuelBoost boost in duel) boost.Remaining -= deltaTime;
            if (duel.RemoveAll(boost => boost.Remaining <= 0f) > 0) OnChanged?.Invoke();
        }

        /// <summary>이번 대결에만 쓰는 강화를 모두 뺀다.</summary>
        public void ClearDuel()
        {
            duel.Clear();
        }

        /// <summary>지금 걸린 강화를 모두 덧붙인다.</summary>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendTo(List<StatModifier> result)
        {
            result.AddRange(run);
            foreach (DuelBoost boost in duel) result.Add(boost.Stat);
        }

        /// <summary>같은 효과가 지금까지 쌓은 값을 구한다.</summary>
        /// <param name="source">건 효과</param>
        /// <returns>합</returns>
        private double SumOf(object source)
        {
            double sum = 0d;
            foreach (DuelBoost boost in duel) if (boost.Source == source) sum += boost.Stat.Value;
            return sum;
        }
    }
}
