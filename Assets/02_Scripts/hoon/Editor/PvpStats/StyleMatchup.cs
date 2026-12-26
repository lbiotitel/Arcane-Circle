namespace PvpStats
{
    // 봇 성향 하나가 다른 성향을 만났을 때의 대결 수와 승률
    public class StyleMatchup
    {
        public string Style { get; }
        public string Opponent { get; }
        public int Games { get; set; }
        public int Wins { get; set; }
        public float WinRate => Games > 0 ? (float)Wins / Games : 0f;

        /// <summary>우리 성향과 상대 성향으로 만든다.</summary>
        /// <param name="style">우리 성향</param>
        /// <param name="opponent">상대 성향</param>
        public StyleMatchup(string style, string opponent)
        {
            Style = style;
            Opponent = opponent;
        }
    }
}
