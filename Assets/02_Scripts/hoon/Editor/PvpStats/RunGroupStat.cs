namespace PvpStats
{
    // 런 묶음 하나(종족 또는 봇 성향)의 성적: 런 수, 클리어 수·비율, 평균 트로피·판 수
    public class RunGroupStat
    {
        public string Name { get; }
        public int Runs { get; }
        public int Cleared { get; }
        public float AvgTrophies { get; }
        public float AvgRounds { get; }
        public float ClearRate => Runs > 0 ? (float)Cleared / Runs : 0f;

        /// <summary>집계한 값으로 만든다.</summary>
        /// <param name="name">종족이나 성향 이름</param>
        /// <param name="runs">런 수</param>
        /// <param name="cleared">클리어한 런 수</param>
        /// <param name="avgTrophies">평균 트로피</param>
        /// <param name="avgRounds">평균 판 수</param>
        public RunGroupStat(string name, int runs, int cleared, float avgTrophies, float avgRounds)
        {
            Name = name;
            Runs = runs;
            Cleared = cleared;
            AvgTrophies = avgTrophies;
            AvgRounds = avgRounds;
        }
    }
}
