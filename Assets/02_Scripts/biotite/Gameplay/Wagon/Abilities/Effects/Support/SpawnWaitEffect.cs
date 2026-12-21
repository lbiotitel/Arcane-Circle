using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 대상 막사의 소환 대기 시간을 줄인다
    [Serializable]
    [MovedFrom(false, sourceClassName: "HastenEffect")]   // 에셋에 저장된 옛 이름
    public class SpawnWaitEffect : AbilityEffect
    {
        [SerializeField, Min(0.1f)] private float seconds = 1f;   // 줄이거나 늘릴 소환 대기 시간 (초)
        [SerializeField] private bool onEnemy;   // 무작위 적 막사 하나의 대기 시간을 늘릴지

        public override bool ShowsTarget => true;

        /// <summary>남은 대기 시간을 줄인다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            if (onEnemy)
            {
                System.Collections.Generic.List<PartBody> foes = new System.Collections.Generic.List<PartBody>();
                foreach (PartBody body in context.Rival.Bodies) if (body.Action is Barracks && body.Hp > 0d) foes.Add(body);
                if (foes.Count > 0) context.Abilities.AddActionTime(foes[UnityEngine.Random.Range(0, foes.Count)].Part, -seconds * context.Scale);
                return;
            }
            foreach (PartBody body in context.Targets) context.Abilities.AddActionTime(body.Part, seconds * context.Scale);
        }

        /// <summary>줄이는 시간을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return onEnemy ? $"적 막사 하나의 소환 대기 시간 +{seconds * scale:0.#}초" : $"소환 대기 시간 {seconds * scale:0.#}초 단축";
        }
    }
}
