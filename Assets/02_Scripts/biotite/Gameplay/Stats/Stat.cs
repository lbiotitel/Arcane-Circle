using System;

namespace Stats
{
    // 모든 스탯의 베이스, 값이 바뀔 때만 OnValueChanged(stat, old, new) 발생
    public abstract class Stat : IDisposable
    {
        public EStatType StatType { get; }
        public abstract float Value { get; }

        public event Action<Stat, float, float> OnValueChanged;

        protected Stat(EStatType statType)
        {
            StatType = statType;
        }

        protected void RaiseValueChanged(float oldValue, float newValue)
        {
            if (oldValue.Equals(newValue))
            {
                return;
            }
            OnValueChanged?.Invoke(this, oldValue, newValue);
        }

        // 다른 스탯에 건 이벤트 구독 해제
        public virtual void Dispose()
        {
        }
    }
}
