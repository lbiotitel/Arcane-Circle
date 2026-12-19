using System;
using UnityEngine;

namespace WagonSystem
{
    // 행동력을 채우거나 적에게서 없애거나 빼앗는다
    [Serializable]
    public class EnergyEffect : AbilityEffect
    {
        // 행동력을 다루는 방법
        private enum EMode
        {
            Gain,    // 채움
            Drain,   // 적에게서 없앰
            Steal,   // 적에게서 빼앗아 채움
            Empty,   // 우리 행동력을 모두 씀
        }

        [SerializeField] private EMode mode;   // 행동력을 채울지, 없앨지, 빼앗을지, 모두 쓸지
        [SerializeField, Min(0f)] private double amount = 1d;   // 바꿀 행동력 양 (모두 쓸 때는 안 봄)

        /// <summary>행동력을 바꾼다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            EnergyPool ours = context.Wagon.WagonEntity.Energy;
            double value = amount * context.Scale;
            if (mode == EMode.Gain) ours.Gain(value);
            else if (mode == EMode.Empty) ours.Drain(ours.Current);
            else
            {
                double drained = context.Hostile.WagonEntity.Energy.Drain(value);
                if (mode == EMode.Steal) ours.Gain(drained);
            }
        }

        /// <summary>무엇을 얼마나 하는지 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return mode switch
            {
                EMode.Gain => $"행동력 {amount * scale:0.#} 회복",
                EMode.Drain => $"적 행동력 {amount * scale:0.#} 제거",
                EMode.Steal => $"적 행동력 {amount * scale:0.#} 빼앗음",
                _ => "행동력을 모두 씀",
            };
        }
    }
}
