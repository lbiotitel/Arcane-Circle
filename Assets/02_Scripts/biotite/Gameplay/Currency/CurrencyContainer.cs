using System;
using System.Collections.Generic;

namespace Currencies
{
    // ECurrencyType → 보유량 딕셔너리, 외부는 이 클래스 메서드로만 재화를 다룬다
    public class CurrencyContainer
    {
        private readonly Dictionary<ECurrencyType, double> amounts = new Dictionary<ECurrencyType, double>();

        // 재화 보유량 변경 (type, old, new)
        public event Action<ECurrencyType, double, double> OnCurrencyChanged;

        /// <summary>None을 제외한 모든 재화를 0으로 등록한다.</summary>
        public CurrencyContainer()
        {
            foreach (ECurrencyType type in Enum.GetValues(typeof(ECurrencyType)))
            {
                if (type != ECurrencyType.None)
                {
                    amounts.Add(type, 0d);
                }
            }
        }

        /// <summary>재화 보유량을 반환한다.</summary>
        /// <param name="type">조회할 재화 종류</param>
        /// <returns>보유량, 등록되지 않은 종류면 0</returns>
        public double Get(ECurrencyType type)
        {
            return amounts.TryGetValue(type, out double amount) ? amount : 0d;
        }

        /// <summary>재화를 더한다. 0 이하·NaN·Infinity는 무시한다.</summary>
        /// <param name="type">더할 재화 종류</param>
        /// <param name="amount">더할 양</param>
        public void Add(ECurrencyType type, double amount)
        {
            if (!IsValidAmount(amount) || !amounts.TryGetValue(type, out double current))
            {
                return;
            }
            Set(type, current + amount);
        }

        /// <summary>잔액이 충분하면 차감한다.</summary>
        /// <param name="type">쓸 재화 종류</param>
        /// <param name="amount">쓸 양 (0보다 큰 유한한 값)</param>
        /// <returns>차감에 성공했는지</returns>
        public bool TrySpend(ECurrencyType type, double amount)
        {
            if (!IsValidAmount(amount) || !amounts.TryGetValue(type, out double current) || current < amount)
            {
                return false;
            }
            Set(type, current - amount);
            return true;
        }

        /// <summary>0보다 큰 유한한 값인지 검사한다.</summary>
        /// <param name="amount">검사할 양</param>
        /// <returns>유효한지</returns>
        private static bool IsValidAmount(double amount)
        {
            return amount > 0d && !double.IsInfinity(amount);
        }

        /// <summary>보유량을 설정하고 바뀌었으면 이벤트를 발생시킨다.</summary>
        /// <param name="type">재화 종류</param>
        /// <param name="value">새 보유량</param>
        private void Set(ECurrencyType type, double value)
        {
            double oldValue = amounts[type];
            if (oldValue.Equals(value))
            {
                return;
            }
            amounts[type] = value;
            OnCurrencyChanged?.Invoke(type, oldValue, value);
        }
    }
}
