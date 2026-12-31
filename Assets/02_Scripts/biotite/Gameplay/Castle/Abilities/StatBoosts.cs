using System;
using System.Collections.Generic;
using Stats;

namespace CastleSystem
{
    // 기물·병사·성 하나에 능력으로 쌓인 스탯 강화: 게임이 끝날 때까지 남는 것과 이번 대결에만 쓰는 것 (바뀌면 알려서 스탯을 다시 걸게 한다)
    public class StatBoosts
    {
        // 이번 대결에만 쓰는 강화 하나
        private class DuelBoost
        {
            public StatModifier Stat;
            public float Remaining;   // 남은 시간 (초), 대결이 끝날 때까지면 무한
            public object Source;     // 건 효과, 최대치를 셀 때 쓴다
            public EStatReceiver Receiver;   // 막사가 받았을 때 막사와 병사 중 누가 쓰는지
        }

        private readonly List<StatModifier> runBoosts = new List<StatModifier>();
        private readonly List<DuelBoost> duelBoosts = new List<DuelBoost>();

        public IReadOnlyList<StatModifier> RunBoosts => runBoosts;
        public event Action OnChanged;   // 강화가 붙거나 끝남 (대결 끝 정리는 알리지 않는다)

        /// <summary>게임이 끝날 때까지 남는 강화를 쌓는다.</summary>
        /// <param name="stat">쌓을 스탯</param>
        public void AddRunBoost(StatModifier stat)
        {
            int index = runBoosts.FindIndex(other => other.Type == stat.Type && other.ModType == stat.ModType);
            if (index < 0) runBoosts.Add(stat);
            else runBoosts[index] = new StatModifier(stat.Type, stat.ModType, runBoosts[index].Value + stat.Value);
            OnChanged?.Invoke();
        }

        /// <summary>이번 대결에만 쓰는 강화를 건다.</summary>
        /// <param name="stat">걸 스탯</param>
        /// <param name="duration">유지 시간 (초), 0이면 대결이 끝날 때까지</param>
        /// <param name="source">건 효과</param>
        /// <param name="max">같은 효과로 쌓을 수 있는 최대, 0이면 제한 없음</param>
        /// <param name="receiver">막사가 받았을 때 막사와 병사 중 누가 쓰는지</param>
        public void AddDuelBoost(StatModifier stat, float duration, object source = null, double max = 0d, EStatReceiver receiver = EStatReceiver.Piece)
        {
            if (max > 0d) stat = new StatModifier(stat.Type, stat.ModType, Math.Min(stat.Value, max - SumOf(source)));
            if (stat.Value == 0d) return;
            DuelBoost same = duration > 0f ? null : duelBoosts.Find(other => other.Source == source && other.Stat.Type == stat.Type && other.Stat.ModType == stat.ModType && float.IsPositiveInfinity(other.Remaining));
            if (same != null) same.Stat = new StatModifier(stat.Type, stat.ModType, same.Stat.Value + stat.Value);
            else duelBoosts.Add(new DuelBoost { Stat = stat, Remaining = duration > 0f ? duration : float.PositiveInfinity, Source = source, Receiver = receiver });
            OnChanged?.Invoke();
        }

        /// <summary>시간이 정해진 강화를 줄이고 끝난 것을 빼며, 끝난 것이 있으면 알린다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            foreach (DuelBoost boost in duelBoosts) boost.Remaining -= deltaTime;
            if (duelBoosts.RemoveAll(boost => boost.Remaining <= 0f) > 0) OnChanged?.Invoke();
        }

        /// <summary>이번 대결에만 쓰는 강화를 모두 뺀다.</summary>
        public void ClearDuelBoosts()
        {
            duelBoosts.Clear();
        }

        /// <summary>지금 걸린 강화를 모두 덧붙인다.</summary>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendTo(List<StatModifier> result)
        {
            result.AddRange(runBoosts);
            foreach (DuelBoost boost in duelBoosts) result.Add(boost.Stat);
        }

        /// <summary>기물 몸이 쓰는 강화만 덧붙인다 (병사만 받는 것은 뺀다).</summary>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendPieceTo(List<StatModifier> result)
        {
            result.AddRange(runBoosts);
            foreach (DuelBoost boost in duelBoosts) if (boost.Receiver != EStatReceiver.Unit) result.Add(boost.Stat);
        }

        /// <summary>막사의 병사가 쓰는 강화만 덧붙인다 (기물이 받은 것 중 건물 몸에만 쓰는 것은 뺀다).</summary>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendUnitTo(List<StatModifier> result)
        {
            foreach (StatModifier boost in runBoosts) if (StatRoute.BoostReachesUnit(boost.Type)) result.Add(boost);
            foreach (DuelBoost boost in duelBoosts) if (boost.Receiver != EStatReceiver.Piece || StatRoute.BoostReachesUnit(boost.Stat.Type)) result.Add(boost.Stat);
        }

        /// <summary>같은 효과가 지금까지 쌓은 값을 구한다.</summary>
        /// <param name="source">건 효과</param>
        /// <returns>합</returns>
        private double SumOf(object source)
        {
            double sum = 0d;
            foreach (DuelBoost boost in duelBoosts) if (boost.Source == source) sum += boost.Stat.Value;
            return sum;
        }
    }
}
