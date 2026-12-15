using System.Collections.Generic;
using WagonSystem;

namespace RunSystem
{
    // 대결 한 판에서 우리 부품마다 준 피해를 모은다 (병사가 준 피해는 그 막사 몫)
    public class DuelTally
    {
        private readonly Dictionary<PlacedPart, double> damages = new Dictionary<PlacedPart, double>();

        public double Total { get; private set; }   // 준 피해 합계

        /// <summary>부품이 준 피해를 더한다.</summary>
        /// <param name="part">때린 부품</param>
        /// <param name="amount">준 피해</param>
        public void Add(PlacedPart part, double amount)
        {
            damages.TryGetValue(part, out double sum);
            damages[part] = sum + amount;
            Total += amount;
        }

        /// <summary>새 대결을 위해 비운다.</summary>
        public void Clear()
        {
            damages.Clear();
            Total = 0d;
        }

        /// <summary>부품별 피해를 많이 준 순서로 구한다.</summary>
        /// <returns>부품과 준 피해 목록</returns>
        public List<(PlacedPart part, double amount)> GetRanking()
        {
            List<(PlacedPart part, double amount)> ranking = new List<(PlacedPart part, double amount)>();
            foreach (KeyValuePair<PlacedPart, double> entry in damages) ranking.Add((entry.Key, entry.Value));
            ranking.Sort((a, b) => b.amount.CompareTo(a.amount));
            return ranking;
        }
    }
}
