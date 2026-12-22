using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 대상 막사의 소환 대기 시간을 줄인다
    [Serializable]
    public class SpawnWaitEffect : TriggerEffect
    {
        [SerializeField, Min(0.1f)] private float seconds = 1f;   // 줄이거나 늘릴 소환 대기 시간 (초)
        [SerializeField, FormerlySerializedAs("onEnemy")] private bool isOnEnemy;   // 무작위 적 막사 하나의 대기 시간을 늘릴지

        public override bool IsTargetShown => true;

        /// <summary>남은 대기 시간을 줄인다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            if (isOnEnemy)
            {
                List<PartBody> foes = new List<PartBody>();
                foreach (PartBody body in context.Rival.Bodies) if (body.PartAction is Barracks && body.Hp > 0d) foes.Add(body);
                if (foes.Count > 0) context.TriggerList.AddActionTime(foes[Random.Range(0, foes.Count)].Part, -seconds * context.Scale);
                return;
            }
            foreach (PartBody body in context.Targets) context.TriggerList.AddActionTime(body.Part, seconds * context.Scale);
        }

        /// <summary>줄이는 시간을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return isOnEnemy ? $"적 막사 하나의 소환 대기 시간 +{seconds * scale:0.#}초" : $"소환 대기 시간 {seconds * scale:0.#}초 단축";
        }
    }
}
