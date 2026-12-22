using System;

namespace PvpStats
{
    // 기물 하나의 선택률·승률·피해 비중과, 안 놓았을 때와의 승률 차·그 오차
    public class PieceStat
    {
        private const double Z95 = 1.96d;   // 95% 신뢰구간

        public string Id { get; }
        public int Picks { get; }           // 이 기물을 놓은 대결 수
        public int Wins { get; }            // 그중 이긴 수
        public float PickRate { get; }      // 놓은 대결 ÷ 전체 대결
        public float WinRate { get; }       // 놓았을 때 승률
        public float DamageShare { get; }   // 그 대결 우리 피해 중 이 기물 몫의 평균
        public int GamesWithout { get; }    // 이 기물을 쓴 적 있는 종족의 대결 중 안 놓은 대결 수
        public float WinRateWithout { get; }   // 그 대결들의 승률
        public float Lift { get; }          // 승률 차 = 놓았을 때 − 안 놓았을 때
        public float Margin { get; }        // 승률 차의 95% 오차 (±), 비교할 대결이 없으면 1

        /// <summary>집계 결과를 담고 승률 차와 오차를 구한다.</summary>
        /// <param name="id">기물 id</param>
        /// <param name="picks">놓은 대결 수</param>
        /// <param name="wins">이긴 수</param>
        /// <param name="total">전체 대결 수</param>
        /// <param name="damageShare">평균 피해 비중</param>
        /// <param name="gamesWithout">같은 종족에서 안 놓은 대결 수</param>
        /// <param name="winsWithout">그중 이긴 수</param>
        public PieceStat(string id, int picks, int wins, int total, float damageShare, int gamesWithout = 0, int winsWithout = 0)
        {
            Id = id;
            Picks = picks;
            Wins = wins;
            PickRate = total > 0 ? (float)picks / total : 0f;
            WinRate = picks > 0 ? (float)wins / picks : 0f;
            DamageShare = damageShare;
            GamesWithout = gamesWithout;
            WinRateWithout = gamesWithout > 0 ? (float)winsWithout / gamesWithout : 0f;
            Lift = gamesWithout > 0 ? WinRate - WinRateWithout : 0f;
            Margin = picks > 0 && gamesWithout > 0 ? (float)(Z95 * Math.Sqrt(Variance(WinRate, picks) + Variance(WinRateWithout, gamesWithout))) : 1f;
        }

        /// <summary>비율 추정값의 분산을 구한다.</summary>
        /// <param name="rate">비율</param>
        /// <param name="count">표본 수</param>
        /// <returns>분산</returns>
        private static double Variance(float rate, int count)
        {
            return rate * (1d - rate) / count;
        }
    }
}
