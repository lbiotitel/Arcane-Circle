using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;
using UnityEngine.Serialization;

namespace WagonSystem
{
    // 스탯 패시브가 켜지는 조건
    public enum EStatCondition
    {
        Always,
        RowUnique,         // 같은 줄에 같은 기물이 없음
        WagonUnique,       // 마차에 같은 기물이 없음
        FewerThanEnemy,    // 남은 기물이 적보다 적음
        MoreThanEnemy,     // 남은 기물이 적보다 많음
    }

    // 스탯 패시브를 받는 쪽
    public enum EStatReceiver
    {
        Piece,   // 기물, 막사가 받은 공격력처럼 건물이 쓰지 않는 스탯은 병사가 쓴다
        Unit,    // 그 기물이 부르는 병사
        Both,    // 기물과 병사 둘 다
    }

    // 스탯을 올리는 효과, 성장형이면 놓은 뒤 지난 판만큼 쌓인다
    [Serializable]
    public class StatPassive : PassiveEffect
    {
        [SerializeField] private StatModifier stat;   // 올려 줄 스탯과 값
        [SerializeField] private EStatReceiver receiver;   // 기물과 그 병사 중 누가 받는지
        [SerializeField, FormerlySerializedAs("ignoresPower")] private bool isPowerIgnored;   // 준 기물의 수치 배율을 곱하지 않는지 (인원·횟수·한도처럼 정해진 값)
        [SerializeField, FormerlySerializedAs("growing")] private bool isGrowing;   // 놓은 뒤 지난 판만큼 값이 쌓이는지
        [SerializeField] private EStatCondition condition;   // 스탯이 켜지는 조립 조건, Always면 항상

        public override bool IsRoundCounted => isGrowing;

        /// <summary>받는 쪽이 맞으면 지금 주는 스탯을 더한다 (기물에게 주는 것 중 건물 몸에만 쓰는 것은 병사에게 새지 않게 뺀다).</summary>
        /// <param name="passive">이 효과를 담은 패시브</param>
        /// <param name="board">패시브를 가진 기물이 놓인 바닥판</param>
        /// <param name="rival">그 상대의 바닥판, 대결 중이 아니면 null</param>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="isForUnit">기물이 아니라 그 병사가 받을 스탯을 모으는지</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public override void CollectStats(PassiveAbility passive, WagonBoard board, WagonBoard rival, PlacedPart giver, bool isForUnit, List<StatModifier> result)
        {
            if (isForUnit ? receiver == EStatReceiver.Piece && StatRoute.StaysOnPiece(stat.Type) : receiver == EStatReceiver.Unit) return;
            StatModifier line = Evaluate(passive, board, rival, giver);
            if (line.Value != 0d) result.Add(line);
        }

        /// <summary>그 기물이 지금 주는 스탯을 구한다.</summary>
        /// <param name="passive">이 효과를 담은 패시브</param>
        /// <param name="board">패시브를 가진 기물이 놓인 바닥판</param>
        /// <param name="rival">그 상대의 바닥판, 대결 중이 아니면 null</param>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <returns>줄 스탯</returns>
        public StatModifier Evaluate(PassiveAbility passive, WagonBoard board, WagonBoard rival, PlacedPart giver)
        {
            if (!IsMet(board, rival, giver)) return new StatModifier(stat.Type, stat.ModType, 0d);
            return new StatModifier(stat.Type, stat.ModType, stat.Value * (isPowerIgnored ? 1d : board.EffectBank.Of(giver).Power) * passive.GetAmount(board, giver) * (isGrowing ? giver.Growth : 1));
        }

        /// <summary>조건이 맞는지 확인한다.</summary>
        /// <param name="board">패시브를 가진 기물이 놓인 바닥판</param>
        /// <param name="rival">그 상대의 바닥판, 대결 중이 아니면 null</param>
        /// <param name="giver">패시브를 가진 기물</param>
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
                    return rival != null && board.CountIntact() < rival.CountIntact();
                case EStatCondition.MoreThanEnemy:
                    return rival != null && board.CountIntact() > rival.CountIntact();
                default:
                    return true;
            }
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
                if (!part.IsIntact || (part != giver && !board.IsInArea(giver, part, area))) continue;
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
            return $"{when}{Line(new StatModifier(stat.Type, stat.ModType, stat.Value * (isPowerIgnored ? 1d : scale)))}{(isGrowing ? " (판마다 누적)" : string.Empty)}";
        }
    }
}
