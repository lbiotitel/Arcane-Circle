using System;
using UnityEngine;

namespace WagonSystem
{
    // 범위 안 기물마다 스탯을 올리는 규칙, 성장형이면 놓은 뒤 지난 판만큼 쌓인다
    [Serializable]
    public class StatRule : PieceRule
    {
        [SerializeField] private EquipmentStat stat;   // 범위 안 기물에 올려 줄 스탯과 값
        [SerializeField] private bool growing;   // 놓은 뒤 지난 판만큼 값이 쌓이는지
        [SerializeField] private EStatCondition condition;   // 스탯이 켜지는 조립 조건, Always면 항상

        public EquipmentStat Stat => stat;
        public bool Growing => growing;
        public override bool CountsRounds => growing || base.CountsRounds;

        /// <summary>그 기물이 지금 주는 스탯을 구한다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <returns>줄 스탯</returns>
        public EquipmentStat Evaluate(WagonLayout layout, PlacedPart giver)
        {
            if (!IsMet(layout, giver)) return new EquipmentStat(stat.Type, stat.ModType, 0d);
            return new EquipmentStat(stat.Type, stat.ModType, stat.Value * giver.Power * Per.Count(layout, giver) * (growing ? giver.Growth : 1));
        }

        /// <summary>조건이 맞는지 확인한다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <returns>맞는지</returns>
        private bool IsMet(WagonLayout layout, PlacedPart giver)
        {
            switch (condition)
            {
                case EStatCondition.RowUnique:
                    return layout.IsUnique(giver, ENeighborArea.Row);
                case EStatCondition.WagonUnique:
                    return layout.IsUnique(giver, ENeighborArea.All);
                case EStatCondition.FewerThanEnemy:
                    return layout.Rival != null && layout.CountIntact() < layout.Rival.CountIntact();
                case EStatCondition.MoreThanEnemy:
                    return layout.Rival != null && layout.CountIntact() > layout.Rival.CountIntact();
                default:
                    return true;
            }
        }

        /// <summary>조건과 스탯을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string when = condition switch
            {
                EStatCondition.RowUnique => "같은 줄 기물이 모두 다르면 ",
                EStatCondition.WagonUnique => "마차 기물이 모두 다르면 ",
                EStatCondition.FewerThanEnemy => "적보다 기물이 적으면 ",
                EStatCondition.MoreThanEnemy => "적보다 기물이 많으면 ",
                _ => string.Empty,
            };
            return $"{when}{Per.Describe()}{EquipmentText.Line(new EquipmentStat(stat.Type, stat.ModType, stat.Value * scale))}{(growing ? " (판마다 누적)" : string.Empty)}";
        }
    }
}
