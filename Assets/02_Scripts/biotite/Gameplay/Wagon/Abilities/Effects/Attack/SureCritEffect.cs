using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 대상 포탑의 다음 몇 번 공격을 치명타로 만든다
    [Serializable]
    [MovedFrom(false, sourceClassName: "CritShotsEffect")]   // 에셋에 저장된 옛 이름
    public class SureCritEffect : TriggerEffect
    {
        [SerializeField, Min(1)] private int count = 3;   // 치명타로 만들 다음 공격 수

        public override bool ShowsTarget => true;

        /// <summary>확정 치명타를 쌓는다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (PartBody body in context.Targets) if (body.Action is Turret turret) turret.AddSureCrits((int)(count * context.Scale));
        }

        /// <summary>횟수를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"다음 {(int)(count * scale)}번 공격이 치명타";
        }
    }
}
