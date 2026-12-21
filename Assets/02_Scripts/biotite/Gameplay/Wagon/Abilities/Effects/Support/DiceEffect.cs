using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 주사위를 굴려 눈에 따라 다른 효과를 내고, 굴린 눈마다 주사위 사건을 알린다
    [Serializable]
    public class DiceEffect : AbilityEffect
    {
        private const int FACES = 6;

        [SerializeReference] private AbilityEffect perPip;    // 나온 눈을 곱해 내는 효과, 비워도 됨
        [SerializeReference] private AbilityEffect lowest;    // 1이 나오면 내는 효과, 비워도 됨
        [SerializeReference] private AbilityEffect highest;   // 6이 나오면 내는 효과, 비워도 됨
        [SerializeReference] private List<AbilityEffect> faces = new List<AbilityEffect>();   // 눈마다 내는 효과 (1번부터), 비워도 됨

        [SerializeField, Min(1)] private int count = 1;            // 한 번에 굴리는 주사위 수
        [SerializeField, Min(0)] private int sumAtLeast;           // 합이 이 값 이상이면 sumEffect, 0이면 안 봄
        [SerializeReference] private AbilityEffect sumEffect;   // 눈의 합이 sumAtLeast 이상이면 내는 효과
        [SerializeReference] private AbilityEffect tripleEffect;   // 모두 같은 눈이면 내는 효과
        [SerializeField, Min(1)] private int tripleRepeat = 1;     // 모두 같을 때 몇 번 낼지

        /// <summary>주사위를 굴리고 눈에 맞는 효과를 낸다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(AbilityContext context)
        {
            int sum = 0;
            int first = 0;
            bool same = true;
            for (int i = 0; i < count; i++)
            {
                int roll = Roll(context);
                sum += roll;
                if (i == 0) first = roll;
                else same &= roll == first;
                context.Events.Raise(new DuelEvent(ETrigger.DiceRolled, context.Runner.SideOf(context.Team), context.Owner, context.Position, null, roll));
                if (count > 1) continue;
                perPip?.Run(context.Times(roll));
                if (roll == 1) lowest?.Run(context);
                if (roll == FACES) highest?.Run(context);
                if (roll <= faces.Count) faces[roll - 1]?.Run(context);
            }
            if (sumAtLeast > 0 && sum >= sumAtLeast) sumEffect?.Run(context);
            if (count > 1 && same && tripleEffect != null) for (int i = 0; i < tripleRepeat; i++) tripleEffect.Run(context);
        }

        /// <summary>주사위 하나를 굴린다 (우리 편 기물에 따라 2번 굴려 높은 쪽, 1이면 다시 굴림).</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>나온 눈</returns>
        private static int Roll(AbilityContext context)
        {
            int roll = Random.Range(1, FACES + 1);
            if (context.Team.Layout.Rules.SumStat(EStatType.DiceAdvantage) > 0d) roll = Math.Max(roll, Random.Range(1, FACES + 1));
            if (roll == 1 && context.Team.Layout.Rules.SumStat(EStatType.DiceReroll) > 0d) roll = Random.Range(1, FACES + 1);
            return roll;
        }

        /// <summary>굴리는 방법과 눈마다 효과를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            List<string> parts = new List<string>();
            if (perPip != null) parts.Add($"눈 하나마다 {perPip.Line(scale)}");
            if (lowest != null) parts.Add($"1이면 {lowest.Line(scale)}");
            if (highest != null) parts.Add($"{FACES}이면 {highest.Line(scale)}");
            for (int i = 0; i < faces.Count; i++) if (faces[i] != null) parts.Add($"{i + 1}이면 {faces[i].Line(scale)}");
            if (sumEffect != null) parts.Add($"합이 {sumAtLeast} 이상이면 {sumEffect.Line(scale)}");
            if (tripleEffect != null) parts.Add($"모두 같으면 {tripleEffect.Line(scale)}{(tripleRepeat > 1 ? $" {tripleRepeat}번" : string.Empty)}");
            return $"{(count > 1 ? $"주사위 {count}개를" : "주사위를")} 굴린다: {string.Join(", ", parts)}";
        }
    }
}
