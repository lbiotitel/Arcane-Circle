using NUnit.Framework;

namespace RunSystem.Tests
{
    public class DamageTextTests
    {
        // 피해 숫자는 소수 없이 반올림하고, 아무리 작아도 1로 보인다
        [TestCase(0.04d, "1")]
        [TestCase(1.4d, "1")]
        [TestCase(2.5d, "3")]
        [TestCase(39.42d, "39")]
        [TestCase(600d, "600")]
        public void Format_AnyDamage_ShowsWholeNumberFromOne(double amount, string expected)
        {
            Assert.AreEqual(expected, DamageText.Format(amount));
        }
    }
}
