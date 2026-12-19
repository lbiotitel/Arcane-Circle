using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Pvp.Tests
{
    // OpponentPicker의 찾을 판 순서와 상대 고르기 테스트
    public class OpponentPickerTests
    {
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

        // 내 것만 있으면 null
        [Test]
        public void Pick_OnlySelf_Null()
        {
            List<WagonEntry> entries = new List<WagonEntry> { Entry("me"), Entry("me") };

            Assert.IsNull(OpponentPicker.Pick(entries, "me", new Random(1)));
        }

        // 빈 목록이면 null
        [Test]
        public void Pick_Empty_Null()
        {
            Assert.IsNull(OpponentPicker.Pick(new List<WagonEntry>(), "me", new Random(1)));
        }

        // 내 것은 절대 고르지 않는다
        [Test]
        public void Pick_WithSelf_NeverSelf()
        {
            List<WagonEntry> entries = new List<WagonEntry> { Entry("me"), Entry("a"), Entry("me") };
            Random random = new Random(7);

            for (int i = 0; i < 50; i++)
            {
                Assert.AreEqual("a", OpponentPicker.Pick(entries, "me", random).PlayerId);
            }
        }

        // 남의 것이 여럿이면 여러 번 뽑을 때 모두 한 번 이상 나온다
        [Test]
        public void Pick_ManyOthers_AllAppear()
        {
            List<WagonEntry> entries = new List<WagonEntry> { Entry("a"), Entry("b"), Entry("c") };
            HashSet<string> seen = new HashSet<string>();
            Random random = new Random(3);

            for (int i = 0; i < 100; i++)
            {
                seen.Add(OpponentPicker.Pick(entries, "me", random).PlayerId);
            }

            Assert.AreEqual(3, seen.Count);
        }

        /// <summary>테스트용 줄을 만든다.</summary>
        /// <param name="playerId">플레이어 아이디</param>
        /// <returns>배치 줄</returns>
        private static WagonEntry Entry(string playerId)
        {
            return new WagonEntry(playerId, "", "0.1.0", 1, 0, 0.5f, "{}");
        }
    }
}
