namespace Rank
{
    // 순위표 한 줄: 한 시즌의 플레이어 RP와 기록
    public class RankEntry
    {
        public string PlayerId { get; }
        public string Nickname { get; }     // "이름#번호", 등록하지 않았으면 빈 문자열
        public int Rp { get; }
        public int BestTrophies { get; }    // 끝낸 도전 중 가장 많이 모은 트로피
        public string Faction { get; }      // 마지막으로 끝낸 도전의 종족, 없으면 빈 문자열
        public ERankTier Tier => RankRules.TierOf(Rp);

        /// <summary>순위표 한 줄을 만든다.</summary>
        /// <param name="playerId">플레이어 아이디</param>
        /// <param name="nickname">닉네임</param>
        /// <param name="rp">RP</param>
        /// <param name="bestTrophies">최고 트로피</param>
        /// <param name="faction">종족</param>
        public RankEntry(string playerId, string nickname, int rp, int bestTrophies, string faction)
        {
            PlayerId = playerId;
            Nickname = nickname ?? "";
            Rp = rp;
            BestTrophies = bestTrophies;
            Faction = faction ?? "";
        }
    }
}
