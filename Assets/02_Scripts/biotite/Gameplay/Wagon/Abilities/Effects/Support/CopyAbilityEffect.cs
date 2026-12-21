using System;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 사건을 일으킨 기물(부서진 적 기물)의 능력을 대결이 끝날 때까지 가져와 쓴다
    [Serializable]
    [MovedFrom(false, sourceClassName: "InheritEffect")]   // 에셋에 저장된 옛 이름
    public class CopyAbilityEffect : AbilityEffect
    {
        /// <summary>그 기물의 능력을 이어받는다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            if (context.Source != null && context.Owner != null) context.Abilities.Copy(context.Team, context.Owner, context.Source, 1d);
        }

        /// <summary>문구를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "그 기물의 능력을 대결이 끝날 때까지 쓴다";
        }
    }
}
