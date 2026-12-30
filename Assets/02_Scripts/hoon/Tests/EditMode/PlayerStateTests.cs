using NUnit.Framework;

namespace Pvp.Tests
{
    // PlayerState의 하루 횟수 세기와 도전 승·패 세기 테스트
    public class PlayerStateTests
    {
        // 같은 날이면 횟수를 하나 늘리고 승·패는 그대로 둔다
        [Test]
        public void Touch_SameDay_IncrementsCount()
        {
            Assert.IsTrue(new PlayerState("d1", 8, 1, 3, 2).IsSame(new PlayerState("d1", 7, 1, 3, 2).Touch("d1")));
        }

        // 날짜가 바뀌거나 처음 쓰면 횟수는 1부터, 승·패는 이어진다
        [Test]
        public void Touch_NewDay_RestartsCount()
        {
            Assert.IsTrue(new PlayerState("d2", 1, 1, 3, 2).IsSame(new PlayerState("d1", 7, 1, 3, 2).Touch("d2")));
            Assert.IsTrue(new PlayerState("d2", 1, 0, 0, 0).IsSame(new PlayerState("", 0, 0, 0, 0).Touch("d2")));
        }

        // 이기면 승, 지면 패가 하나 늘고 비기면 그대로다
        [TestCase(true, false, 4, 2)]
        [TestCase(false, true, 3, 3)]
        [TestCase(false, false, 3, 2)]
        public void AddResult_Outcome_CountsWinOrLoss(bool won, bool lost, int wins, int losses)
        {
            PlayerState next = new PlayerState("d1", 7, 1, 3, 2).AddResult("d1", 1, won, lost);
            Assert.AreEqual(wins, next.Wins);
            Assert.AreEqual(losses, next.Losses);
        }

        // 시즌은 도전의 첫 결과에서 정하고 도중에는 바뀌지 않는다
        [Test]
        public void AddResult_Season_FixedDuringRun()
        {
            Assert.AreEqual(2, new PlayerState("d1", 7, 1, 0, 0).AddResult("d1", 2, true, false).Season);
            Assert.AreEqual(1, new PlayerState("d1", 7, 1, 1, 0).AddResult("d1", 2, true, false).Season);
        }

        // 10승이나 5패면 끝난 도전이다
        [TestCase(0, 0, false, false)]
        [TestCase(9, 4, true, false)]
        [TestCase(10, 0, true, true)]
        [TestCase(0, 5, true, true)]
        public void IsFinished_WinsOrLosses(int wins, int losses, bool isRunning, bool isFinished)
        {
            PlayerState state = new PlayerState("d1", 7, 1, wins, losses);
            Assert.AreEqual(isRunning, state.IsRunning);
            Assert.AreEqual(isFinished, state.IsFinished);
        }

        // 정산하면 승·패가 비고 횟수는 이어서 센다
        [Test]
        public void ClearRun_EmptiesWinsAndLosses()
        {
            Assert.IsTrue(new PlayerState("d1", 8, 1, 0, 0).IsSame(new PlayerState("d1", 7, 1, 10, 2).ClearRun("d1")));
        }
    }
}
