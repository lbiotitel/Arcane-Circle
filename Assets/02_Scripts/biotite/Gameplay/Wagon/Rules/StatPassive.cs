using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 스탯을 올리는 효과, 성장형이면 놓은 뒤 지난 판만큼 쌓인다
    [Serializable]
    [MovedFrom(false, sourceClassName: "StatEffect")]   // 에셋에 저장된 옛 이름
    public class StatPassive : PassiveEffect
    {
        [SerializeField] private StatModifier stat;   // 올려 줄 스탯과 값
        [SerializeField] private EStatReceiver receiver;   // 기물과 그 병사 중 누가 받는지
        [SerializeField] private bool ignoresPower;   // 준 기물의 수치 배율을 곱하지 않는지 (인원·횟수·한도처럼 정해진 값)
        [SerializeField] private bool growing;   // 놓은 뒤 지난 판만큼 값이 쌓이는지
        [SerializeField] private EStatCondition condition;   // 스탯이 켜지는 조립 조건, Always면 항상

        public override bool CountsRounds => growing;

        /// <summary>받는 쪽이 맞으면 지금 주는 스탯을 더한다 (기물에게 주는 것 중 건물 몸에만 쓰는 것은 병사에게 새지 않게 뺀다).</summary>
        /// <param name="rule">이 효과를 담은 규칙</param>
        /// <param name="board">규칙을 가진 기물이 놓인 바닥판</param>
        /// <param name="rival">그 상대의 바닥판, 대결 중이 아니면 null</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <param name="toUnit">기물이 아니라 그 병사가 받을 스탯을 모으는지</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public override void CollectStats(PassiveAbility rule, WagonBoard board, WagonBoard rival, PlacedPart giver, bool toUnit, List<StatModifier> result)
        {
            if (toUnit ? receiver == EStatReceiver.Piece && AppliedPassives.IsPartStat(stat.Type) : receiver == EStatReceiver.Unit) return;
            StatModifier line = Evaluate(rule, board, rival, giver);
            if (line.Value != 0d) result.Add(line);
        }

        /// <summary>그 기물이 지금 주는 스탯을 구한다.</summary>
        /// <param name="rule">이 효과를 담은 규칙</param>
        /// <param name="board">규칙을 가진 기물이 놓인 바닥판</param>
        /// <param name="rival">그 상대의 바닥판, 대결 중이 아니면 null</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <returns>줄 스탯</returns>
        public StatModifier Evaluate(PassiveAbility rule, WagonBoard board, WagonBoard rival, PlacedPart giver)
        {
            if (!IsMet(board, rival, giver)) return new StatModifier(stat.Type, stat.ModType, 0d);
            return new StatModifier(stat.Type, stat.ModType, stat.Value * (ignoresPower ? 1d : giver.Rules.Power) * rule.GetAmount(board, giver) * (growing ? giver.Growth : 1));
        }

        /// <summary>조건이 맞는지 확인한다.</summary>
        /// <param name="board">규칙을 가진 기물이 놓인 바닥판</param>
        /// <param name="rival">그 상대의 바닥판, 대결 중이 아니면 null</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <returns>맞는지</returns>
        private bool IsMet(WagonBoard board, WagonBoard rival, PlacedPart giver)
        {
            switch (condition)
            {
                case EStatCondition.RowUnique:
                    return IsUnique(board, giver, ENeighborArea.Row);
                case EStatCondition.WagonUnique:
                    return IsUnique(board, giver, ENeighborArea.All);
                case EStatCondition.FewerThanEnemy:
                    return rival != null && CountIntact(board) < CountIntact(rival);
                case EStatCondition.MoreThanEnemy:
                    return rival != null && CountIntact(board) > CountIntact(rival);
                default:
                    return true;
            }
        }

        /// <summary>부서지지 않은 기물 수를 센다.</summary>
        /// <param name="board">바닥판</param>
        /// <returns>판자를 뺀 기물 수</returns>
        private static int CountIntact(WagonBoard board)
        {
            int count = 0;
            foreach (PlacedPart part in board.Placed) if (!part.Duel.IsBroken && part.Data.Kind != EWagonPartKind.Plank) count++;
            return count;
        }

        /// <summary>범위 안 기물이 모두 다른지 확인한다.</summary>
        /// <param name="board">바닥판</param>
        /// <param name="giver">기준 기물 (자기도 센다)</param>
        /// <param name="area">범위</param>
        /// <returns>같은 기물이 없는지</returns>
        private static bool IsUnique(WagonBoard board, PlacedPart giver, ENeighborArea area)
        {
            HashSet<WagonPartData> seen = new HashSet<WagonPartData>();
            foreach (PlacedPart part in board.Placed)
            {
                if (part.Data.Kind == EWagonPartKind.Plank || part.Duel.IsBroken || (part != giver && !PieceArea.IsInArea(giver, part, area))) continue;
                if (!seen.Add(part.Data)) return false;
            }
            return true;
        }

        /// <summary>스탯 한 줄을 쓴다 (병사만 받으면 병사라고 밝힌다).</summary>
        /// <param name="line">쓸 스탯</param>
        /// <returns>예: "병사 최대 체력 +20%"</returns>
        public string Line(StatModifier line)
        {
            return $"{(receiver == EStatReceiver.Unit ? "병사 " : string.Empty)}{EquipmentText.Line(line)}";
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
            return $"{when}{Line(new StatModifier(stat.Type, stat.ModType, stat.Value * (ignoresPower ? 1d : scale)))}{(growing ? " (판마다 누적)" : string.Empty)}";
        }
    }
}
