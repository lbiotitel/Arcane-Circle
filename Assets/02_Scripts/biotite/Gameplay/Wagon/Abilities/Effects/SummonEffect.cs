using System;
using UnityEngine;

namespace WagonSystem
{
    // 능력을 가진 부품 자리에서 병사를 부른다
    [Serializable]
    public class SummonEffect : AbilityEffect
    {
        [SerializeField] private BarracksCardData unitCard;   // 부를 병사의 모습·공격을 가진 막사 카드
        [SerializeField] private string unitName;             // 카드 문구에 쓸 병사 이름
        [SerializeField, Min(1)] private int count = 1;

        /// <summary>레벨에 맞는 수만큼 병사를 부른다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            context.Wagon.Summon(context.Owner, unitCard, GetCount(context.Scale));
        }

        /// <summary>병사 이름과 수를 쓴다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            int total = GetCount(scale);
            return total > 1 ? $"{unitName} {total}명 소환" : $"{unitName} 소환";
        }

        /// <summary>레벨 배율을 반영한 병사 수를 구한다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>병사 수</returns>
        private int GetCount(double scale)
        {
            return (int)(count * scale);
        }
    }
}
