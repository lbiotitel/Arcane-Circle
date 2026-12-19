using System;
using System.Collections.Generic;

namespace WagonSystem
{
    // 기물 하나에 지금 걸린 특수 동작 목록
    public class PartTraits
    {
        private readonly List<(TraitEffect effect, double value, PlacedPart giver)> items = new List<(TraitEffect effect, double value, PlacedPart giver)>();

        /// <summary>모두 뺀다.</summary>
        public void Clear()
        {
            items.Clear();
        }

        /// <summary>특수 동작을 건다.</summary>
        /// <param name="effect">효과</param>
        /// <param name="value">수치 배율·개수를 반영한 값</param>
        /// <param name="giver">규칙을 가진 기물</param>
        public void Add(TraitEffect effect, double value, PlacedPart giver)
        {
            items.Add((effect, value, giver));
        }

        /// <summary>그 동작이 걸렸는지 확인한다.</summary>
        /// <param name="trait">특수 동작</param>
        /// <returns>걸렸는지</returns>
        public bool Has(ETrait trait)
        {
            return items.Exists(item => item.effect.Trait == trait);
        }

        /// <summary>그 동작의 값을 모두 더한다.</summary>
        /// <param name="trait">특수 동작</param>
        /// <returns>합, 없으면 0</returns>
        public double Sum(ETrait trait)
        {
            double sum = 0d;
            foreach ((TraitEffect effect, double value, PlacedPart _) in items) if (effect.Trait == trait) sum += value;
            return sum;
        }

        /// <summary>그 동작의 최대값 중 가장 큰 것을 구한다.</summary>
        /// <param name="trait">특수 동작</param>
        /// <returns>최대값, 없으면 0</returns>
        public float Limit(ETrait trait)
        {
            float limit = 0f;
            foreach ((TraitEffect effect, double _, PlacedPart _) in items) if (effect.Trait == trait) limit = Math.Max(limit, effect.Max);
            return limit;
        }

        /// <summary>자기 말고 남은 기물 중 그 동작을 걸어 준 것을 찾는다.</summary>
        /// <param name="trait">특수 동작</param>
        /// <param name="self">받은 기물</param>
        /// <returns>걸어 준 기물, 없으면 null</returns>
        public PlacedPart FindGiver(ETrait trait, PlacedPart self)
        {
            foreach ((TraitEffect effect, double _, PlacedPart giver) in items) if (effect.Trait == trait && giver != self && !giver.IsBroken) return giver;
            return null;
        }
    }
}
