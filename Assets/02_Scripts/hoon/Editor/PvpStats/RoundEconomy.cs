namespace PvpStats
{
    // 판 번호 하나의 평균 경제·배치: 시작·사용·남김 골드, 다시 뽑기, 합체, 빈 칸, 배치 점수, 승률
    public class RoundEconomy
    {
        public int Round { get; }
        public int Samples { get; set; }
        public double GoldStart { get; set; }
        public double GoldSpent { get; set; }
        public double GoldLeft { get; set; }
        public float Rerolls { get; set; }
        public float Sold { get; set; }
        public float Fusions { get; set; }
        public float CellsFree { get; set; }
        public double BoardScore { get; set; }
        public float WinRate { get; set; }

        /// <summary>판 번호로 만든다 (값은 합을 넣은 뒤 Average로 나눈다).</summary>
        /// <param name="round">판</param>
        public RoundEconomy(int round)
        {
            Round = round;
        }

        /// <summary>쌓은 합을 표본 수로 나눠 평균으로 바꾼다.</summary>
        public void Average()
        {
            if (Samples == 0)
            {
                return;
            }
            GoldStart /= Samples;
            GoldSpent /= Samples;
            GoldLeft /= Samples;
            Rerolls /= Samples;
            Sold /= Samples;
            Fusions /= Samples;
            CellsFree /= Samples;
            BoardScore /= Samples;
            WinRate /= Samples;
        }
    }
}
