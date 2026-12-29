using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 스탯 패시브가 켜지는 조건
    public enum EStatCondition
    {
        Always,
        StarUnique,        // 별 칸에 놓인 기물과 자기 중에 같은 기물이 없음
        CastleUnique,       // 성에 같은 기물이 없음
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
    public class StatPassiveEffect : PassiveEffect
    {
        [SerializeField] private StatModifier stat;   // 올려 줄 스탯과 값
        [SerializeField] private EStatReceiver receiver;   // 기물과 그 병사 중 누가 받는지
        [SerializeField] private bool isPowerIgnored;   // 준 기물의 수치 배율을 곱하지 않는지 (인원·횟수·한도처럼 정해진 값)
        [SerializeField] private bool isGrowing;   // 놓은 뒤 지난 판만큼 값이 쌓이는지
        [SerializeField] private EStatCondition condition;   // 스탯이 켜지는 조립 조건, Always면 항상

        public override bool IsRoundCounted => isGrowing;
        public bool IsForPiece => receiver != EStatReceiver.Unit;                                             // 기물이 받는지
        public bool IsForUnit => receiver != EStatReceiver.Piece || !StatRoute.StaysOnPiece(stat.Type);   // 병사가 받는지 (기물에게 주는 것 중 건물 몸에만 쓰는 것은 빠진다)

        /// <summary>조건이 맞으면 줄 값을 계산해 받는 기물의 통장에 적는다.</summary>
        /// <param name="receiver">받는 기물의 통장</param>
        /// <param name="giver">패시브를 가진 기물의 통장</param>
        /// <param name="amount">센 개수</param>
        /// <param name="giverBoard">준 기물이 놓인 바닥판</param>
        /// <param name="giverRival">준 기물의 상대 바닥판, 대결 중이 아니면 null</param>
        public override void Attach(EffectAccount receiver, EffectAccount giver, double amount, CastleBoard giverBoard, CastleBoard giverRival)
        {
            if (!IsMet(giverBoard, giverRival, giver.Part)) return;
            StatModifier given = Calculate(giver.Part, giver.Power, amount);
            if (given.Value != 0d) receiver.AddStat(this, giver.Part, given);
        }

        /// <summary>수치 배율·센 개수·지난 판을 모두 곱한 스탯을 구한다.</summary>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="power">수치 배율</param>
        /// <param name="amount">센 개수</param>
        /// <returns>줄 스탯</returns>
        private StatModifier Calculate(PlacedPart giver, double power, double amount)
        {
            return new StatModifier(stat.Type, stat.ModType, stat.Value * (isPowerIgnored ? 1d : power) * amount * (isGrowing ? giver.Growth : 1));
        }

        /// <summary>조건이 맞는지 확인한다.</summary>
        /// <param name="board">패시브를 가진 기물이 놓인 바닥판</param>
        /// <param name="rival">그 상대의 바닥판, 대결 중이 아니면 null</param>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <returns>맞는지</returns>
        private bool IsMet(CastleBoard board, CastleBoard rival, PlacedPart giver)
        {
            switch (condition)
            {
                case EStatCondition.StarUnique:
                    return IsUnique(board, giver, ENeighborArea.Star);
                case EStatCondition.CastleUnique:
                    return IsUnique(board, giver, ENeighborArea.All);
                case EStatCondition.FewerThanEnemy:
                    return rival != null && board.CountPieces() < rival.CountPieces();
                case EStatCondition.MoreThanEnemy:
                    return rival != null && board.CountPieces() > rival.CountPieces();
                default:
                    return true;
            }
        }

        /// <summary>범위 안 기물이 모두 다른지 확인한다.</summary>
        /// <param name="board">바닥판</param>
        /// <param name="giver">기준 기물 (자기도 센다)</param>
        /// <param name="area">범위</param>
        /// <returns>같은 기물이 없는지</returns>
        private static bool IsUnique(CastleBoard board, PlacedPart giver, ENeighborArea area)
        {
            HashSet<PieceData> seen = new HashSet<PieceData>();
            foreach (PlacedPart part in board.Placed)
            {
                if (part.Data.IsPlank || (part != giver && !board.IsInArea(giver, part, area))) continue;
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
                EStatCondition.StarUnique => "★ 기물이 모두 다르면 ",
                EStatCondition.CastleUnique => "성 기물이 모두 다르면 ",
                EStatCondition.FewerThanEnemy => "적보다 기물이 적으면 ",
                EStatCondition.MoreThanEnemy => "적보다 기물이 많으면 ",
                _ => string.Empty,
            };
            return $"{when}{Line(new StatModifier(stat.Type, stat.ModType, stat.Value * (isPowerIgnored ? 1d : scale)))}{(isGrowing ? " (판마다 누적)" : string.Empty)}";
        }

        /// <summary>대결에서 주는 것과 같은 계산으로 지금 값만 쓴다.</summary>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="power">수치 배율</param>
        /// <param name="amount">센 개수</param>
        /// <returns>예: "+30%"</returns>
        public override string DescribeValue(PlacedPart giver, double power, double amount)
        {
            return EquipmentText.FormatValue(Calculate(giver, power, amount));
        }
    }
}
