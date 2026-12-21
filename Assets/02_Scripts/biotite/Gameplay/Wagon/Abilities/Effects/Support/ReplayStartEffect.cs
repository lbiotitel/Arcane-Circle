using System;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 대상 기물의 대결 시작 능력을 다시 발동한다
    [Serializable]
    [MovedFrom(false, sourceClassName: "ReplayEffect")]   // 에셋에 저장된 옛 이름
    public class ReplayStartEffect : TriggerEffect
    {
        public override bool ShowsTarget => true;

        /// <summary>대결 시작 능력을 다시 발동한다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            context.Abilities.ReplayStart(context.Targets);
        }

        /// <summary>하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "대결 시작 효과를 다시 발동";
        }
    }
}
