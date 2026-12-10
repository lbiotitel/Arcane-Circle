using NUnit.Framework;
using Stats;

namespace Relics.Tests
{
    // StatEffect 수정치 적용·설명 문구 검증
    public class StatEffectTests
    {
        private StatContainer stats;

        /// <summary>주문력 10, 황금 확률 0.04 스탯을 만든다.</summary>
        [SetUp]
        public void SetUp()
        {
            stats = new StatContainer();
            stats.AddStat(new ModifierStat(EStatType.SpellPower, 10d));
            stats.AddStat(new ModifierStat(EStatType.GoldenChance, 0.04d));
        }

        /// <summary>스탯 구독을 정리한다.</summary>
        [TearDown]
        public void TearDown()
        {
            stats.Dispose();
        }

        // 증가(%) 효과는 스탯에 곱해진다 (10 × 1.2)
        [Test]
        public void Apply_PercentAdd_IncreasesStat()
        {
            new StatEffect(EStatType.SpellPower, EStatModType.PercentAdd, 0.2d).Apply(stats, this);

            Assert.AreEqual(12d, stats.GetValue(EStatType.SpellPower), 1e-9);
        }

        // 고정값 효과는 더해진다 (0.04 + 0.02)
        [Test]
        public void Apply_Flat_AddsValue()
        {
            new StatEffect(EStatType.GoldenChance, EStatModType.Flat, 0.02d).Apply(stats, this);

            Assert.AreEqual(0.06d, stats.GetValue(EStatType.GoldenChance), 1e-9);
        }

        // 건 수정치는 source로 한꺼번에 뗄 수 있다
        [Test]
        public void Apply_UsesSource_RemovableBySource()
        {
            object relic = new object();
            new StatEffect(EStatType.SpellPower, EStatModType.PercentMult, 0.5d).Apply(stats, relic);

            stats.RemoveModifier(relic);

            Assert.AreEqual(10d, stats.GetValue(EStatType.SpellPower), 1e-9);
        }

        // 설명 문구: 증가는 +%, 배율은 ×, 확률 스탯 고정값은 %p
        [TestCase(EStatType.SpellPower, EStatModType.PercentAdd, 0.2d, "주문력 +20%")]
        [TestCase(EStatType.Damage, EStatModType.PercentMult, 0.5d, "피해 ×1.5")]
        [TestCase(EStatType.GoldenChance, EStatModType.Flat, 0.02d, "황금 대상 확률 +2%p")]
        [TestCase(EStatType.SpellPower, EStatModType.Flat, 3d, "주문력 +3")]
        public void Describe_FormatsByModType(EStatType stat, EStatModType modType, double value, string expected)
        {
            Assert.AreEqual(expected, new StatEffect(stat, modType, value).Describe());
        }
    }
}
