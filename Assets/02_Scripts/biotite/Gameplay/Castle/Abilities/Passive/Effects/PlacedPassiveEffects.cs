using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CastleSystem
{
    // 놓여 있는 동안 기물의 성질(배율·범위·조준·능력)을 바꾸는 특이한 효과들

    // 능력·패시브 수치 배율을 올림
    [Serializable]
    public class AbilityPowerPassiveEffect : PassiveEffect
    {
        [SerializeField, Min(0f)] private float ratio;   // 올릴 배율

        public override EEffectStep Step => EEffectStep.Power;

        /// <summary>받는 기물의 배율을 올린다.</summary>
        /// <param name="receiver">받는 기물의 통장</param>
        /// <param name="giver">패시브를 가진 기물의 통장</param>
        /// <param name="amount">센 개수</param>
        /// <param name="giverBoard">준 기물이 놓인 바닥판</param>
        /// <param name="giverRival">준 기물의 상대 바닥판, 대결 중이 아니면 null</param>
        public override void Attach(EffectAccount receiver, EffectAccount giver, double amount, CastleBoard giverBoard, CastleBoard giverRival)
        {
            receiver.Power += ratio * amount;
        }

        /// <summary>올릴 배율을 쓴다.</summary>
        /// <param name="scale">수치 배율 (배율끼리는 곱하지 않는다)</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"능력 수치 +{ratio * 100f:0.#}%";
        }
    }

    // 누구를 노리는지 (여러 개를 함께 켤 수 있다)
    [Flags]
    public enum EAim
    {
        None = 0,
        BackRow = 4,       // 적 성에 가장 가까운 병사 먼저
        GuardFort = 8,     // 우리 성 앞을 지키며 다가온 적 병사만 (병사만)
        Shooters = 16,     // 적 원거리 병사 먼저
        Weakest = 32,      // 체력이 가장 낮은 적 병사 먼저
        WithUnits = 64,    // 우리 병사가 때리는 적 먼저 (포탑만)
        Strongest = 256,   // 체력이 가장 높은 적 병사 먼저
    }

    // 포탑이나 병사가 노리는 대상을 바꿈
    [Serializable]
    public class AimPassiveEffect : PassiveEffect
    {
        [SerializeField] private EAim aim;   // 노릴 대상

        /// <summary>받는 기물의 조준을 바꾼다.</summary>
        /// <param name="receiver">받는 기물의 통장</param>
        /// <param name="giver">패시브를 가진 기물의 통장</param>
        /// <param name="amount">센 개수</param>
        /// <param name="giverBoard">준 기물이 놓인 바닥판</param>
        /// <param name="giverRival">준 기물의 상대 바닥판, 대결 중이 아니면 null</param>
        public override void Attach(EffectAccount receiver, EffectAccount giver, double amount, CastleBoard giverBoard, CastleBoard giverRival)
        {
            receiver.Aim |= aim;
        }

        /// <summary>노리는 대상을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return aim switch
            {
                EAim.BackRow => "적 뒷줄 병사를 먼저 노린다",
                EAim.GuardFort => $"병사가 처음 {UnitTargeting.GUARD_TIME:0}초 동안 우리 성 앞을 지키며 공중군도 막는다",
                EAim.Shooters => "적 원거리 병사를 먼저 노린다",
                EAim.Weakest => "체력이 가장 낮은 적을 먼저 노린다",
                EAim.WithUnits => "우리 병사가 때리는 적을 먼저 쏜다",
                EAim.Strongest => "체력이 가장 높은 적을 먼저 노린다",
                _ => string.Empty,
            };
        }
    }

    // 판이 끝날 때마다 무작위 룬석 하나가 한 판 더 쌓임
    [Serializable]
    public class GrowRunePassiveEffect : PassiveEffect
    {
        /// <summary>판이 끝날 때: 판마다 쌓이는 룬석 하나를 골라 누적을 1 올린다.</summary>
        /// <param name="owner">패시브를 가진 기물</param>
        /// <param name="board">그 기물이 놓인 바닥판</param>
        public override void EndRound(PlacedPart owner, CastleBoard board)
        {
            List<PlacedPart> runes = new List<PlacedPart>();
            foreach (PlacedPart part in board.Placed) if (part.Data.Kind == EPieceKind.Rune && part.Data.CountsRounds()) runes.Add(part);
            if (runes.Count > 0) runes[Random.Range(0, runes.Count)].Growth++;
        }

        /// <summary>누적이 오른다고 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "판마다 무작위 룬석의 누적 +1";
        }
    }

    // 놓아 둔 판마다 비싸게 팔림 (가격은 RunShop이 셈한다)
    [Serializable]
    public class SellPriceGrowthPassiveEffect : PassiveEffect
    {
        [SerializeField, Min(0f)] private float gold;   // 판마다 오를 골드

        public float Gold => gold;
        public override bool IsRoundCounted => true;

        /// <summary>오르는 가격을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"판이 지날 때마다 판매 가격 +{gold:0}";
        }

        /// <summary>지금까지 오른 가격을 쓴다.</summary>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="power">수치 배율 (가격이라 쓰지 않는다)</param>
        /// <param name="amount">센 개수 (쓰지 않는다)</param>
        /// <returns>예: "+3"</returns>
        public override string DescribeValue(PlacedPart giver, double power, double amount)
        {
            return $"+{gold * (giver.Growth - 1):0}";
        }
    }
}
