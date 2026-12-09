using System;
using System.Collections.Generic;
using Items;
using NUnit.Framework;

namespace Pot.Tests
{
    // PotOdds 합성 확률·등급 차이 감쇠·등급별 게이지·결과 뽑기 규칙 검증
    public class PotOddsTests
    {
        private const float GAP_DECAY = 0.35f;
        private const float KEEP_SHARE = 0.7f;
        private const float GAUGE_STEP = 0.05f;
        private const int GAUGE_MAX = 5;
        private const double TOLERANCE = 1e-4;

        private static readonly float[] BASE_SUCCESS = { 0.85f, 0.75f, 0.65f, 0.5f, 0.35f };

        private PotOdds odds;

        /// <summary>기획 기본값(85·75·65·50·35%, 감쇠 0.35, 유지 70%, 게이지 5%×5칸)으로 만든다.</summary>
        [SetUp]
        public void SetUp()
        {
            odds = new PotOdds(BASE_SUCCESS, GAP_DECAY, KEEP_SHARE, GAUGE_STEP, GAUGE_MAX);
        }

        // 최고 등급(로스트 매직)만 넣을 수 없다
        [TestCase(EItemGrade.Normal, true)]
        [TestCase(EItemGrade.Mythic, true)]
        [TestCase(EItemGrade.LostMagic, false)]
        public void CanInsert_ByGrade_OnlyTopGradeRejected(EItemGrade grade, bool expected)
        {
            Assert.AreEqual(expected, odds.CanInsert(grade));
        }

        // 성공 등급은 넣은 순서와 상관없이 높은 쪽보다 한 등급 위다
        [TestCase(EItemGrade.Normal, EItemGrade.Normal, EItemGrade.Rare)]
        [TestCase(EItemGrade.Unique, EItemGrade.Normal, EItemGrade.Legend)]
        [TestCase(EItemGrade.Mythic, EItemGrade.Mythic, EItemGrade.LostMagic)]
        public void GetSuccessGrade_TwoGrades_ReturnsOneAboveHigher(EItemGrade a, EItemGrade b, EItemGrade expected)
        {
            Assert.AreEqual(expected, odds.GetSuccessGrade(a, b));
        }

        // 같은 등급이면 기본 성공률 그대로, 나머지는 유지 70%·실패 30%로 나눈다
        [Test]
        public void GetChance_SameGrade_UsesBaseSuccessAndSplitsRest()
        {
            PotChance chance = odds.GetChance(EItemGrade.Normal, EItemGrade.Normal);

            Assert.AreEqual(0.85, chance.Success, TOLERANCE);
            Assert.AreEqual(0.105, chance.Keep, TOLERANCE);
            Assert.AreEqual(0.045, chance.Fail, TOLERANCE);
        }

        // 등급 차이 한 칸마다 높은 쪽 기본 성공률에 감쇠를 곱한다
        [TestCase(EItemGrade.Normal, EItemGrade.Rare, 0.2625)]
        [TestCase(EItemGrade.Rare, EItemGrade.Legend, 0.06125)]
        [TestCase(EItemGrade.Normal, EItemGrade.Mythic, 0.0052522)]
        public void GetChance_GradeGap_AppliesDecayPerGap(EItemGrade a, EItemGrade b, double expected)
        {
            Assert.AreEqual(expected, odds.GetChance(a, b).Success, TOLERANCE);
        }

        // 넣은 순서를 바꿔도 확률은 같다
        [Test]
        public void GetChance_SwappedOrder_ReturnsSameChance()
        {
            PotChance forward = odds.GetChance(EItemGrade.Normal, EItemGrade.Unique);
            PotChance reverse = odds.GetChance(EItemGrade.Unique, EItemGrade.Normal);

            Assert.AreEqual(forward.Success, reverse.Success, TOLERANCE);
            Assert.AreEqual(forward.Keep, reverse.Keep, TOLERANCE);
        }

        // 세 확률의 합은 항상 1이다
        [TestCase(EItemGrade.Rare, EItemGrade.Mythic)]
        [TestCase(EItemGrade.Legend, EItemGrade.Legend)]
        public void GetChance_AnyPair_SumsToOne(EItemGrade a, EItemGrade b)
        {
            PotChance chance = odds.GetChance(a, b);

            Assert.AreEqual(1d, chance.Success + chance.Keep + chance.Fail, TOLERANCE);
        }

        // 첫 난수가 성공 확률보다 작으면 성공, 등급은 높은 쪽 +1이다
        [Test]
        public void Mix_RollBelowSuccess_ReturnsSuccessWithNextGrade()
        {
            PotOutcome outcome = odds.Mix(EItemGrade.Normal, EItemGrade.Rare, new FixedRandom(0.1));

            Assert.AreEqual(EPotResult.Success, outcome.Result);
            Assert.AreEqual(EItemGrade.Unique, outcome.Grade);
        }

