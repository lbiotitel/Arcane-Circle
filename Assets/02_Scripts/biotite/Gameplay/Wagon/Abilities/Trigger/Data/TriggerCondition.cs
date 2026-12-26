using System;
using Currencies;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 능력이 발동하기 전에 확인하는 조건
    public enum EAbilityCheck
    {
        None,
        WagonHpBelow,    // 마차 체력 비율이 값보다 낮음
        OwnerHpBelow,    // 자기 체력 비율이 값보다 낮음
        EnergyBelow,     // 행동력이 값보다 적음
        EnergyAtLeast,   // 행동력이 값 이상
        HitsPart,        // 맞은 것이 병사가 아니라 기물
        MainUnit,        // 막사가 부대로 내보낸 병사 (능력으로 부른 병사 제외)
        TimeOver,        // 대결이 값(초)보다 오래됨
        RollIs,          // 굴린 주사위 눈이 값과 같음
        HitsFlyer,       // 맞은 것이 떠 있는 공중군
        UnitsAlive,      // 자기가 부대로 내보낸 병사가 값 이상 살아 있음
        UnitIs,          // 사건의 병사가 그 막사의 병사
        SummonedUnit,    // 사건의 병사가 능력으로 부른 그 막사의 병사 (부대로 나온 병사 제외)
    }

    // 능력이 발동할 추가 조건: 상태 확인, 확률, 골드 지불
    [Serializable]
    public struct TriggerCondition
    {
        [SerializeField] private EAbilityCheck check;   // 발동하기 전에 확인할 상태 (체력·행동력·시간 등), None이면 안 봄
        [ShowIf(nameof(check), EAbilityCheck.WagonHpBelow, EAbilityCheck.OwnerHpBelow, EAbilityCheck.EnergyBelow, EAbilityCheck.EnergyAtLeast, EAbilityCheck.TimeOver, EAbilityCheck.RollIs, EAbilityCheck.UnitsAlive)]
        [SerializeField] private float value;   // check와 비교할 값 (체력은 비율 0~1, 시간은 초, 주사위는 눈, 병사는 명)
        [ShowIf(nameof(check), EAbilityCheck.UnitIs, EAbilityCheck.SummonedUnit)]
        [SerializeField] private BarracksPieceData unitPiece;   // 찾는 병사를 가진 막사 기물
        [ShowIf(nameof(check), EAbilityCheck.UnitIs, EAbilityCheck.SummonedUnit)]
        [SerializeField] private string unitName;               // 문구에 쓸 병사 이름
        [SerializeField, Range(0f, 1f)] private float chance;              // 발동할 확률, 0이면 항상
        [ShowIf(nameof(chance), 0f, Not = true)]
        [SerializeField, Range(0f, 1f)] private float chancePerNeighbor;   // 별 칸에 놓인 기물마다 더할 확률
        [SerializeField, Min(0f)] private float goldCost;                  // 발동할 때 낼 골드

        /// <summary>마차·자기·사건의 상태가 맞는지 확인한다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>맞는지</returns>
        public bool IsMet(TriggerContext context)
        {
            switch (check)
            {
                case EAbilityCheck.WagonHpBelow:
                    return context.WagonController.Wagon.Hp < context.WagonController.Wagon.MaxHp * value;
                case EAbilityCheck.OwnerHpBelow:
                    return context.OwnerBody.HpRatio < value;
                case EAbilityCheck.EnergyBelow:
                    return context.WagonController.Wagon.Energy.Current < value;
                case EAbilityCheck.EnergyAtLeast:
                    return context.WagonController.Wagon.Energy.Current >= value;
                case EAbilityCheck.HitsPart:
                    return context.Target is PartBody;
                case EAbilityCheck.HitsFlyer:
                    return context.Target is Unit flyer && flyer != null && !flyer.IsDead && flyer.IsAirborne;
                case EAbilityCheck.MainUnit:
                    return context.Target is Unit unit && unit.IsMain;
                case EAbilityCheck.UnitsAlive:
                    return context.WagonController.Army.CountMain(context.Owner) >= value;
                case EAbilityCheck.UnitIs:
                    return context.Event.Unit?.Piece == unitPiece;
                case EAbilityCheck.SummonedUnit:
                    return context.Event.Unit is Unit summoned && summoned.Piece == unitPiece && !summoned.IsMain;
                case EAbilityCheck.TimeOver:
                    return context.Clock >= value;
                case EAbilityCheck.RollIs:
                    return Math.Abs(context.Event.Amount - value) < 0.01d;
                default:
                    return true;
            }
        }

        /// <summary>확률을 굴리고 골드를 낸다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>발동해도 되는지</returns>
        public bool TryPay(TriggerContext context)
        {
            double luck = context.Owner != null ? context.OwnerAccount.Get(EStatType.ChanceBonus) : 0d;
            if (chance > 0f && Random.value >= chance + chancePerNeighbor * context.Team.Layout.Board.CountStarred(context.Owner) + luck) return false;
            return goldCost <= 0f || (context.Team.Wallet != null && context.Team.Wallet.TrySpend(ECurrencyType.Gold, goldCost));
        }

        /// <summary>조건을 쓴다 (체력 조건은 언제인지로 따로 쓴다).</summary>
        /// <returns>예: "행동력 3 미만이면 ", 조건이 없으면 빈 글</returns>
        public string Describe()
        {
            string text = check switch
            {
                EAbilityCheck.EnergyBelow => $"행동력 {value:0.#} 미만이면 ",
                EAbilityCheck.EnergyAtLeast => $"행동력 {value:0.#} 이상이면 ",
                EAbilityCheck.HitsPart => "기물 명중 시 ",
                EAbilityCheck.HitsFlyer => "적 공중군이면 ",
                EAbilityCheck.UnitsAlive => value > 1f ? $"이곳 병사 {value:0}명이 모이면 " : "이곳 병사가 살아 있으면 ",
                EAbilityCheck.UnitIs => $"{unitName}일 때 ",
                EAbilityCheck.SummonedUnit => $"{unitName}일 때 ",
                EAbilityCheck.TimeOver => $"{value:0}초 후 ",
                EAbilityCheck.RollIs => $"{value:0}이 나오면 ",
                _ => string.Empty,
            };
            if (chance > 0f) text += $"{chance * 100f:0}% 확률로 ";
            if (chancePerNeighbor > 0f) text += $"(★ 기물마다 +{chancePerNeighbor * 100f:0}%) ";
            if (goldCost > 0f) text += $"골드 {goldCost:0} 내고 ";
            return text;
        }

        /// <summary>체력 조건이면 언제인지 쓴다.</summary>
        /// <returns>예: "마차 체력 50% 미만", 체력 조건이 아니면 빈 글</returns>
        public string DescribeHp()
        {
            return check switch
            {
                EAbilityCheck.WagonHpBelow => $"마차 체력 {value * 100f:0}% 미만",
                EAbilityCheck.OwnerHpBelow => $"자기 체력 {value * 100f:0}% 미만",
                _ => string.Empty,
            };
        }
    }
}
