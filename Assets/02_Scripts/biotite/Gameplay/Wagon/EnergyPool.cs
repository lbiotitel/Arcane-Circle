using System;

namespace WagonSystem
{
    // 마차 하나의 행동력, 포탑이 쏠 때 쓰고 싸우는 동안 다시 찬다
    public class EnergyPool
    {
        public double Current { get; private set; }
        public double Max { get; private set; }
        public bool IsFull => Current >= Max;

        public event Action OnChanged;         // 지금 값이나 최대가 바뀜
        public event Action<double> OnSpent;   // 공격에 씀 (쓴 양)

        /// <summary>최대를 정하고 가득 채운다.</summary>
        /// <param name="max">최대 행동력</param>
        public void Refill(double max)
        {
            Max = Math.Max(0d, max);
            Current = Max;
            OnChanged?.Invoke();
        }

        /// <summary>최대만 바꾼다 (지금 값은 넘치지 않게 자른다).</summary>
        /// <param name="max">최대 행동력</param>
        public void SetMax(double max)
        {
            Max = Math.Max(0d, max);
            Current = Math.Min(Current, Max);
            OnChanged?.Invoke();
        }

        /// <summary>모자라지 않으면 쓴다.</summary>
        /// <param name="amount">쓸 양</param>
        /// <returns>썼는지</returns>
        public bool TrySpend(double amount)
        {
            if (Current < amount) return false;
            if (amount <= 0d) return true;
            Current -= amount;
            OnChanged?.Invoke();
            OnSpent?.Invoke(amount);
            return true;
        }

        /// <summary>최대까지 채운다.</summary>
        /// <param name="amount">채울 양</param>
        public void Gain(double amount)
        {
            if (amount <= 0d || IsFull) return;
            Current = Math.Min(Max, Current + amount);
            OnChanged?.Invoke();
        }

        /// <summary>남은 만큼만 없앤다 (쓴 것으로 세지 않는다).</summary>
        /// <param name="amount">없앨 양</param>
        /// <returns>실제로 없앤 양</returns>
        public double Drain(double amount)
        {
            double drained = Math.Min(Current, Math.Max(0d, amount));
            if (drained <= 0d) return 0d;
            Current -= drained;
            OnChanged?.Invoke();
            return drained;
        }
    }
}
