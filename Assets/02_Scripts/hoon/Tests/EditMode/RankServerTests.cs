using NUnit.Framework;
using Pvp;

namespace Rank.Tests
{
    // 서버의 승·패로 도전을 정산한 순위표 줄과, 계정을 새로 받아야 하는 실패 구분 테스트
    public class RankServerTests
    {
        // 우승하면 남은 하트 보너스까지 받고 최고 트로피·종족·닉네임이 바뀐다
        [Test]
        public void Settled_Cleared_AddsRpAndRecord()
        {
            RankEntry entry = RankServer.Settled(new RankEntry("u1", "옛#1", 500, 6, "Orc"), new PlayerState("d1", 7, 1, 10, 2), "새#1", "Human");

            Assert.AreEqual(500 + 50 + 16 - 18, entry.Rp);
            Assert.AreEqual(10, entry.BestTrophies);
            Assert.AreEqual("Human", entry.Faction);
            Assert.AreEqual("새#1", entry.Nickname);
        }

        // 하트를 다 잃고 끝나면 트로피만큼 받고, 낮은 기록은 최고 트로피를 바꾸지 않는다
        [Test]
        public void Settled_Lost_KeepsBest()
        {
            RankEntry entry = RankServer.Settled(new RankEntry("u1", "", 500, 6, "Orc"), new PlayerState("d1", 7, 1, 4, 5), "", "Human");

            Assert.AreEqual(502, entry.Rp);
            Assert.AreEqual(6, entry.BestTrophies);
        }

        // 끝나지 않은 도전은 포기라 트로피가 있어도 참가비만 내고 기록은 그대로다
        [Test]
        public void Settled_Unfinished_IsForfeit()
        {
            RankEntry entry = RankServer.Settled(new RankEntry("u1", "", 500, 6, "Orc"), new PlayerState("d1", 7, 1, 9, 4), "", null);

            Assert.AreEqual(482, entry.Rp);
            Assert.AreEqual(6, entry.BestTrophies);
            Assert.AreEqual("Orc", entry.Faction);
        }

        // 서버가 못 쓰는 계정이라고 답했을 때만 새 계정을 받는다
        [TestCase("{\"error\":{\"code\":400,\"message\":\"USER_NOT_FOUND\"}}", true)]
        [TestCase("{\"error\":{\"code\":400,\"message\":\"INVALID_REFRESH_TOKEN\"}}", true)]
        [TestCase("{\"error\":{\"code\":400,\"message\":\"TOKEN_EXPIRED\"}}", true)]
        [TestCase("{\"error\":{\"code\":400,\"message\":\"USER_DISABLED\"}}", false)]
        [TestCase("{\"error\":{\"code\":503,\"message\":\"The service is currently unavailable.\"}}", false)]
        [TestCase("", false)]
        public void IsAccountGone_Error_OnlyDeadAccounts(string error, bool expected)
        {
            Assert.AreEqual(expected, FirebaseAuth.IsAccountGone(error));
        }
    }
}
