using System;
using UnityEngine;

namespace WagonSystem
{
    // 기물 능력이 발동했을 때 하는 일의 부모
    [Serializable]
    public abstract class AbilityEffect
    {
        [SerializeField] private AmountScale per;   // 효과 배율에 곱할 개수
        public string CountText => per.Describe();                        // 무엇마다인지 쓴 문구
        public bool CountsAdjacent => per.CountsAdjacent;                  // 맞닿은 기물을 세는지
        public bool CountsRounds => per.Source == EAmountSource.Rounds;   // 놓은 뒤 지난 판을 세는지

        /// <summary>그 이웃이 수치를 키우는 데 세어지는지 확인한다.</summary>
        /// <param name="owner">능력을 가진 기물</param>
        /// <param name="other">볼 이웃</param>
        /// <returns>세어지는지</returns>
        public bool CountsNeighbor(PlacedPart owner, PlacedPart other)
        {
            return per.CountsNeighbor(owner, other);
        }

        /// <summary>개수를 세어 배율에 곱하고 효과를 적용한다 (0개면 하지 않는다).</summary>
        /// <param name="context">발동 정보</param>
        public void Run(AbilityContext context)
        {
            double count = Count(context);
            if (count > 0d) Apply(context.Times(count));
        }

        /// <summary>개수마다인지까지 붙여 효과를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public string Line(double scale)
        {
            return CountText + Describe(scale);
        }

        /// <summary>효과를 적용한다.</summary>
        /// <param name="context">발동 정보</param>
        public abstract void Apply(AbilityContext context);

        /// <summary>기물에 쓸 효과 문구를 만든다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>예: "공격력 +5%"</returns>
        public abstract string Describe(double scale);

        /// <summary>배율에 곱할 개수를 센다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>개수</returns>
        private double Count(AbilityContext context)
        {
            switch (per.Source)
            {
                case EAmountSource.One:
                    return 1d;
                case EAmountSource.HeldGold:
                    return context.Team.Wallet != null ? per.Convert(context.Team.Wallet.Get(Currencies.ECurrencyType.Gold)) : 0d;
                case EAmountSource.LostHp:
                    return per.Convert(context.OwnerBody.MaxHp - context.OwnerBody.Hp);
                case EAmountSource.EventPower:
                    return per.Convert(context.Event.Power);
                case EAmountSource.EventPrice:
                    return context.Source != null ? per.Convert(context.Source.Data.Price) : 0d;
                case EAmountSource.BlastCount:
                    return per.Convert(context.Team.BlastCount);
                case EAmountSource.EnemyStatusCount:
                    int afflicted = 0;
                    foreach (PartBody body in context.Rival.Bodies) if (!body.Part.Duel.IsBroken && body.Status.Has(per.Status)) afflicted++;
                    return per.Convert(afflicted);
                default:
                    return per.Count(context.Team.Layout.Board, context.Owner);
            }
        }
    }
}
