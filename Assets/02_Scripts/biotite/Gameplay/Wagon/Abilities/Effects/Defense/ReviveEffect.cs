using System;
using UnityEngine;

namespace WagonSystem
{
    // 사건을 일으킨 부서진 기물을 되살린다
    [Serializable]
    public class ReviveEffect : TriggerEffect
    {
        [SerializeField, Range(0.01f, 1f)] private float hpRatio = 0.5f;   // 되살아날 때 체력 비율

        public override bool IsSourceTargeted => true;

        /// <summary>부서진 기물을 되살린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            context.WagonController.Wagon.TryRevivePart(context.Source, hpRatio);
        }

        /// <summary>되살아날 때 체력을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"그 기물을 체력 {hpRatio * 100f:0}%로 되살림";
        }
    }
}
