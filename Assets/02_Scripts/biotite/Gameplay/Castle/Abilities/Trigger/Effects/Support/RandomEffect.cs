using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CastleSystem
{
    // 여러 효과 가운데 무작위로 하나를 낸다
    [Serializable]
    public class RandomEffect : TriggerEffect
    {
        [SerializeReference] private List<TriggerEffect> options = new List<TriggerEffect>();   // 이 중 무작위로 하나를 내는 효과 후보
        [SerializeField] private bool isInOrder;   // 무작위 대신 차례로 하나씩 낼지

        public override bool IsTargetShown => options.TrueForAll(option => option != null && option.IsTargetShown);   // 후보가 모두 대상에게 줄 때만

        /// <summary>효과 하나를 골라 낸다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            if (options.Count == 0) return;
            int index = isInOrder ? (context.FiredCount - 1) % options.Count : Random.Range(0, options.Count);
            options[index]?.Run(context);
        }

        /// <summary>고를 효과들을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            List<string> lines = options.ConvertAll(option => option != null ? $"{(!IsTargetShown && option.IsArmyShared ? AbilityText.ARMY : string.Empty)}{option.Line(scale)}" : string.Empty);
            return $"{options.Count}개 {(isInOrder ? "차례로" : "중 하나")}: {string.Join(" / ", lines)}";
        }
    }
}
