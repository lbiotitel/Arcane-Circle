using System;

namespace CastleSystem
{
    // 대상 기물의 대결 시작 능력을 다시 발동한다
    [Serializable]
    public class ReplayStartEffect : TriggerEffect
    {
        public override bool IsTargetShown => true;

        /// <summary>대결 시작 능력을 다시 발동한다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            context.TriggerList.ReplayStart(context.Targets);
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
