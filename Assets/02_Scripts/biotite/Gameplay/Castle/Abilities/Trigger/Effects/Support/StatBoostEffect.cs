using System;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 대상 기물이나 병사의 스탯을 올린다
    [Serializable]
    public class StatBoostEffect : TriggerEffect
    {
        [SerializeField] private StatModifier stat;   // 대상 기물에 올려 줄 스탯과 값
        [SerializeField, Min(0f)] private float duration;   // 유지 시간 (초), 0이면 대결이 끝날 때까지
        [SerializeField] private bool isWholeRun;             // 게임이 끝날 때까지 남는지
        [SerializeField, Min(0f)] private double max;       // 한 대결에서 쌓을 수 있는 최대, 0이면 제한 없음

        [SerializeField] private EStatReceiver receiver;      // 막사가 받았을 때 막사와 병사 중 누가 쓰는지
        [SerializeField] private bool isGrowing;              // 놓은 뒤 지난 판만큼 값이 쌓이는지

        public override bool IsTargetShown => true;
        public override bool IsRoundCounted => isGrowing || base.IsRoundCounted;

        /// <summary>대상에 강화를 건다 (강화가 알려서 스탯은 스스로 다시 계산된다).</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            StatModifier scaled = Calculate(context.Scale, context.Owner);
            if (isWholeRun) foreach (PartBody body in context.Targets) body.Boosts.AddRunBoost(scaled);
            else foreach (IStatusTarget target in context.Receivers) target.Boosts.AddDuelBoost(scaled, duration, this, max, receiver);
        }

        /// <summary>수치 배율과 지난 판을 곱한 스탯을 구한다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <param name="owner">능력을 가진 기물</param>
        /// <returns>줄 스탯</returns>
        private StatModifier Calculate(double scale, PlacedPart owner)
        {
            return new StatModifier(stat.Type, stat.ModType, stat.Value * scale * (isGrowing ? owner.Growth : 1));
        }

        /// <summary>올릴 스탯과 유지되는 동안을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string span = isWholeRun ? " (게임 끝까지)" : duration > 0f ? $" ({duration:0.#}초)" : string.Empty;   // 표시가 없으면 대결 동안
            string limit = max > 0d ? $" (최대 {(stat.ModType == EStatModType.Flat ? $"{max:0.#}" : $"+{max * 100d:0}%")})" : string.Empty;
            string who = receiver == EStatReceiver.Unit ? "병사 " : string.Empty;
            string growth = isGrowing ? " (판마다 누적)" : string.Empty;
            return $"{who}{EquipmentText.Line(new StatModifier(stat.Type, stat.ModType, stat.Value * scale))}{span}{limit}{growth}";
        }

        /// <summary>판마다 쌓이는 강화면 지금까지 쌓인 값을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <param name="owner">능력을 가진 놓인 기물</param>
        /// <returns>예: "+9%", 쌓이지 않으면 빈 글</returns>
        public override string DescribeValue(double scale, PlacedPart owner)
        {
            return isGrowing ? EquipmentText.FormatValue(Calculate(scale, owner)) : string.Empty;
        }
    }
}
