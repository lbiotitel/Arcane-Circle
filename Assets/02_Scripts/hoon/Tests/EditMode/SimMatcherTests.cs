using NUnit.Framework;

namespace Sim.Tests
{
    // SimMatcher의 봇 배치 모으기·상대 고르기(자기 빼기, 덮어쓰기, 안 만난 봇 먼저, 없으면 null) 테스트
    public class SimMatcherTests
    {
        // 배치가 하나도 없으면 null을 준다 (미리 만든 배치로 대신)
        [Test]
        public void FindOpponent_EmptyPool_Null()
        {
            SimMatcher matcher = new SimMatcher(1);
            matcher.BeginRun("a");
            string found = "x";
            matcher.FindOpponent(1, 0, json => found = json);
            Assert.IsNull(found);
            Assert.AreEqual("", matcher.LastOpponentId);
        }

        // 자기 배치는 고르지 않는다
        [Test]
        public void FindOpponent_OnlySelf_Null()
        {
            SimMatcher matcher = new SimMatcher(1);
            matcher.BeginRun("a");
            matcher.Upload("A1", 1, 0);
            string found = "x";
            matcher.FindOpponent(1, 0, json => found = json);
            Assert.IsNull(found);
        }

        // 다른 봇이 같은 판에 올린 배치를 받고 그 봇을 상대로 기억한다
        [Test]
        public void FindOpponent_OtherBot_ReturnsItsBoard()
        {
            SimMatcher matcher = new SimMatcher(1);
            matcher.BeginRun("a");
            matcher.Upload("A1", 1, 0);
            matcher.BeginRun("b");
            string found = null;
            matcher.FindOpponent(1, 0, json => found = json);
            Assert.AreEqual("A1", found);
            Assert.AreEqual("a", matcher.LastOpponentId);
        }

        // 같은 봇·판·트로피로 다시 올리면 덮어쓴다
        [Test]
        public void Upload_SameKey_Overwrites()
        {
            SimMatcher matcher = new SimMatcher(1);
            matcher.BeginRun("a");
            matcher.Upload("old", 2, 1);
            matcher.Upload("new", 2, 1);
            matcher.BeginRun("b");
            string found = null;
            matcher.FindOpponent(2, 1, json => found = json);
            Assert.AreEqual(1, matcher.PoolCount);
            Assert.AreEqual("new", found);
        }

        // 이번 런에서 만난 봇보다 안 만난 봇을 먼저 고른다
        [Test]
        public void FindOpponent_PrefersUnfacedBot()
        {
            SimMatcher matcher = new SimMatcher(1);
            matcher.BeginRun("a");
            matcher.Upload("A3", 3, 1);
            matcher.BeginRun("c");
            matcher.Upload("C3", 3, 1);
            matcher.BeginRun("b");
            string first = null;
            string second = null;
            matcher.FindOpponent(3, 1, json => first = json);
            matcher.FindOpponent(3, 1, json => second = json);
            Assert.AreNotEqual(first, second);
        }

        // 같은 판이 없으면 앞뒤 판에서 찾는다
        [Test]
        public void FindOpponent_NearbyRound()
        {
            SimMatcher matcher = new SimMatcher(1);
            matcher.BeginRun("a");
            matcher.Upload("A4", 4, 2);
            matcher.BeginRun("b");
            string found = null;
            matcher.FindOpponent(5, 2, json => found = json);
            Assert.AreEqual("A4", found);
        }
    }
}
