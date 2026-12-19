using System.Collections.Generic;
using WagonSystem;

namespace RunSystem
{
    // 대결 한 판에서 우리 기물마다 준 피해를 공성과 대인으로 나눠 모은다 (병사가 준 피해는 그 막사 몫)
    public class DuelTally
    {
        private readonly Dictionary<PlacedPart, (double siege, double unit)> damages = new Dictionary<PlacedPart, (double siege, double unit)>();

        public double Siege { get; private set; }   // 적 기물과 요새에 준 피해 합계
        public double Unit { get; private set; }    // 적 병사에게 준 피해 합계
        public double Total => Siege + Unit;

        /// <summary>기물이 준 피해를 더한다.</summary>
        /// <param name="part">때린 기물</param>
        /// <param name="amount">준 피해</param>
        /// <param name="toUnit">적 병사에게 준 피해인지, 아니면 기물·요새</param>
        public void Add(PlacedPart part, double amount, bool toUnit)
        {
            damages.TryGetValue(part, out (double siege, double unit) sum);
            if (toUnit)
            {
                sum.unit += amount;
                Unit += amount;
            }
            else
            {
                sum.siege += amount;
                Siege += amount;
            }
            damages[part] = sum;
        }

        /// <summary>새 대결을 위해 비운다.</summary>
        public void Clear()
        {
            damages.Clear();
            Siege = 0d;
            Unit = 0d;
        }

        /// <summary>기물별 피해를 많이 준 순서로 구한다.</summary>
        /// <returns>기물과 공성·대인 피해 목록</returns>
        public List<(PlacedPart part, double siege, double unit)> GetRanking()
        {
            List<(PlacedPart part, double siege, double unit)> ranking = new List<(PlacedPart part, double siege, double unit)>();
            foreach (KeyValuePair<PlacedPart, (double siege, double unit)> entry in damages) ranking.Add((entry.Key, entry.Value.siege, entry.Value.unit));
            ranking.Sort((a, b) => (b.siege + b.unit).CompareTo(a.siege + a.unit));
            return ranking;
        }
    }
}
