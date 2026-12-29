using System;
using UnityEngine;

namespace CastleSystem
{
    // 맞은 공중군을 잠시 땅으로 끌어내린다
    [Serializable]
    public class PullDownEffect : TriggerEffect
    {
        [SerializeField, Min(0f)] private float seconds = 3f;   // 끌어내릴 시간 (초)

        /// <summary>맞은 병사가 살아 있으면 끌어내린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            if (context.Target is Unit flyer && flyer != null && !flyer.IsDead) flyer.PullDown(seconds);
        }

        /// <summary>끌어내리는 시간을 쓴다 (수치 배율을 따르지 않는다).</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"{seconds:0.#}초 동안 땅으로 끌어내린다";
        }
    }
}
