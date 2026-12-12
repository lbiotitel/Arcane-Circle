using NUnit.Framework;
using Stats;

namespace Relics.Tests
{
    // StatEffect 수정치 적용·설명 문구 검증
    public class StatEffectTests
    {
        private StatContainer stats;

        /// <summary>공격력 10, 프리즘 확률 0.04 스탯을 만든다.</summary>
        [SetUp]
        public void SetUp()
        {
            stats = new StatContainer();
            stats.AddStat(new ModifierStat(EStatType.Attack, 10d));
            stats.AddStat(new ModifierStat(EStatType.PrismChance, 0.04d));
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
            new StatEffect(EStatType.Attack, EStatModType.PercentAdd, 0.2d).Apply(stats, this);

            Assert.AreEqual(12d, stats.GetValue(EStatType.Attack), 1e-9);
        }

        // 고정값 효과는 더해진다 (0.04 + 0.02)
        [Test]
        public void Apply_Flat_AddsValue()
        {
            new StatEffect(EStatType.PrismChance, EStatModType.Flat, 0.02d).Apply(stats, this);

            Assert.AreEqual(0.06d, stats.GetValue(EStatType.PrismChance), 1e-9);
        }

        // 건 수정치는 source로 한꺼번에 뗄 수 있다
        [Test]
        public void Apply_UsesSource_RemovableBySource()
        {
            object relic = new object();
            new StatEffect(EStatType.Attack, EStatModType.PercentMult, 0.5d).Apply(stats, relic);

            stats.RemoveModifier(relic);

            Assert.AreEqual(10d, stats.GetValue(EStatType.Attack), 1e-9);
        }

        // 설명 문구: 증가는 +%, 배율은 ×, 확률 스탯 고정값은 %p
        [TestCase(EStatType.Attack, EStatModType.PercentAdd, 0.2d, "공격력 +20%")]
        [TestCase(EStatType.Damage, EStatModType.PercentMult, 0.5d, "피해 ×1.5")]
        [TestCase(EStatType.PrismChance, EStatModType.Flat, 0.02d, "프리즘 대상 확률 +2%p")]
        [TestCase(EStatType.Attack, EStatModType.Flat, 3d, "공격력 +3")]
        public void Describe_FormatsByModType(EStatType stat, EStatModType modType, double value, string expected)
        {
            Assert.AreEqual(expected, new StatEffect(stat, modType, value).Describe());
        }
    }
}
