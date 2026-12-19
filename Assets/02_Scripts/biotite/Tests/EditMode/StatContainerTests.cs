using System.Collections.Generic;
using NUnit.Framework;
using Stats;

namespace RunSystem.Tests
{
    public class StatContainerTests
    {
        private readonly object source = new object();

        // 기본값 0인 컨테이너에 담은 보너스도 옮겨 걸면 고정값과 퍼센트가 모두 맞게 계산된다
        [Test]
        public void CollectModifiers_MovedToUnit_AppliesFlatAndPercent()
        {
            StatContainer bonus = Container(0d);
            bonus.AddModifier(new StatModifier(EStatType.MaxHp, EStatModType.Flat, 10d), source);
            bonus.AddModifier(new StatModifier(EStatType.MaxHp, EStatModType.PercentAdd, 0.2d), source);
            StatContainer unit = Container(100d);

            List<StatModifier> moved = new List<StatModifier>();
            bonus.CollectModifiers(moved);
            foreach (StatModifier modifier in moved) unit.AddModifier(modifier, source);

            Assert.AreEqual(132d, unit.GetValue(EStatType.MaxHp), 1e-6);
        }

        // 지운 보너스는 모이지 않고, 목록에 있던 것은 그대로 남는다
        [Test]
        public void CollectModifiers_AfterRemove_KeepsListUntouched()
        {
            StatContainer bonus = Container(0d);
            bonus.AddModifier(new StatModifier(EStatType.MaxHp, EStatModType.Flat, 10d), source);
            bonus.RemoveModifier(source);

            List<StatModifier> moved = new List<StatModifier> { new StatModifier(EStatType.Attack, EStatModType.Flat, 1d) };
            bonus.CollectModifiers(moved);

            Assert.AreEqual(1, moved.Count);
        }

        /// <summary>최대 체력만 가진 컨테이너를 만든다.</summary>
        /// <param name="maxHp">최대 체력 기본값</param>
        /// <returns>만든 컨테이너</returns>
        private static StatContainer Container(double maxHp)
        {
            StatContainer container = new StatContainer();
            container.AddStat(new ModifierStat(EStatType.MaxHp, maxHp));
            return container;
        }
    }
}
