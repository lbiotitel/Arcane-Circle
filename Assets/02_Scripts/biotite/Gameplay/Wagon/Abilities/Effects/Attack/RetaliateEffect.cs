using System;
using Combat;
using Items;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 사건에서 잃은 체력의 몇 배를 적 앞줄 기물에 피해로 준다
    [Serializable]
    [MovedFrom(false, sourceClassName: "ReturnDamageEffect")]   // 에셋에 저장된 옛 이름
    public class RetaliateEffect : AbilityEffect
    {
        [SerializeField, Min(0f)] private double multiplier = 2d;   // 잃은 체력에 곱할 배율

        /// <summary>잃은 양에 배율을 곱해 적 앞줄에 준다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            double amount = context.Event.Amount * multiplier * context.Scale;
            if (amount <= 0d) return;
            DamageContext damage = new DamageContext(amount, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, context.Owner, true);
            foreach (PartBody body in context.Hostile.WagonEntity.Lineup.GetFrontRow()) body.TakeDamage(damage);
        }

        /// <summary>돌려줄 피해를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"적 앞줄에 잃은 체력의 {multiplier * scale:0.#}배 피해";
        }
    }
}
