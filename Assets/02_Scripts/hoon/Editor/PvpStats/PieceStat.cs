namespace PvpStats
{
    // 기물 하나의 선택률·승률·피해 비중
    public class PieceStat
    {
        public string Id { get; }
        public int Picks { get; }           // 이 기물을 놓은 대결 수
        public int Wins { get; }            // 그중 이긴 수
        public float PickRate { get; }      // 놓은 대결 ÷ 전체 대결
        public float WinRate { get; }       // 놓았을 때 승률
        public float DamageShare { get; }   // 그 대결 우리 피해 중 이 기물 몫의 평균

        /// <summary>집계 결과를 담는다.</summary>
        /// <param name="id">기물 id</param>
        /// <param name="picks">놓은 대결 수</param>
        /// <param name="wins">이긴 수</param>
        /// <param name="total">전체 대결 수</param>
        /// <param name="damageShare">평균 피해 비중</param>
        public PieceStat(string id, int picks, int wins, int total, float damageShare)
        {
            Id = id;
            Picks = picks;
            Wins = wins;
            PickRate = total > 0 ? (float)picks / total : 0f;
            WinRate = picks > 0 ? (float)wins / picks : 0f;
            DamageShare = damageShare;
        }
    }
}
