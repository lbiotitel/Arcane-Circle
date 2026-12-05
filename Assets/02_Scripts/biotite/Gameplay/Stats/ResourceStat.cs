using System;
using UnityEngine;

namespace Stats
{
    // 증감하는 자원 스탯, 최대값 스탯이 바뀌면 현재값을 맞춘다 (늘면 같이 늘고, 줄면 clamp)
    public class ResourceStat : Stat
    {
        private readonly Stat maxStat;
        private float current;

        public override float Value => current;

        public ResourceStat(EStatType statType, Stat maxStat)
            : base(statType)
        {
            this.maxStat = maxStat ?? throw new ArgumentNullException(nameof(maxStat));
            current = Mathf.Max(0f, maxStat.Value);
            this.maxStat.OnValueChanged += HandleMaxChanged;
        }

        public void Increase(float amount)
        {
            SetCurrent(current + amount);
        }

        public void Decrease(float amount)
        {
            SetCurrent(current - amount);
        }

        public override void Dispose()
        {
            maxStat.OnValueChanged -= HandleMaxChanged;
        }

        private void HandleMaxChanged(Stat stat, float oldMax, float newMax)
        {
            float delta = newMax - oldMax;
            SetCurrent(delta > 0f ? current + delta : current);
        }

        private void SetCurrent(float value)
        {
            float oldValue = current;
            current = Mathf.Clamp(value, 0f, Mathf.Max(0f, maxStat.Value));
            RaiseValueChanged(oldValue, current);
        }
    }
}
