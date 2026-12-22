using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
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
        public override void Attach(EffectAccount receiver, EffectAccount giver, double amount, WagonBoard giverBoard, WagonBoard giverRival)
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

    // 맞닿은 범위를 주변 8칸으로 넓힘
    [Serializable]
    public class WideReachPassiveEffect : PassiveEffect
    {
        public override EEffectStep Step => EEffectStep.Reach;

        /// <summary>받는 기물의 범위를 넓힌다.</summary>
        /// <param name="receiver">받는 기물의 통장</param>
        /// <param name="giver">패시브를 가진 기물의 통장</param>
        /// <param name="amount">센 개수</param>
        /// <param name="giverBoard">준 기물이 놓인 바닥판</param>
        /// <param name="giverRival">준 기물의 상대 바닥판, 대결 중이 아니면 null</param>
        public override void Attach(EffectAccount receiver, EffectAccount giver, double amount, WagonBoard giverBoard, WagonBoard giverRival)
        {
            receiver.HasWideReach = true;
        }

        /// <summary>넓어지는 범위를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "맞닿은 범위가 주변 8칸으로 넓어진다";
        }
    }

    // 맞닿은 가장 비싼 기물을 따라 함 (따라 할 기물은 EffectBank가 다른 효과보다 먼저 찾는다)
    [Serializable]
    public class CopyNeighborPassiveEffect : PassiveEffect
    {
        public override bool IsMimic => true;

        /// <summary>따라 한다고 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "맞닿은 가장 비싼 기물의 능력을 따라 한다";
        }
    }

    // 누구를 노리는지 (여러 개를 함께 켤 수 있다)
    [Flags]
    public enum EAim
    {
        None = 0,
        Weakest = 1,       // 체력이 가장 낮은 적 기물
        BackRow = 2,       // 적 뒷줄 기물
        PiecesOnly = 4,    // 적 병사를 무시하고 기물만 (병사만)
        GuardFort = 8,     // 우리 요새 앞을 지키며 다가온 적 병사만 (병사만)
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
        public override void Attach(EffectAccount receiver, EffectAccount giver, double amount, WagonBoard giverBoard, WagonBoard giverRival)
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
                EAim.Weakest => "체력이 가장 낮은 적 기물을 노린다",
                EAim.BackRow => "적 뒷줄 기물을 노린다",
                EAim.PiecesOnly => "병사가 적 병사를 무시하고 기물만 공격한다",
                EAim.GuardFort => "병사가 우리 요새 앞을 지키며 공중군도 막는다",
                _ => string.Empty,
            };
        }
    }

    // 맞닿은 포탑이 거는 상태이상을 빌려 씀
    [Serializable]
    public class BorrowStatusPassiveEffect : PassiveEffect
    {
        /// <summary>대결 시작: 맞닿은 포탑의 "명중하면 상태이상" 능력을 자기 것으로 더한다.</summary>
        /// <param name="owner">받는 기물</param>
        /// <param name="board">받는 기물이 놓인 바닥판</param>
        /// <param name="result">능력을 담을 목록 (비우지 않고 덧붙인다)</param>
        public override void CollectAbilities(PlacedPart owner, WagonBoard board, List<TriggerAbility> result)
        {
            foreach (PlacedPart part in board.Placed)
            {
                if (part.Data.Kind != EWagonPartKind.Turret || !board.IsInArea(owner, part, ENeighborArea.Adjacent)) continue;
                foreach (TriggerAbility ability in part.Data.Abilities)
                    if (ability.Trigger == ETrigger.Hit && ability.TriggerArea == ENeighborArea.Self && ability.Effects.Count > 0 && ability.Effects[0] is InflictStatusEffect) result.Add(ability);
            }
        }

        /// <summary>같이 건다고 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "맞닿은 포탑이 거는 상태이상을 같이 건다";
        }
    }

    // 판이 끝날 때마다 무작위 룬석 하나가 한 판 더 쌓임
    [Serializable]
    public class GrowRunePassiveEffect : PassiveEffect
    {
        /// <summary>판이 끝날 때: 판마다 쌓이는 룬석 하나를 골라 누적을 1 올린다.</summary>
        /// <param name="owner">패시브를 가진 기물</param>
        /// <param name="board">그 기물이 놓인 바닥판</param>
        public override void EndRound(PlacedPart owner, WagonBoard board)
        {
            List<PlacedPart> runes = new List<PlacedPart>();
            foreach (PlacedPart part in board.Placed) if (part.Data.Kind == EWagonPartKind.Rune && part.Data.CountsRounds()) runes.Add(part);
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
    }
}
