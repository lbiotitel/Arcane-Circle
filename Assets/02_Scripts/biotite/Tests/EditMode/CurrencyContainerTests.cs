using System.Collections.Generic;
using NUnit.Framework;

namespace Currencies.Tests
{
    // CurrencyContainer 증감·이벤트 규칙 검증
    public class CurrencyContainerTests
    {
        private CurrencyContainer container;
        private List<(ECurrencyType type, double oldValue, double newValue)> events;

        [SetUp]
        public void SetUp()
        {
            container = new CurrencyContainer();
            events = new List<(ECurrencyType, double, double)>();
            container.OnCurrencyChanged += (type, oldValue, newValue) => events.Add((type, oldValue, newValue));
        }

        // 새로 만든 컨테이너는 모든 재화가 0이다
        [Test]
        public void New_AllCurrenciesAreZero()
        {
            Assert.AreEqual(0d, container.Get(ECurrencyType.Essence));
            Assert.AreEqual(0d, container.Get(ECurrencyType.Gold));
        }

        // None 타입을 조회하면 0을 반환한다
        [Test]
        public void Get_None_ReturnsZero()
        {
            Assert.AreEqual(0d, container.Get(ECurrencyType.None));
        }

        // 양수를 더하면 보유량이 늘어난다
        [Test]
        public void Add_Positive_IncreasesAmount()
        {
            container.Add(ECurrencyType.Gold, 100d);
            container.Add(ECurrencyType.Gold, 50.5d);

            Assert.AreEqual(150.5d, container.Get(ECurrencyType.Gold));
        }

        // 0이나 음수를 더하면 무시하고 이벤트도 없다
        [TestCase(0d)]
        [TestCase(-10d)]
        public void Add_ZeroOrNegative_IsIgnored(double amount)
        {
            container.Add(ECurrencyType.Gold, amount);

            Assert.AreEqual(0d, container.Get(ECurrencyType.Gold));
            Assert.IsEmpty(events);
        }

        // NaN이나 Infinity를 더하면 무시하고 이벤트도 없다
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void Add_NaNOrInfinity_IsIgnored(double amount)
        {
            container.Add(ECurrencyType.Gold, 10d);
            events.Clear();

            container.Add(ECurrencyType.Gold, amount);

            Assert.AreEqual(10d, container.Get(ECurrencyType.Gold));
            Assert.IsEmpty(events);
        }

        // 값이 바뀌면 (type, old, new)로 이벤트가 발생한다
        [Test]
        public void Add_RaisesChangedEventWithOldAndNew()
        {
            container.Add(ECurrencyType.Essence, 30d);
            container.Add(ECurrencyType.Essence, 20d);

            Assert.AreEqual(2, events.Count);
            Assert.AreEqual((ECurrencyType.Essence, 0d, 30d), events[0]);
            Assert.AreEqual((ECurrencyType.Essence, 30d, 50d), events[1]);
        }

        // 잔액이 충분하면 true를 반환하고 차감한다
        [Test]
        public void TrySpend_Enough_ReturnsTrueAndDeducts()
        {
            container.Add(ECurrencyType.Gold, 100d);
            events.Clear();

            bool result = container.TrySpend(ECurrencyType.Gold, 30d);

            Assert.IsTrue(result);
            Assert.AreEqual(70d, container.Get(ECurrencyType.Gold));
            Assert.AreEqual(1, events.Count);
            Assert.AreEqual((ECurrencyType.Gold, 100d, 70d), events[0]);
        }

        // 잔액이 부족하면 false를 반환하고 잔액과 이벤트는 그대로다
        [Test]
        public void TrySpend_NotEnough_ReturnsFalseAndKeepsAmount()
        {
            container.Add(ECurrencyType.Gold, 100d);
            events.Clear();

            bool result = container.TrySpend(ECurrencyType.Gold, 1000d);

            Assert.IsFalse(result);
            Assert.AreEqual(100d, container.Get(ECurrencyType.Gold));
            Assert.IsEmpty(events);
        }

        // 잔액과 같은 양을 쓰면 true를 반환하고 0이 된다
        [Test]
        public void TrySpend_ExactAmount_ReturnsTrueAndBecomesZero()
        {
            container.Add(ECurrencyType.Gold, 100d);

            bool result = container.TrySpend(ECurrencyType.Gold, 100d);

            Assert.IsTrue(result);
            Assert.AreEqual(0d, container.Get(ECurrencyType.Gold));
        }

        // 음수·NaN·Infinity를 쓰려 하면 false를 반환한다
        [TestCase(-10d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void TrySpend_InvalidAmount_ReturnsFalse(double amount)
        {
            container.Add(ECurrencyType.Gold, 100d);
            events.Clear();

            bool result = container.TrySpend(ECurrencyType.Gold, amount);

            Assert.IsFalse(result);
            Assert.AreEqual(100d, container.Get(ECurrencyType.Gold));
            Assert.IsEmpty(events);
        }

        // 한 재화를 바꿔도 다른 재화는 변하지 않는다
        [Test]
        public void Currencies_AreIndependent()
        {
            container.Add(ECurrencyType.Gold, 100d);

            Assert.AreEqual(0d, container.Get(ECurrencyType.Essence));
        }

        // 1e300 같은 큰 수도 더하고 쓸 수 있다
        [Test]
        public void LargeNumbers_AreSupported()
        {
            container.Add(ECurrencyType.Essence, 1e300d);
            container.Add(ECurrencyType.Essence, 1e300d);

            Assert.AreEqual(2e300d, container.Get(ECurrencyType.Essence));
            Assert.IsTrue(container.TrySpend(ECurrencyType.Essence, 1e300d));
            Assert.AreEqual(1e300d, container.Get(ECurrencyType.Essence));
        }
    }
}
