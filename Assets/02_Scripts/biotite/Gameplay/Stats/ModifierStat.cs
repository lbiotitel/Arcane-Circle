using System;
using System.Collections.Generic;
using UnityEngine;

namespace Stats
{
    // clamp((Base + ΣFlat) × (1 + ΣPercentAdd) × Π(1 + PercentMult)), parent 모디파이어도 합산
    public class ModifierStat : Stat
    {
        private readonly float baseValue;
        private readonly float minValue;
        private readonly float maxValue;
        private readonly ModifierStat parent;
        private readonly List<StatModifier> modifiers = new List<StatModifier>();
        private float cachedValue;

        public override float Value => cachedValue;

        public ModifierStat(EStatType statType, float baseValue,
            float min = float.MinValue, float max = float.MaxValue, ModifierStat parent = null)
            : base(statType)
        {
            if (min > max)
            {
                throw new ArgumentException($"{statType}: min({min}) > max({max})");
            }

            this.baseValue = baseValue;
            minValue = min;
            maxValue = max;
            this.parent = parent;

            if (this.parent != null)
            {
                this.parent.OnValueChanged += HandleParentChanged;
            }
            cachedValue = Calculate();
        }

        public void AddModifier(StatModifier modifier)
        {
            modifiers.Add(modifier);
            Refresh();
        }

        public bool RemoveModifier(StatModifier modifier)
        {
            if (!modifiers.Remove(modifier))
            {
                return false;
            }
            Refresh();
            return true;
        }

        // source가 건 모디파이어 전부 제거, 제거한 개수 반환
        public int RemoveModifier(object source)
        {
            int removed = modifiers.RemoveAll(m => m.Source != null && m.Source == source);
            if (removed > 0)
            {
                Refresh();
            }
            return removed;
        }

        public override void Dispose()
        {
            if (parent != null)
            {
                parent.OnValueChanged -= HandleParentChanged;
            }
        }

        private void HandleParentChanged(Stat stat, float oldValue, float newValue)
        {
            Refresh();
        }

        private void Refresh()
        {
            float oldValue = cachedValue;
            cachedValue = Calculate();
            RaiseValueChanged(oldValue, cachedValue);
        }

        private float Calculate()
        {
            float flat = 0f;
            float percentAdd = 0f;
            float percentMult = 1f;

            Accumulate(modifiers, ref flat, ref percentAdd, ref percentMult);
            if (parent != null)
            {
                Accumulate(parent.modifiers, ref flat, ref percentAdd, ref percentMult);
            }

            float result = (baseValue + flat) * (1f + percentAdd) * percentMult;
            return Mathf.Clamp(result, minValue, maxValue);
        }

        private static void Accumulate(List<StatModifier> source, ref float flat, ref float percentAdd, ref float percentMult)
        {
            foreach (StatModifier modifier in source)
            {
                switch (modifier.ModType)
                {
                    case EStatModType.Flat:
                        flat += modifier.Value;
                        break;
                    case EStatModType.PercentAdd:
                        percentAdd += modifier.Value;
                        break;
                    case EStatModType.PercentMult:
                        percentMult *= 1f + modifier.Value;
                        break;
                }
            }
        }
    }
}
