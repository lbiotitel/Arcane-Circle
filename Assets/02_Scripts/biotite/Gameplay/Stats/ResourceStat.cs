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

        /// <summary>최대값 스탯에 연결된 자원 스탯을 생성한다. 현재값은 최대값으로 시작한다.</summary>
        /// <param name="statType">이 스탯의 종류</param>
        /// <param name="maxStat">최대값을 정하는 스탯</param>
        public ResourceStat(EStatType statType, Stat maxStat)
            : base(statType)
        {
            this.maxStat = maxStat ?? throw new ArgumentNullException(nameof(maxStat));
            current = Mathf.Max(0f, maxStat.Value);
            this.maxStat.OnValueChanged += HandleMaxChanged;
        }

        /// <summary>현재값을 늘린다 (최대값에서 clamp).</summary>
        /// <param name="amount">늘릴 양</param>
        public void Increase(float amount)
        {
            SetCurrent(current + amount);
        }

        /// <summary>현재값을 줄인다 (0에서 clamp).</summary>
        /// <param name="amount">줄일 양</param>
        public void Decrease(float amount)
        {
            SetCurrent(current - amount);
        }

        /// <summary>최대값 스탯 구독을 해제한다.</summary>
        public override void Dispose()
        {
            maxStat.OnValueChanged -= HandleMaxChanged;
        }

        /// <summary>최대값이 늘면 그만큼 현재값도 늘리고, 줄면 clamp한다.</summary>
        /// <param name="stat">바뀐 최대값 스탯</param>
        /// <param name="oldMax">변경 전 최대값</param>
        /// <param name="newMax">변경 후 최대값</param>
        private void HandleMaxChanged(Stat stat, float oldMax, float newMax)
        {
            float delta = newMax - oldMax;
            SetCurrent(delta > 0f ? current + delta : current);
        }

        /// <summary>현재값을 0~최대값으로 clamp해 설정하고 변경을 알린다.</summary>
        /// <param name="value">설정할 값</param>
        private void SetCurrent(float value)
        {
            float oldValue = current;
            current = Mathf.Clamp(value, 0f, Mathf.Max(0f, maxStat.Value));
            RaiseValueChanged(oldValue, current);
        }
    }
}
