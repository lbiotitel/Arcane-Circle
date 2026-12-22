using NUnit.Framework;

namespace RunSystem.Tests
{
    // 대결이 길어질수록 세지고 반드시 끝나는 규칙
    public class DuelPaceTests
    {
        // 10초까지는 그대로고 그 뒤 1초마다 5%p씩 커진다
        [TestCase(0f, 1d)]
        [TestCase(10f, 1d)]
        [TestCase(30f, 2d)]
        [TestCase(40f, 2.5d)]
        public void GetDamageScale_ByClock_GrowsAfterTenSeconds(float clock, double expected)
        {
            Assert.AreEqual(expected, DuelController.GetDamageScale(clock), 0.0001d);
        }

        // 45초가 지나야 닳기 시작한다
        [TestCase(0f, 0)]
        [TestCase(45.5f, 0)]
        [TestCase(46f, 1)]
        [TestCase(50f, 5)]
        public void GetWearCount_ByClock_StartsAfterLimit(float clock, int expected)
        {
            Assert.AreEqual(expected, DuelController.GetWearCount(clock));
        }

        // 1분 안에 최대 체력보다 많이 닳는다
        [Test]
        public void GetWearRatio_WithinMinute_ExceedsFullHp()
        {
            double total = 0d;
            for (int i = 1; i <= DuelController.GetWearCount(60f); i++) total += DuelController.GetWearRatio(i);
            Assert.Greater(total, 1d);
        }
    }
}
