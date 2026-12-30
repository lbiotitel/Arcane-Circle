using Rank;

namespace Pvp
{
    // 서버 표의 배치 한 줄: 누가, 어느 버전·판에, 어떤 배치를 올렸는지
    public class CastleEntry
    {
        public string PlayerId { get; }
        public string Nickname { get; }   // 올린 플레이어 닉네임, 정하지 않았으면 빈 문자열
        public string Version { get; }
        public int Round { get; }
        public int Trophies { get; }
        public float Rand { get; }   // 무작위로 고를 때 쓰는 0~1 값
        public string Json { get; }  // 배치 JSON, 해석하지 않고 그대로 둔다
        public ERankTier? Tier { get; }   // 올릴 때의 티어, 모르면 null
        public string Key => $"{PlayerId}_{Round}_{Trophies}";   // 배치 하나를 가리키는 이름 (이번 플레이에서 본 배치 구분용)

        /// <summary>배치 한 줄을 만든다.</summary>
        /// <param name="playerId">올린 플레이어 아이디</param>
        /// <param name="nickname">닉네임</param>
        /// <param name="version">게임 버전</param>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">트로피 수</param>
        /// <param name="rand">0~1 무작위 값</param>
        /// <param name="json">배치 JSON</param>
        /// <param name="tier">올릴 때의 티어, 모르면 null</param>
        public CastleEntry(string playerId, string nickname, string version, int round, int trophies, float rand, string json, ERankTier? tier = null)
        {
            PlayerId = playerId;
            Nickname = nickname ?? "";
            Version = version;
            Round = round;
            Trophies = trophies;
            Rand = rand;
            Json = json;
            Tier = tier;
        }
    }
}
