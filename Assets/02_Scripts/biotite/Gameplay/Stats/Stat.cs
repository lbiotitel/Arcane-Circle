using System;

namespace Stats
{
    // 모든 스탯의 베이스, 값이 바뀔 때만 OnValueChanged(stat, old, new) 발생
    public abstract class Stat : IDisposable
    {
        public EStatType StatType { get; }
        public abstract double Value { get; }

        public event Action<Stat, double, double> OnValueChanged;

        /// <summary>스탯 종류를 지정해 생성한다.</summary>
        /// <param name="statType">이 스탯의 종류</param>
        protected Stat(EStatType statType)
        {
            StatType = statType;
        }

        /// <summary>값이 실제로 바뀌었을 때만 OnValueChanged를 발생시킨다.</summary>
        /// <param name="oldValue">변경 전 값</param>
        /// <param name="newValue">변경 후 값</param>
        protected void RaiseValueChanged(double oldValue, double newValue)
        {
            if (oldValue.Equals(newValue))
            {
                return;
            }
            OnValueChanged?.Invoke(this, oldValue, newValue);
        }

        /// <summary>다른 스탯에 건 이벤트 구독을 해제한다.</summary>
        public virtual void Dispose()
        {
        }
    }
}