        // 유지 구간이면 둘째 난수로 넣은 두 등급 중 하나를 고른다 (0.5 미만 첫째, 이상 둘째)
        [TestCase(0.2, EItemGrade.Normal)]
        [TestCase(0.8, EItemGrade.Rare)]
        public void Mix_RollInKeepRange_ReturnsKeepWithInputGrade(double pick, EItemGrade expected)
        {
            PotOutcome outcome = odds.Mix(EItemGrade.Normal, EItemGrade.Rare, new FixedRandom(0.5, pick));

            Assert.AreEqual(EPotResult.Keep, outcome.Result);
            Assert.AreEqual(expected, outcome.Grade);
        }

        // 성공·유지 구간을 넘으면 실패다
        [Test]
        public void Mix_RollAboveKeep_ReturnsFail()
        {
            PotOutcome outcome = odds.Mix(EItemGrade.Normal, EItemGrade.Rare, new FixedRandom(0.99));

            Assert.AreEqual(EPotResult.Fail, outcome.Result);
        }

        // 성공하지 못하면 그 결과 등급의 게이지가 한 칸 찬다
        [Test]
        public void Mix_NotSuccess_FillsGaugeOfSuccessGrade()
        {
            odds.Mix(EItemGrade.Legend, EItemGrade.Legend, new FixedRandom(0.99));

            Assert.AreEqual(1, odds.GetGauge(EItemGrade.Mythic));
        }

        // 게이지는 결과 등급마다 따로 찬다
        [Test]
        public void Mix_NotSuccess_LeavesOtherGaugesEmpty()
        {
            odds.Mix(EItemGrade.Legend, EItemGrade.Legend, new FixedRandom(0.99));

            Assert.AreEqual(0, odds.GetGauge(EItemGrade.Rare));
        }

        // 성공하면 그 결과 등급의 게이지가 0으로 돌아간다
        [Test]
        public void Mix_Success_ResetsGauge()
        {
            odds.Mix(EItemGrade.Legend, EItemGrade.Legend, new FixedRandom(0.99));
            odds.Mix(EItemGrade.Legend, EItemGrade.Legend, new FixedRandom(0.0));

            Assert.AreEqual(0, odds.GetGauge(EItemGrade.Mythic));
        }

        // 게이지는 최대 칸 수를 넘지 않는다
        [Test]
        public void Mix_ManyFails_GaugeStopsAtMax()
        {
            FailTimes(EItemGrade.Legend, EItemGrade.Legend, GAUGE_MAX + 2);

            Assert.AreEqual(GAUGE_MAX, odds.GetGauge(EItemGrade.Mythic));
        }

        // 게이지 보너스는 한 칸당 5%에 등급 차이 감쇠를 곱해 더한다
        [TestCase(EItemGrade.Legend, EItemGrade.Legend, 1, 0.55)]
        [TestCase(EItemGrade.Normal, EItemGrade.Mythic, 5, 0.0090041)]
        public void GetChance_WithGauge_AddsDecayedBonus(EItemGrade a, EItemGrade b, int fails, double expected)
        {
            FailTimes(a, b, fails);

            Assert.AreEqual(expected, odds.GetChance(a, b).Success, TOLERANCE);
        }

        // 보너스를 더해도 성공 확률은 1을 넘지 않는다 (한 칸 10%, 두 번 실패하면 85+20%)
        [Test]
        public void GetChance_GaugeOverflow_CapsSuccessAtOne()
        {
            odds = new PotOdds(BASE_SUCCESS, GAP_DECAY, KEEP_SHARE, 0.1f, GAUGE_MAX);
            FailTimes(EItemGrade.Normal, EItemGrade.Normal, 2);

            PotChance chance = odds.GetChance(EItemGrade.Normal, EItemGrade.Normal);

            Assert.AreEqual(1d, chance.Success, TOLERANCE);
            Assert.AreEqual(0d, chance.Keep + chance.Fail, TOLERANCE);
        }

        // 최고 등급을 섞으려 하면 예외를 던진다
        [Test]
        public void Mix_TopGrade_Throws()
        {
            Assert.Throws<ArgumentException>(() => odds.Mix(EItemGrade.LostMagic, EItemGrade.Normal, new FixedRandom(0.1)));
        }

        /// <summary>실패 난수로 같은 조합을 여러 번 섞는다.</summary>
        /// <param name="a">넣은 첫 등급</param>
        /// <param name="b">넣은 둘째 등급</param>
        /// <param name="count">섞을 횟수</param>
        private void FailTimes(EItemGrade a, EItemGrade b, int count)
        {
            for (int i = 0; i < count; i++)
            {
                odds.Mix(a, b, new FixedRandom(0.9999));
            }
        }

        // 정해 둔 순서대로 NextDouble 값을 돌려주는 난수
        private class FixedRandom : Random
        {
            private readonly Queue<double> values;

            /// <summary>돌려줄 값을 순서대로 받는다.</summary>
            /// <param name="values">NextDouble이 돌려줄 값들</param>
            public FixedRandom(params double[] values)
            {
                this.values = new Queue<double>(values);
            }

            /// <summary>다음 정해 둔 값을 돌려준다.</summary>
            /// <returns>0 이상 1 미만의 값</returns>
            public override double NextDouble()
            {
                return values.Dequeue();
            }
        }
    }
}
