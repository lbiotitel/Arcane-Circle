using System;
using UnityEngine;

namespace WagonSystem
{
    // 대상 부품의 스탯을 올린다
    [Serializable]
    public class BoostEffect : AbilityEffect
    {
        [SerializeField] private EquipmentStat stat;
        [SerializeField, Min(0f)] private float duration;   // 유지 시간 (초), 0이면 대결이 끝날 때까지
        [SerializeField] private bool wholeRun;             // 판이 끝날 때까지 남는지

        /// <summary>대상에 강화를 걸고 전투 스탯을 다시 계산한다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            EquipmentStat scaled = Scale(context.Scale);
            foreach (PlacedPart part in context.Targets)
            {
                if (wholeRun) part.Boosts.AddRun(scaled);
                else part.Boosts.AddDuel(scaled, duration);
            }
            context.Wagon.RefreshStats();
        }

        /// <summary>올릴 스탯과 유지되는 동안을 쓴다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string span = wholeRun ? " (판 끝까지)" : duration > 0f ? $" ({duration:0.#}초)" : string.Empty;
            return $"{EquipmentText.Line(Scale(scale))}{span}";
        }

        /// <summary>레벨 배율을 곱한 스탯을 만든다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>걸 스탯</returns>
        private EquipmentStat Scale(double scale)
        {
            return new EquipmentStat(stat.Type, stat.ModType, stat.Value * scale);
        }
    }
}
