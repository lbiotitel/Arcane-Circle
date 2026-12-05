using System;
using System.Collections.Generic;
using UnityEngine;

namespace Stats
{
    // EStatType → Stat 딕셔너리, 외부는 이 클래스 메서드로만 스탯을 다룬다
    public class StatContainer : IDisposable
    {
        private readonly Dictionary<EStatType, Stat> stats = new Dictionary<EStatType, Stat>();

        // 등록된 스탯 값 변경 (type, old, new)
        public event Action<EStatType, float, float> OnStatChanged;

        public void AddStat(Stat stat)
        {
            stats.Add(stat.StatType, stat);
            stat.OnValueChanged += HandleStatChanged;
        }

        public float GetValue(EStatType type)
        {
            return stats.TryGetValue(type, out Stat stat) ? stat.Value : 0f;
        }

        public void AddModifier(EStatType type, StatModifier modifier)
        {
            if (TryGet(type, out ModifierStat stat))
            {
                stat.AddModifier(modifier);
            }
        }

        public bool RemoveModifier(EStatType type, StatModifier modifier)
        {
            return TryGet(type, out ModifierStat stat) && stat.RemoveModifier(modifier);
        }

        // 모든 스탯에서 source가 건 모디파이어 제거, 제거한 개수 반환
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

        public void Increase(EStatType type, float amount)
        {
            if (TryGet(type, out ResourceStat stat))
            {
                stat.Increase(amount);
            }
        }

        public void Decrease(EStatType type, float amount)
        {
            if (TryGet(type, out ResourceStat stat))
            {
                stat.Decrease(amount);
            }
        }

        public void Dispose()
        {
            foreach (Stat stat in stats.Values)
            {
                stat.OnValueChanged -= HandleStatChanged;
                stat.Dispose();
            }
            stats.Clear();
        }

        private bool TryGet<T>(EStatType type, out T result) where T : Stat
        {
            stats.TryGetValue(type, out Stat stat);
            result = stat as T;
            if (result == null)
            {
                Debug.LogWarning($"[StatContainer] {type} is not a registered {typeof(T).Name}.");
            }
            return result != null;
        }

        private void HandleStatChanged(Stat stat, float oldValue, float newValue)
        {
            OnStatChanged?.Invoke(stat.StatType, oldValue, newValue);
        }
    }
}
