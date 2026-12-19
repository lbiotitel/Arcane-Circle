using System;
using System.Collections.Generic;

namespace Stats
{
    // clamp((Base + ΣFlat) × (1 + ΣPercentAdd) × Π(1 + PercentMult)), parent 모디파이어도 합산
    public class ModifierStat : Stat
    {
        private readonly double baseValue;
        private readonly double minValue;
        private readonly double maxValue;
        private readonly ModifierStat parent;
        private readonly List<(StatModifier modifier, object source)> modifiers = new List<(StatModifier modifier, object source)>();   // 걸린 것과 건 주체
        private double cachedValue;

        public override double Value => cachedValue;

        /// <summary>모디파이어를 합산하는 스탯을 생성한다.</summary>
        /// <param name="statType">이 스탯의 종류</param>
        /// <param name="baseValue">모디파이어 적용 전 기본값</param>
        /// <param name="min">최종값 하한</param>
        /// <param name="max">최종값 상한</param>
        /// <param name="parent">모디파이어를 함께 합산할 상위 스탯 (없으면 null)</param>
        public ModifierStat(EStatType statType, double baseValue,
            double min = double.MinValue, double max = double.MaxValue, ModifierStat parent = null)
            : base(statType)
        {
            if (min > max)
            {
                throw new ArgumentException($"{statType}: min({min}) > max({max})");
            }

            this.baseValue = baseValue;
            minValue = min;
            maxValue = max;
            this.parent = parent;

            if (this.parent != null)
            {
                this.parent.OnValueChanged += HandleParentChanged;
            }
            cachedValue = Calculate();
        }

        /// <summary>모디파이어를 추가하고 값을 다시 계산한다.</summary>
        /// <param name="modifier">추가할 모디파이어</param>
        /// <param name="source">건 주체 (일괄 제거용)</param>
        public void AddModifier(StatModifier modifier, object source)
        {
            modifiers.Add((modifier, source));
            Refresh();
        }

        /// <summary>걸린 모디파이어를 목록에 덧붙인다.</summary>
        /// <param name="result">담을 목록 (비우지 않는다)</param>
        public void CollectModifiers(List<StatModifier> result)
        {
            foreach ((StatModifier modifier, object _) in modifiers) result.Add(modifier);
        }

        /// <summary>source가 건 모디파이어를 전부 제거한다.</summary>
        /// <param name="source">모디파이어를 건 주체</param>
        /// <returns>제거한 개수</returns>
        public int RemoveModifier(object source)
        {
            int removed = modifiers.RemoveAll(item => item.source == source);
            if (removed > 0)
            {
                Refresh();
            }
            return removed;
        }

        /// <summary>상위 스탯 구독을 해제한다.</summary>
        public override void Dispose()
        {
            if (parent != null)
            {
                parent.OnValueChanged -= HandleParentChanged;
            }
        }

        /// <summary>상위 스탯이 바뀌면 값을 다시 계산한다.</summary>
        /// <param name="stat">바뀐 상위 스탯</param>
        /// <param name="oldValue">변경 전 값</param>
        /// <param name="newValue">변경 후 값</param>
        private void HandleParentChanged(Stat stat, double oldValue, double newValue)
        {
            Refresh();
        }

        /// <summary>값을 다시 계산하고 바뀌었으면 알린다.</summary>
        private void Refresh()
        {
            double oldValue = cachedValue;
            cachedValue = Calculate();
            RaiseValueChanged(oldValue, cachedValue);
        }

        /// <summary>자신과 상위 스탯의 모디파이어로 최종값을 계산한다.</summary>
        /// <returns>clamp된 최종값</returns>
        private double Calculate()
        {
            double flat = 0d;
            double percentAdd = 0d;
            double percentMult = 1d;

            Accumulate(modifiers, ref flat, ref percentAdd, ref percentMult);
            if (parent != null)
            {
                Accumulate(parent.modifiers, ref flat, ref percentAdd, ref percentMult);
            }

            double result = (baseValue + flat) * (1d + percentAdd) * percentMult;
            return Math.Clamp(result, minValue, maxValue);
        }

        /// <summary>모디파이어 목록을 종류별로 누적한다.</summary>
        /// <param name="items">누적할 모디파이어 목록</param>
        /// <param name="flat">고정값 합</param>
        /// <param name="percentAdd">증가(%) 합</param>
        /// <param name="percentMult">배율 곱</param>
        private static void Accumulate(List<(StatModifier modifier, object source)> items, ref double flat, ref double percentAdd, ref double percentMult)
        {
            foreach ((StatModifier modifier, object _) in items)
            {
                switch (modifier.ModType)
                {
                    case EStatModType.Flat:
                        flat += modifier.Value;
                        break;
                    case EStatModType.PercentAdd:
                        percentAdd += modifier.Value;
                        break;
                    case EStatModType.PercentMult:
                        percentMult *= 1d + modifier.Value;
                        break;
                }
            }
        }
    }
}
