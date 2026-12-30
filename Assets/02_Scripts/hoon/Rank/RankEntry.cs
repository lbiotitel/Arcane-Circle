using System;
using UnityEngine;

namespace Rank
{
    // 순위표 한 줄: 한 시즌의 플레이어 RP와 기록
    [Serializable]
    public class RankEntry
    {
        [SerializeField] private string playerId;
        [SerializeField] private string nickname;
        [SerializeField] private int rp;
        [SerializeField] private int bestTrophies;
        [SerializeField] private string faction;

        public string PlayerId => playerId;
        public string Nickname => nickname;     // "이름#번호", 등록하지 않았으면 빈 문자열
        public int Rp => rp;
        public int BestTrophies => bestTrophies;    // 끝낸 도전 중 가장 많이 모은 트로피
        public string Faction => faction;      // 마지막으로 끝낸 도전의 종족, 없으면 빈 문자열
        public ERankTier Tier => RankRules.TierOf(Rp);

        /// <summary>순위표 한 줄을 만든다.</summary>
        /// <param name="playerId">플레이어 아이디</param>
        /// <param name="nickname">닉네임</param>
        /// <param name="rp">RP</param>
        /// <param name="bestTrophies">최고 트로피</param>
        /// <param name="faction">종족</param>
        public RankEntry(string playerId, string nickname, int rp, int bestTrophies, string faction)
        {
            this.playerId = playerId;
            this.nickname = nickname ?? "";
            this.rp = rp;
            this.bestTrophies = bestTrophies;
            this.faction = faction ?? "";
        }
    }
}
