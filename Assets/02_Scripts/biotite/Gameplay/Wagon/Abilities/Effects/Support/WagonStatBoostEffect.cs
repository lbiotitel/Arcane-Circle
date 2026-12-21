using System;
using Stats;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 우리나 적 마차의 스탯(최대 행동력 등)을 바꾼다
    [Serializable]
    [MovedFrom(false, sourceClassName: "WagonBoostEffect")]   // 에셋에 저장된 옛 이름
    public class WagonStatBoostEffect : AbilityEffect
    {
        [SerializeField] private StatModifier stat;   // 마차에 걸 스탯과 값
        [SerializeField, Min(0f)] private float duration;   // 유지 시간 (초), 0이면 대결이 끝날 때까지
        [SerializeField] private bool wholeRun;             // 이 기물이 있는 동안 판이 끝날 때까지 남는지
        [SerializeField] private bool toEnemy;   // 우리 대신 적 마차에 걸지

        /// <summary>마차에 강화를 걸고 스탯을 다시 계산한다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            StatModifier scaled = new StatModifier(stat.Type, stat.ModType, stat.Value * context.Scale);
            RunnerWagon wagon = toEnemy ? context.Hostile : context.Wagon;
            if (wholeRun) context.Owner.Boosts.AddRun(scaled);
            wagon.WagonStats.Boosts.AddDuel(scaled, duration, this);
            wagon.WagonStats.Refresh();
        }

        /// <summary>누구의 무슨 스탯인지 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string span = wholeRun ? " (판 끝까지)" : duration > 0f ? $" ({duration:0.#}초)" : string.Empty;
            return $"{(toEnemy ? "적 " : string.Empty)}{EquipmentText.Line(new StatModifier(stat.Type, stat.ModType, stat.Value * scale))}{span}";
        }
    }
}
