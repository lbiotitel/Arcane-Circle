using System.Collections.Generic;
using CastleSystem;

namespace RunSystem
{
    // 대결 한 판에서 우리 기물마다 준 피해를 기물이 직접 준 것과 병사가 준 것으로 나눠 모은다 (병사가 준 피해는 그 막사 몫)
    public class DuelTally
    {
        private readonly Dictionary<PlacedPart, (double piece, double unit)> damages = new Dictionary<PlacedPart, (double piece, double unit)>();

        public double Piece { get; private set; }   // 포탑·폭발처럼 기물이 직접 준 피해 합계
        public double Unit { get; private set; }    // 병사가 준 피해 합계
        public double Total => Piece + Unit;

        /// <summary>기물이 준 피해를 더한다.</summary>
        /// <param name="part">때린 기물</param>
        /// <param name="amount">준 피해</param>
        /// <param name="isFromUnit">병사가 준 피해인지, 아니면 기물이 직접 준 피해</param>
        public void Add(PlacedPart part, double amount, bool isFromUnit)
        {
            damages.TryGetValue(part, out (double piece, double unit) sum);
            if (isFromUnit)
            {
                sum.unit += amount;
                Unit += amount;
            }
            else
            {
                sum.piece += amount;
                Piece += amount;
            }
            damages[part] = sum;
        }

        /// <summary>새 대결을 위해 비운다.</summary>
        public void Clear()
        {
            damages.Clear();
            Piece = 0d;
            Unit = 0d;
        }

        /// <summary>기물별 피해를 많이 준 순서로 구한다.</summary>
        /// <returns>기물과 직접·병사 피해 목록</returns>
        public List<(PlacedPart part, double piece, double unit)> GetRanking()
        {
            List<(PlacedPart part, double piece, double unit)> ranking = new List<(PlacedPart part, double piece, double unit)>();
            foreach (KeyValuePair<PlacedPart, (double piece, double unit)> entry in damages) ranking.Add((entry.Key, entry.Value.piece, entry.Value.unit));
            ranking.Sort((a, b) => (b.piece + b.unit).CompareTo(a.piece + a.unit));
            return ranking;
        }
    }
}
