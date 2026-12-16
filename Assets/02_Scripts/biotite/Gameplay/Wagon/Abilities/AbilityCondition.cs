using System;
using Currencies;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 능력이 발동할 추가 조건: 상태 확인, 확률, 골드 지불
    [Serializable]
    public struct AbilityCondition
    {
        [SerializeField] private EAbilityCheck check;
        [SerializeField] private float value;
        [SerializeField, Range(0f, 1f)] private float chance;              // 발동할 확률, 0이면 항상
        [SerializeField, Range(0f, 1f)] private float chancePerNeighbor;   // 맞닿은 기물마다 더할 확률
        [SerializeField, Min(0f)] private float goldCost;                  // 발동할 때 낼 골드

        /// <summary>마차·자기·사건의 상태가 맞는지 확인한다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>맞는지</returns>
        public bool IsMet(AbilityContext context)
        {
            switch (check)
            {
                case EAbilityCheck.WagonHpBelow:
                    return context.Wagon.WagonEntity.Hp < context.Wagon.WagonEntity.MaxHp * value;
                case EAbilityCheck.OwnerHpBelow:
                    return context.OwnerBody.HpRatio < value;
                case EAbilityCheck.EnergyBelow:
                    return context.Wagon.WagonEntity.Energy.Current < value;
                case EAbilityCheck.EnergyAtLeast:
                    return context.Wagon.WagonEntity.Energy.Current >= value;
                case EAbilityCheck.HitsPart:
                    return context.Target is RunnerPart;
                case EAbilityCheck.MainUnit:
                    return context.Target is RunnerEscort escort && escort.IsMain;
                case EAbilityCheck.TimeOver:
                    return context.Runner.Clock >= value;
                default:
                    return true;
            }
        }

        /// <summary>확률을 굴리고 골드를 낸다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>발동해도 되는지</returns>
        public bool TryPay(AbilityContext context)
        {
            if (chance > 0f && Random.value >= chance + chancePerNeighbor * CountNeighbors(context)) return false;
            return goldCost <= 0f || (context.Team.Wallet != null && context.Team.Wallet.TrySpend(ECurrencyType.Gold, goldCost));
        }

        /// <summary>능력을 가진 기물에 맞닿은 남은 기물을 센다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>기물 수</returns>
        private static int CountNeighbors(AbilityContext context)
        {
            int count = 0;
            foreach (RunnerPart body in context.Team.Bodies) if (!body.Part.IsBroken && WagonLayout.IsInArea(context.Owner, body.Part, ENeighborArea.Adjacent)) count++;
            return count;
        }

        /// <summary>조건을 쓴다 (체력 조건은 언제인지로 따로 쓴다).</summary>
        /// <returns>예: "행동력이 3보다 적으면 ", 조건이 없으면 빈 글</returns>
        public string Describe()
        {
            string text = check switch
            {
                EAbilityCheck.EnergyBelow => $"행동력이 {value:0.#}보다 적으면 ",
                EAbilityCheck.EnergyAtLeast => $"행동력이 {value:0.#} 이상이면 ",
                EAbilityCheck.HitsPart => "기물을 맞히면 ",
                EAbilityCheck.TimeOver => $"대결 {value:0}초가 지나면 ",
                _ => string.Empty,
            };
            if (chance > 0f) text += $"{chance * 100f:0}% 확률로 ";
            if (chancePerNeighbor > 0f) text += $"(맞닿은 기물마다 +{chancePerNeighbor * 100f:0}%) ";
            if (goldCost > 0f) text += $"골드 {goldCost:0} 내고 ";
            return text;
        }

        /// <summary>체력 조건이면 언제인지 쓴다.</summary>
        /// <returns>예: "마차 체력이 50% 아래가 되면", 체력 조건이 아니면 빈 글</returns>
        public string DescribeHp()
        {
            return check switch
            {
                EAbilityCheck.WagonHpBelow => $"마차 체력이 {value * 100f:0}% 아래가 되면",
                EAbilityCheck.OwnerHpBelow => $"자기 체력이 {value * 100f:0}% 아래가 되면",
                _ => string.Empty,
            };
        }
    }
}
