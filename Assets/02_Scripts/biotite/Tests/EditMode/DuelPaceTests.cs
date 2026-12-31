using NUnit.Framework;

namespace RunSystem.Tests
{
    // 대결이 길어져도 반드시 끝나는 규칙
    public class DuelPaceTests
    {
        // 카메라는 두 편의 앞줄 사이를 보고, 한 편뿐이면 그 앞줄을, 아무도 없으면 가운데를 본다
        [TestCase(10f, 14f, 12f)]
        [TestCase(10f, null, 10f)]
        [TestCase(null, 14f, 14f)]
        [TestCase(null, null, 15f)]
        public void GetFront_BySides_FindsClash(float? ours, float? enemies, float expected)
        {
            const float MIDDLE = 15f;
            Assert.AreEqual(expected, DuelController.GetFront(ours, enemies, MIDDLE));
        }

        // 앞줄은 상대 성에 가까운 쪽부터 세고, 혼자 튀어 나간 병사는 건너뛴다
        [TestCase(false, 10f)]
        [TestCase(true, 8f)]
        public void GetFrontLine_StrayAhead_SkipsStray(bool isRightSide, float expected)
        {
            float[] positions = isRightSide ? new[] { 1f, 8f, 9f, 10f, 11f } : new[] { 7f, 8f, 9f, 10f, 26f };
            Assert.AreEqual(expected, DuelController.GetFrontLine(positions, isRightSide));
        }

        // 병사가 없으면 앞줄도 없고, 몇 명 안 되면 맨 앞이 앞줄이다
        [Test]
        public void GetFrontLine_FewUnits_UsesForemost()
        {
            Assert.IsNull(DuelController.GetFrontLine(new float[0], false));
            Assert.AreEqual(12f, DuelController.GetFrontLine(new[] { 5f, 12f }, false));
        }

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

        // 35초가 지나야 불타기 시작하고 1초마다 1.1배가 된다
        [TestCase(0f, 1d)]
        [TestCase(35f, 1d)]
        [TestCase(36f, 1.1d)]
        [TestCase(37f, 1.21d)]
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
