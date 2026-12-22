namespace PvpStats
{
    // 어떤 기물과 같이 놓인 다른 기물 하나의 대결 수·승률
    public class PartnerStat
    {
        public string Id { get; }
        public int Games { get; }   // 둘이 같이 놓인 대결 수
        public int Wins { get; }
        public float WinRate => Games > 0 ? (float)Wins / Games : 0f;

        /// <summary>같이 놓인 결과를 담는다.</summary>
        /// <param name="id">같이 놓인 기물 id</param>
        /// <param name="games">같이 놓인 대결 수</param>
        /// <param name="wins">그중 이긴 수</param>
        public PartnerStat(string id, int games, int wins)
        {
            Id = id;
            Games = games;
            Wins = wins;
        }
    }
}
