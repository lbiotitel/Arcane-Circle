using System.Collections.Generic;

namespace PvpStats
{
    // 기물 하나의 상세: 판별 선택·승률, 같이 많이 쓴 기물, 상대로 만났을 때 우리 승률
    public class PieceDetail
    {
        public string Id { get; }
        public List<RoundStat> ByRound { get; } = new List<RoundStat>();   // 판마다 놓은 대결 수(Games)·이긴 수
        public Dictionary<int, int> RoundGames { get; } = new Dictionary<int, int>();   // 판마다 전체 대결 수 (선택률 분모)
        public List<PartnerStat> Partners { get; } = new List<PartnerStat>();   // 같이 많이 놓인 기물 (많은 순)
        public int EnemyGames { get; set; }   // 상대 배치에 이 기물이 있던 대결 수
        public int EnemyWins { get; set; }    // 그중 우리가 이긴 수
        public float EnemyWinRate => EnemyGames > 0 ? (float)EnemyWins / EnemyGames : 0f;

        /// <summary>기물 id를 받는다.</summary>
        /// <param name="id">기물 id</param>
        public PieceDetail(string id)
        {
            Id = id;
        }
    }
}
