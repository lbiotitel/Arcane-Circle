using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 주사위를 굴려 눈에 따라 다른 효과를 낸다
    [Serializable]
    public class DiceEffect : AbilityEffect
    {
        private const int FACES = 6;

        [SerializeReference] private AbilityEffect perPip;    // 나온 눈을 곱해 내는 효과, 비워도 됨
        [SerializeReference] private AbilityEffect lowest;    // 1이 나오면 내는 효과, 비워도 됨
        [SerializeReference] private AbilityEffect highest;   // 6이 나오면 내는 효과, 비워도 됨

        /// <summary>주사위를 굴리고 맞는 효과를 낸다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            int roll = Random.Range(1, FACES + 1);
            perPip?.Run(context.Times(roll));
            if (roll == 1) lowest?.Run(context);
            if (roll == FACES) highest?.Run(context);
        }

        /// <summary>눈마다 효과를 쓴다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string text = "주사위를 굴린다:";
            if (perPip != null) text += $" 눈 하나마다 {perPip.Line(scale)}";
            if (lowest != null) text += $" 1이면 {lowest.Line(scale)}";
            if (highest != null) text += $" {FACES}이면 {highest.Line(scale)}";
            return text;
        }
    }
}
