using System;
using System.Collections.Generic;

namespace Stats
{
    // EStatType → Stat 딕셔너리, 외부는 이 클래스 메서드로만 스탯을 다룬다
    public class StatContainer : IDisposable
    {
        private readonly Dictionary<EStatType, Stat> stats = new Dictionary<EStatType, Stat>();

        // 등록된 스탯 값 변경 (type, old, new)
        public event Action<EStatType, double, double> OnStatChanged;

        /// <summary>스탯을 등록하고 값 변경을 구독한다.</summary>
        /// <param name="stat">등록할 스탯 (종류당 하나)</param>
        public void AddStat(Stat stat)
        {
            stats.Add(stat.StatType, stat);
            stat.OnValueChanged += HandleStatChanged;
        }

        /// <summary>스탯의 현재 값을 반환한다.</summary>
        /// <param name="type">조회할 스탯 종류</param>
        /// <returns>스탯 값, 등록되지 않았으면 0</returns>
        public double GetValue(EStatType type)
        {
            return stats.TryGetValue(type, out Stat stat) ? stat.Value : 0d;
        }

        /// <summary>스탯이 등록되어 있는지 확인한다.</summary>
        /// <param name="type">확인할 스탯 종류</param>
        /// <returns>등록되어 있는지</returns>
        public bool Contains(EStatType type)
        {
            return stats.ContainsKey(type);
        }

        /// <summary>ModifierStat에 모디파이어를 추가한다.</summary>
        /// <param name="type">대상 스탯 종류</param>
        /// <param name="modifier">추가할 모디파이어</param>
        public void AddModifier(EStatType type, StatModifier modifier)
        {
            if (TryGet(type, out ModifierStat stat))
            {
                stat.AddModifier(modifier);
            }
        }

        /// <summary>ModifierStat에서 모디파이어 하나를 제거한다.</summary>
        /// <param name="type">대상 스탯 종류</param>
        /// <param name="modifier">제거할 모디파이어</param>
        /// <returns>제거했는지</returns>
        public bool RemoveModifier(EStatType type, StatModifier modifier)
        {
            return TryGet(type, out ModifierStat stat) && stat.RemoveModifier(modifier);
        }

        /// <summary>모든 스탯에서 source가 건 모디파이어를 제거한다.</summary>
        /// <param name="source">모디파이어를 건 주체</param>
        /// <returns>제거한 개수</returns>
        public int RemoveModifier(object source)
        {
            int removed = 0;
            foreach (Stat stat in stats.Values)
            {
                if (stat is ModifierStat modifierStat)
                {
                    removed += modifierStat.RemoveModifier(source);
                }
            }
            return removed;
        }

        /// <summary>ResourceStat의 현재값을 늘린다.</summary>
        /// <param name="type">대상 자원 스탯 종류</param>
        /// <param name="amount">늘릴 양</param>
        public void Increase(EStatType type, double amount)
        {
            if (TryGet(type, out ResourceStat stat))
            {
                stat.Increase(amount);
            }
        }

        /// <summary>ResourceStat의 현재값을 줄인다.</summary>
        /// <param name="type">대상 자원 스탯 종류</param>
        /// <param name="amount">줄일 양</param>
        public void Decrease(EStatType type, double amount)
        {
            if (TryGet(type, out ResourceStat stat))
            {
                stat.Decrease(amount);
            }
        }

        /// <summary>모든 스탯 구독을 해제하고 비운다.</summary>
        public void Dispose()
        {
            foreach (Stat stat in stats.Values)
            {
                stat.OnValueChanged -= HandleStatChanged;
                stat.Dispose();
            }
            stats.Clear();
        }

        /// <summary>등록된 스탯을 지정 타입으로 꺼낸다. 없거나 타입이 다르면 경고를 남긴다.</summary>
        /// <param name="type">조회할 스탯 종류</param>
        /// <param name="result">꺼낸 스탯</param>
        /// <returns>꺼냈는지</returns>
        private bool TryGet<T>(EStatType type, out T result) where T : Stat
        {
            stats.TryGetValue(type, out Stat stat);
            result = stat as T;
            if (result == null)
            {
                Logger.LogWarning($"[StatContainer] {type} is not a registered {typeof(T).Name}.");
            }
            return result != null;
        }

        /// <summary>스탯 값 변경을 OnStatChanged로 전달한다.</summary>
        /// <param name="stat">바뀐 스탯</param>
        /// <param name="oldValue">변경 전 값</param>
        /// <param name="newValue">변경 후 값</param>
        private void HandleStatChanged(Stat stat, double oldValue, double newValue)
        {
            OnStatChanged?.Invoke(stat.StatType, oldValue, newValue);
        }
    }
}
