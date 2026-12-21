using System;
using UnityEngine;

namespace WagonSystem
{
    // 사건을 일으킨 부서진 기물을 되살린다
    [Serializable]
    public class ReviveEffect : AbilityEffect
    {
        [SerializeField, Range(0.01f, 1f)] private float hpRatio = 0.5f;   // 되살아날 때 체력 비율

        public override bool TargetsSource => true;

        /// <summary>부서진 기물을 되살린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            context.Wagon.Revive(context.Source, hpRatio);
            context.Hostile.WagonStats.Refresh();   // 되살아난 기물이 적에게 거는 규칙도 다시 건다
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
