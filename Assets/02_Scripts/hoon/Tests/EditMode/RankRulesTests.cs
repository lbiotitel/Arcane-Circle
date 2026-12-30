using System.Collections.Generic;
using NUnit.Framework;

namespace Rank.Tests
{
    // RankRules의 티어 경계, 참가비, 도전 하나의 RP 변화(트로피·우승 보너스·바닥 0) 테스트
    public class RankRulesTests
    {
        // 티어는 시작 RP에서 바뀌고 바로 아래에서는 앞 티어다
        [TestCase(0, ERankTier.Bronze)]
        [TestCase(199, ERankTier.Bronze)]
        [TestCase(200, ERankTier.Silver)]
        [TestCase(499, ERankTier.Silver)]
        [TestCase(500, ERankTier.Gold)]
        [TestCase(899, ERankTier.Gold)]
        [TestCase(900, ERankTier.Platinum)]
        [TestCase(1399, ERankTier.Platinum)]
        [TestCase(1400, ERankTier.Diamond)]
        [TestCase(1999, ERankTier.Diamond)]
        [TestCase(2000, ERankTier.Master)]
        [TestCase(2699, ERankTier.Master)]
        [TestCase(2700, ERankTier.GrandMaster)]
        [TestCase(99999, ERankTier.GrandMaster)]
        public void TierOf_Rp_ReturnsTierByStartRp(int rp, ERankTier expected)
        {
            Assert.AreEqual(expected, RankRules.TierOf(rp));
        }

        // 참가비는 티어가 높을수록 비싸고 브론즈는 없다
        [TestCase(ERankTier.Bronze, 0)]
        [TestCase(ERankTier.Silver, 10)]
        [TestCase(ERankTier.Gold, 18)]
        [TestCase(ERankTier.Platinum, 24)]
        [TestCase(ERankTier.Diamond, 30)]
        [TestCase(ERankTier.Master, 36)]
        [TestCase(ERankTier.GrandMaster, 42)]
        public void Fee_Tier_ReturnsTierFee(ERankTier tier, int expected)
        {
            Assert.AreEqual(expected, RankRules.Fee(tier));
        }

        // 우승하지 못하면 트로피마다 5를 받고 지금 티어의 참가비를 낸다
        [TestCase(0, 3, 15)]
        [TestCase(200, 2, 0)]
        [TestCase(500, 1, -13)]
        [TestCase(900, 5, 1)]
        [TestCase(1400, 6, 0)]
        [TestCase(2000, 9, 9)]
        [TestCase(2700, 9, 3)]
        public void Delta_NotCleared_TrophiesMinusFee(int rp, int trophies, int expected)
        {
            Assert.AreEqual(expected, RankRules.Delta(rp, trophies, 0));
        }

        // 우승하면 10과 남은 하트마다 2를 더 받는다 (무패면 총 70)
        [TestCase(0, 5, 70)]
        [TestCase(0, 1, 62)]
        [TestCase(2000, 5, 34)]
        [TestCase(2700, 5, 28)]
        public void Delta_Cleared_AddsClearAndHeartBonus(int rp, int hearts, int expected)
        {
            Assert.AreEqual(expected, RankRules.Delta(rp, 10, hearts));
        }

        // 우승하지 못했으면 하트가 남아 있어도 보너스가 없다
        [Test]
        public void Delta_NotClearedWithHearts_NoBonus()
        {
            Assert.AreEqual(45, RankRules.Delta(0, 9, 5));
        }

        // 포기(트로피 0개)하면 참가비만큼 잃고 브론즈는 잃지 않는다
        [TestCase(0, 0)]
        [TestCase(199, 0)]
        [TestCase(500, -18)]
        [TestCase(1400, -30)]
        public void Delta_Forfeit_LosesFee(int rp, int expected)
        {
            Assert.AreEqual(expected, RankRules.Delta(rp, 0, 0));
        }

        // 티어 바닥은 막지 않아서 참가비를 내면 아래 티어로 내려갈 수 있다
        [Test]
        public void Delta_AtTierStart_CanDemote()
        {
            int after = 500 + RankRules.Delta(500, 0, 0);
            Assert.AreEqual(ERankTier.Silver, RankRules.TierOf(after));
        }

        // 어떤 결과여도 RP는 0 아래로 내려가지 않는다
        [Test]
        public void Delta_AnyResult_NeverBelowZero()
        {
            for (int rp = 0; rp <= 2800; rp++)
            {
                for (int trophies = 0; trophies <= 10; trophies++)
                {
                    Assert.GreaterOrEqual(rp + RankRules.Delta(rp, trophies, 0), 0, $"RP {rp}, 트로피 {trophies}");
                }
            }
        }

        // RP가 같으면 같은 등수이고, 다음 사람은 그만큼 건너뛴다
        [TestCase(0, 1)]
        [TestCase(1, 2)]
        [TestCase(2, 2)]
        [TestCase(3, 4)]
        public void RankAt_SameRp_SharesRank(int index, int expected)
        {
            List<RankEntry> entries = new List<RankEntry>();
            foreach (int rp in new[] { 300, 200, 200, 100 })
            {
                entries.Add(new RankEntry("", "", rp, 0, ""));
            }
            Assert.AreEqual(expected, RankRules.RankAt(entries, index));
        }
    }
}
