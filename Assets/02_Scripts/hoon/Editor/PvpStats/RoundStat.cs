namespace PvpStats
{
    // 한 판 번호에서 한 종족의 판 수·승수
    public class RoundStat
    {
        public int Round { get; }
        public string Faction { get; }
        public int Games { get; set; }
        public int Wins { get; set; }
        public float WinRate => Games > 0 ? (float)Wins / Games : 0f;

        /// <summary>빈 칸을 만든다.</summary>
        /// <param name="round">판 번호</param>
        /// <param name="faction">종족</param>
        public RoundStat(int round, string faction)
        {
            Round = round;
            Faction = faction;
        }
    }
}
