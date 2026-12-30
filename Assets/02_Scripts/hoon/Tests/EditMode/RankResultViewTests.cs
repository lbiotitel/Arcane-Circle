using System.Text.RegularExpressions;
using NUnit.Framework;
using Rank.UI;

namespace Rank.Tests
{
    // 정산 창의 RP 줄 글 테스트
    public class RankResultViewTests
    {
        // 오르고 내리고 그대로일 때, 티어가 바뀔 때의 글 (색 태그는 뺀다)
        [TestCase(512, 531, "골드 512 → 531 RP (+19)")]
        [TestCase(512, 502, "골드 512 → 502 RP (-10)")]
        [TestCase(505, 487, "골드 505 → 실버 487 RP (-18)")]
        [TestCase(880, 912, "골드 880 → 플래티넘 912 RP (+32)")]
        [TestCase(0, 0, "브론즈 0 → 0 RP (±0)")]
        public void ChangeText_ShowsDeltaAndNewTier(int before, int after, string expected)
        {
            Assert.AreEqual(expected, Plain(RankResultView.ChangeText(Entry(before), Entry(after))));
        }

        // 정산 전 RP를 모르면 지금 RP만 쓴다
        [Test]
        public void ChangeText_UnknownBefore_OnlyAfter()
        {
            Assert.AreEqual("실버 230 RP", Plain(RankResultView.ChangeText(null, Entry(230))));
        }

        /// <summary>그 RP의 줄을 만든다.</summary>
        /// <param name="rp">RP</param>
        /// <returns>줄</returns>
        private static RankEntry Entry(int rp)
        {
            return new RankEntry("me", "나#1", rp, 0, "Orc");
        }

        /// <summary>색 태그를 뺀다.</summary>
        /// <param name="text">글</param>
        /// <returns>보이는 글</returns>
        private static string Plain(string text)
        {
            return Regex.Replace(text, "<.*?>", "");
        }
    }
}
