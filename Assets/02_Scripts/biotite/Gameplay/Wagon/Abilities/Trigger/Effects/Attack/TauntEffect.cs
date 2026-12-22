using System;
using UnityEngine;

namespace WagonSystem
{
    // 적의 다음 공격을 자기에게 끌어온다
    [Serializable]
    public class TauntEffect : TriggerEffect
    {
        [SerializeField, Min(1)] private int count = 10;   // 끌어올 공격 수

        /// <summary>적이 자기를 노리게 한다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            context.WagonController.Wagon.Lineup.Taunt(context.OwnerBody, (int)(count * context.Scale));
        }

        /// <summary>끌어올 횟수를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"적의 다음 {(int)(count * scale)}번 공격을 자기에게 끌어온다";
        }
    }
}
