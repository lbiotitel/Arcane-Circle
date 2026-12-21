using System;
using Stats;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 대상 기물이나 병사의 스탯을 올린다
    [Serializable]
    [MovedFrom(false, sourceClassName: "BoostEffect")]   // 에셋에 저장된 옛 이름
    public class StatBoostEffect : TriggerEffect
    {
        [SerializeField] private StatModifier stat;   // 대상 기물에 올려 줄 스탯과 값
        [SerializeField, Min(0f)] private float duration;   // 유지 시간 (초), 0이면 대결이 끝날 때까지
        [SerializeField] private bool wholeRun;             // 판이 끝날 때까지 남는지
        [SerializeField, Min(0f)] private double max;       // 한 대결에서 쌓을 수 있는 최대, 0이면 제한 없음

        public override bool ShowsTarget => true;

        /// <summary>대상에 강화를 걸고 전투 스탯을 다시 계산한다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            StatModifier scaled = new StatModifier(stat.Type, stat.ModType, stat.Value * context.Scale);
            if (wholeRun) foreach (PartBody body in context.Targets) body.Part.Boosts.AddRun(scaled);
            else foreach (IStatusTarget receiver in context.Receivers) receiver.Boosts.AddDuel(scaled, duration, this, max);
            context.Wagon.WagonStats.Refresh();
        }

        /// <summary>올릴 스탯과 유지되는 동안을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string span = wholeRun ? " (판 끝까지)" : duration > 0f ? $" ({duration:0.#}초)" : string.Empty;   // 표시가 없으면 대결 동안
            string limit = max > 0d ? $" (최대 {(stat.ModType == Stats.EStatModType.Flat ? $"{max:0.#}" : $"+{max * 100d:0}%")})" : string.Empty;
            return $"{EquipmentText.Line(new StatModifier(stat.Type, stat.ModType, stat.Value * scale))}{span}{limit}";
        }
    }
}
