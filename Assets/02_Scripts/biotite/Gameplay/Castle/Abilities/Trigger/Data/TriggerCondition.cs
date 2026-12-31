using System;
using Currencies;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CastleSystem
{
    // 능력이 발동하기 전에 확인하는 조건
    public enum EAbilityCheck
    {
        None,
        CastleHpBelow,    // 우리 성벽 체력 비율이 값보다 낮음
        MainUnit = 6,        // 막사가 부대로 내보낸 병사 (능력으로 부른 병사 제외)
        TimeOver,        // 대결이 값(초)보다 오래됨
        RollIs,          // 굴린 주사위 눈이 값과 같음
        HitsFlyer,       // 맞은 것이 떠 있는 공중군
        UnitsAlive,      // 자기가 부대로 내보낸 병사가 값 이상 살아 있음
        UnitIs,          // 사건의 병사가 정한 병사
        SummonedUnit,    // 사건의 병사가 능력으로 부른 정한 병사 (부대로 나온 병사 제외)
        LeadUnit,        // 사건의 병사가 그 막사의 살아 있는 첫 병사 (깃발병·북잡이)
        TargetHpBelow,   // 맞은 병사의 체력 비율이 값보다 낮음
        SquadBelow,      // 사건을 일으킨 막사의 부대가 시작 인원의 값(비율)보다 적게 남음
        TargetDead,      // 맞은 병사가 쓰러짐
        UnitOrder,       // 사건의 병사가 부대의 값 번째 병사 (0부터, 서로 다른 영웅)
    }

    // 능력이 발동할 추가 조건: 상태 확인, 확률, 골드 지불
    [Serializable]
    public struct TriggerCondition
    {
        [SerializeField] private EAbilityCheck check;   // 발동하기 전에 확인할 상태 (체력·시간 등), None이면 안 봄
        [ShowIf(nameof(check), EAbilityCheck.CastleHpBelow, EAbilityCheck.TimeOver, EAbilityCheck.RollIs, EAbilityCheck.UnitsAlive, EAbilityCheck.TargetHpBelow, EAbilityCheck.SquadBelow, EAbilityCheck.UnitOrder)]
        [SerializeField] private float value;   // check와 비교할 값 (체력은 비율 0~1, 시간은 초, 주사위는 눈, 병사는 명)
        [ShowIf(nameof(check), EAbilityCheck.UnitIs, EAbilityCheck.SummonedUnit)]
        [SerializeField] private UnitData unitData;             // 찾는 병사, 부른 병사를 찾을 때 비우면 누구든
        [ShowIf(nameof(check), EAbilityCheck.UnitIs, EAbilityCheck.SummonedUnit)]
        [SerializeField] private string unitName;               // 문구에 쓸 병사 이름
        [SerializeField, Range(0f, 1f)] private float chance;              // 발동할 확률, 0이면 항상
        [ShowIf(nameof(chance), 0f, Not = true)]
        [SerializeField, Range(0f, 1f)] private float chancePerNeighbor;   // 별 칸에 놓인 기물마다 더할 확률
        [SerializeField, Min(0f)] private float goldCost;                  // 발동할 때 낼 골드

        public bool IsLeadOnly => check == EAbilityCheck.LeadUnit;   // 막사를 대표해 첫 병사만 쓰는지

        /// <summary>성·자기·사건의 상태가 맞는지 확인한다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>맞는지</returns>
        public bool IsMet(TriggerContext context)
        {
            switch (check)
            {
                case EAbilityCheck.CastleHpBelow:
                    return context.CastleController.Castle.Hp < context.CastleController.Castle.MaxHp * value;
                case EAbilityCheck.HitsFlyer:
                    return context.Target is Unit flyer && flyer != null && !flyer.IsDead && flyer.IsAirborne;
                case EAbilityCheck.MainUnit:
                    return context.Target is Unit unit && unit.IsMain;
                case EAbilityCheck.UnitsAlive:
                    return context.CastleController.Army.CountMain(context.Owner) >= value;
                case EAbilityCheck.UnitIs:
                    return context.Event.Unit?.Data == unitData;
                case EAbilityCheck.SummonedUnit:
                    return context.Event.Unit is Unit summoned && (unitData == null || summoned.Data == unitData) && !summoned.IsMain;
                case EAbilityCheck.LeadUnit:
                    return context.CastleController.Army.FindLead(context.Owner) == context.Event.Unit;
                case EAbilityCheck.TargetHpBelow:
                    return context.Target is Unit victim && UnitArmy.IsFighting(victim) && victim.Hp < victim.MaxHp * value;
                case EAbilityCheck.SquadBelow:
                    return context.CastleController.Army.GetSquadRatio(context.Source) <= value;
                case EAbilityCheck.TargetDead:
                    return context.Target is Unit fallen && fallen.IsDead;
                case EAbilityCheck.UnitOrder:
                    return context.Event.Unit is Unit member && member.IsMain && member.Order == (int)value;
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
        /// <returns>예: "적 공중군이면 ", 조건이 없으면 빈 글</returns>
        public string Describe()
        {
            string text = check switch
            {
                EAbilityCheck.HitsFlyer => "적 공중군이면 ",
                EAbilityCheck.UnitsAlive => value > 1f ? $"이곳 병사 {value:0}명이 모이면 " : "이곳 병사가 살아 있으면 ",
                EAbilityCheck.UnitIs => $"{unitName}일 때 ",
                EAbilityCheck.SummonedUnit => $"{(unitData == null ? "능력으로 부른 병사" : unitName)}일 때 ",
                EAbilityCheck.TimeOver => $"{value:0}초 후 ",
                EAbilityCheck.LeadUnit => "맨 앞 병사가 ",
                EAbilityCheck.TargetHpBelow => $"적 체력이 {value * 100f:0}% 아래면 ",
                EAbilityCheck.SquadBelow => $"부대가 {value * 100f:0}% 이하로 남으면 ",
                EAbilityCheck.UnitOrder => $"{value + 1f:0}번째 병사가 ",
                EAbilityCheck.TargetDead => "그 병사가 쓰러지면 ",
                EAbilityCheck.RollIs => $"{value:0}이 나오면 ",
                _ => string.Empty,
            };
            if (chance > 0f) text += $"{chance * 100f:0}% 확률로 ";
            if (chancePerNeighbor > 0f) text += $"(★ 기물마다 +{chancePerNeighbor * 100f:0}%) ";
            if (goldCost > 0f) text += $"골드 {goldCost:0} 내고 ";
            return text;
        }

        /// <summary>체력 조건이면 언제인지 쓴다.</summary>
        /// <returns>예: "우리 체력 50% 미만", 체력 조건이 아니면 빈 글</returns>
        public string DescribeHp()
        {
            return check switch
            {
                EAbilityCheck.CastleHpBelow => $"성벽 체력 {value * 100f:0}% 미만",
                _ => string.Empty,
            };
        }
    }
}
