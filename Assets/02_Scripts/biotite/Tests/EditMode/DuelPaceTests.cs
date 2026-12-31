using NUnit.Framework;

namespace RunSystem.Tests
{
    // 대결이 길어져도 반드시 끝나는 규칙
    public class DuelPaceTests
    {
        // 30초가 지나야 빨라지기 시작하고 1초마다 5%씩, 2배까지만 빨라진다
        [TestCase(0f, 1d)]
        [TestCase(30f, 1d)]
        [TestCase(40f, 1.5d)]
        [TestCase(50f, 2d)]
        [TestCase(90f, 2d)]
        public void GetHaste_ByClock_GrowsToLimit(float clock, double expected)
        {
            const double TOLERANCE = 0.0001d;
            Assert.AreEqual(expected, DuelController.GetHaste(clock), TOLERANCE);
        }

        // 45초가 지나야 불타기 시작하고 1초마다 1.1배가 된다
        [TestCase(0f, 1d)]
        [TestCase(45f, 1d)]
        [TestCase(46f, 1.1d)]
        [TestCase(47f, 1.21d)]
        public void GetRage_ByClock_GrowsAfterStart(float clock, double expected)
        {
            const double TOLERANCE = 0.0001d;
            Assert.AreEqual(expected, DuelController.GetRage(clock), TOLERANCE);
        }

        // 성벽이 더 남은 쪽이 이기고, 같으면 더 많이 쓰러뜨린 쪽이 이긴다
        [TestCase(0.5d, 0d, 9, 0, EDuelOutcome.Win)]
        [TestCase(0.2d, 0.6d, 0, 9, EDuelOutcome.Lose)]
        [TestCase(0d, 0d, 3, 5, EDuelOutcome.Win)]
        [TestCase(1d, 1d, 5, 3, EDuelOutcome.Lose)]
        [TestCase(1d, 1d, 4, 4, EDuelOutcome.Draw)]
        public void Decide_ByWallThenLostUnits_PicksWinner(double playerWall, double enemyWall, int playerLost, int enemyLost, EDuelOutcome expected)
        {
            Assert.AreEqual(expected, DuelController.Decide(playerWall, enemyWall, playerLost, enemyLost));
        }
    }
}
