namespace PvpStats
{
    // 통계에 넣을 대결을 고르는 조건 (빈 글자는 전체)
    public class StatsFilter
    {
        public string Version { get; set; } = "";
        public string Faction { get; set; } = "";
        public int MinRound { get; set; } = 1;
        public int MaxRound { get; set; } = 99;
        public int MinSamples { get; set; } = 10;   // 표본이 이보다 적은 기물은 흐리게, 산점도에서 뺀다
    }
}
