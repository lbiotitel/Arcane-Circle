using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Pvp.Tests
{
    // OpponentPicker의 찾을 판·트로피 범위와 상대 고르기(트로피 가까운 순, 안 만난 플레이어 → 안 본 배치) 테스트
    public class OpponentPickerTests
    {
        private static readonly HashSet<string> NONE = new HashSet<string>();

        // 판 3이면 3 → 2 → 4 → 1 → 5 순서
        [Test]
        public void SearchRounds_Round3_NearestFirst()
        {
            CollectionAssert.AreEqual(new[] { 3, 2, 4, 1, 5 }, OpponentPicker.SearchRounds(3));
        }

        // 판 1이면 0 이하는 빼고 1 → 2 → 3
        [Test]
        public void SearchRounds_Round1_SkipsBelowOne()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, OpponentPicker.SearchRounds(1));
        }

        // 트로피 4, 판 10이면 4 → 3 → 5 → 2 → 6
        [Test]
        public void TrophyRange_Middle_NearestFirst()
        {
            CollectionAssert.AreEqual(new[] { 4, 3, 5, 2, 6 }, OpponentPicker.TrophyRange(10, 4));
        }

        // 판 3에서는 트로피가 0~2만 있을 수 있다
        [Test]
        public void TrophyRange_EarlyRound_CapsAtRoundMinusOne()
        {
            CollectionAssert.AreEqual(new[] { 1, 0, 2 }, OpponentPicker.TrophyRange(3, 1));
        }

        // 트로피는 9를 넘지 않는다
        [Test]
        public void TrophyRange_High_CapsAtNine()
        {
            CollectionAssert.AreEqual(new[] { 9, 8, 7 }, OpponentPicker.TrophyRange(14, 9));
        }

        // 내 것만 있으면 null
        [Test]
        public void Pick_OnlySelf_Null()
        {
            List<CastleEntry> entries = new List<CastleEntry> { Entry("me", 2), Entry("me", 2) };

            Assert.IsNull(OpponentPicker.Pick(entries, "me", 2, NONE, NONE, new Random(1)));
        }

        // 트로피가 같은 배치를 먼저 고른다
        [Test]
        public void Pick_PrefersSameTrophies()
        {
            List<CastleEntry> entries = new List<CastleEntry> { Entry("a", 3), Entry("b", 2), Entry("c", 4) };
            Random random = new Random(5);

            for (int i = 0; i < 30; i++)
            {
                Assert.AreEqual("b", OpponentPicker.Pick(entries, "me", 2, NONE, NONE, random).PlayerId);
            }
        }

        // 같은 트로피 안에서는 안 만난 플레이어를 먼저 고른다
        [Test]
        public void Pick_PrefersUnfacedPlayer()
        {
            List<CastleEntry> entries = new List<CastleEntry> { Entry("a", 2), Entry("b", 2) };
            HashSet<string> faced = new HashSet<string> { "a" };
            Random random = new Random(5);

            for (int i = 0; i < 30; i++)
            {
                Assert.AreEqual("b", OpponentPicker.Pick(entries, "me", 2, faced, NONE, random).PlayerId);
            }
        }

        // 모두 만난 플레이어면 안 본 배치를 고른다
        [Test]
        public void Pick_AllFaced_PicksUnseenEntry()
        {
            CastleEntry seen = Entry("a", 2, 5);
            CastleEntry unseen = Entry("a", 2, 4);
            List<CastleEntry> entries = new List<CastleEntry> { seen, unseen };
            HashSet<string> facedPlayers = new HashSet<string> { "a" };
            HashSet<string> facedEntries = new HashSet<string> { seen.Key };

            Assert.AreSame(unseen, OpponentPicker.Pick(entries, "me", 2, facedPlayers, facedEntries, new Random(1)));
        }

        // 다 본 배치뿐이면 Pick은 null, PickAny는 가장 가까운 트로피를 고른다
        [Test]
        public void Pick_AllSeen_NullButPickAnyReturnsNearest()
        {
            CastleEntry near = Entry("a", 3);
            CastleEntry far = Entry("b", 4);
            List<CastleEntry> entries = new List<CastleEntry> { near, far };
            HashSet<string> facedPlayers = new HashSet<string> { "a", "b" };
            HashSet<string> facedEntries = new HashSet<string> { near.Key, far.Key };

            Assert.IsNull(OpponentPicker.Pick(entries, "me", 2, facedPlayers, facedEntries, new Random(1)));
            Assert.AreSame(near, OpponentPicker.PickAny(entries, "me", 2, new Random(1)));
        }

        // 같은 트로피의 안 본 배치가 ±1의 안 만난 플레이어보다 먼저다
        [Test]
        public void Pick_SameTrophySeenPlayerBeatsFartherNewPlayer()
        {
            CastleEntry sameTrophy = Entry("a", 2);
            CastleEntry farther = Entry("b", 3);
            HashSet<string> facedPlayers = new HashSet<string> { "a" };

            Assert.AreSame(sameTrophy, OpponentPicker.Pick(new List<CastleEntry> { sameTrophy, farther }, "me", 2, facedPlayers, NONE, new Random(1)));
        }

        /// <summary>테스트용 줄을 만든다.</summary>
        /// <param name="playerId">플레이어 아이디</param>
        /// <param name="trophies">트로피 수</param>
        /// <param name="round">판 번호</param>
        /// <returns>배치 줄</returns>
        private static CastleEntry Entry(string playerId, int trophies, int round = 5)
        {
            return new CastleEntry(playerId, "", "0.1.0", round, trophies, 0.5f, "{}");
        }
    }
}
