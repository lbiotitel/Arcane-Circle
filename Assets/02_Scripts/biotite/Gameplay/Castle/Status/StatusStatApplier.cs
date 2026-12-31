using System;
using Stats;

namespace CastleSystem
{
    // 걸린 상태이상의 스탯 변화를 대상 스탯에 걸고, 걸리거나 풀리거나 겹이 바뀔 때마다 다시 건다
    public class StatusStatApplier : IDisposable
    {
        private readonly StatusHolder holder;
        private readonly StatContainer target;
        private readonly object source = new object();   // 이 반영기가 거는 수정자의 출처

        /// <summary>상태이상 모음의 변화를 구독하고 이미 걸려 있던 것을 건다.</summary>
        /// <param name="holder">상태이상 모음</param>
        /// <param name="target">기물이나 병사의 스탯</param>
        public StatusStatApplier(StatusHolder holder, StatContainer target)
        {
            this.holder = holder;
            this.target = target;
            holder.OnChanged += Apply;
            Apply();
        }

        /// <summary>구독을 푼다.</summary>
        public void Dispose()
        {
            holder.OnChanged -= Apply;
        }

        /// <summary>걸어 둔 것을 모두 빼고 지금 걸린 상태이상을 겹과 세기만큼 다시 건다.</summary>
        private void Apply()
        {
            target.RemoveModifier(source);
            foreach (StatusInstance instance in holder.Instances)
            {
                if (!instance.IsActive) continue;
                StatusData data = instance.Data;
                foreach (StatModifier stat in data.Modifiers) target.AddModifier(new StatModifier(stat.Type, stat.ModType, stat.Value * instance.Stacks * instance.Strength), source);
                if (data.HasCombo && holder.Has(data.ComboWith)) target.AddModifier(new StatModifier(EStatType.DamageTaken, EStatModType.PercentMult, data.ComboDamageRate - 1d), source);
            }
        }
    }
}
