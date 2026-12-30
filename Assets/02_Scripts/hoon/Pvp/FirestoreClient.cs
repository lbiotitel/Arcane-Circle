using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Rank;
using UnityEngine.Networking;

namespace Pvp
{
    // Firestore 데이터베이스에 배치·이름표·순위를 쓰고 검색하는 요청을 보낸다
    public class FirestoreClient
    {
        public const int LIMIT = 5;   // 검색 한 번에 받을 최대 줄 수
        public const int DUEL_LIMIT = 300;   // 대결 기록을 한 번에 받을 최대 줄 수
        private const string JSON = "application/json";

        private readonly string documentsUrl;
        private readonly string documentsPath;   // 쓰기 묶음에 넣는 문서 전체 이름의 앞부분
        private readonly string commitUrl;

        /// <summary>프로젝트의 기본 데이터베이스 주소로 만든다.</summary>
        /// <param name="projectId">Firebase 프로젝트 ID</param>
        public FirestoreClient(string projectId)
        {
            documentsPath = $"projects/{projectId}/databases/(default)/documents";
            documentsUrl = "https://firestore.googleapis.com/v1/" + documentsPath;
            commitUrl = documentsUrl + ":commit";
        }

        /// <summary>쓰기들을 한 묶음으로 보낸다 (모두 되거나 모두 안 된다).</summary>
        /// <param name="idToken">출입증</param>
        /// <param name="writes">쓰기 JSON들</param>
        /// <returns>성공했는지</returns>
        public async UniTask<bool> Commit(string idToken, params string[] writes)
        {
            return await PvpHttp.Send(commitUrl, UnityWebRequest.kHttpVerbPOST, FirestoreFormat.ToCommit(writes), JSON, idToken, CancellationToken.None) != null;
        }

        /// <summary>문서 전체 이름을 만든다.</summary>
        /// <param name="collection">표 이름</param>
        /// <param name="id">문서 이름</param>
        /// <returns>projects/.../documents/표/문서</returns>
        public string Name(string collection, string id)
        {
            return $"{documentsPath}/{collection}/{id}";
        }

        /// <summary>플레이어 문서를 받는다.</summary>
        /// <param name="uid">플레이어 아이디</param>
        /// <param name="idToken">출입증</param>
        /// <returns>플레이어 문서(아직 없으면 빈 상태), 실패면 null</returns>
        public async UniTask<PlayerState> ReadPlayer(string uid, string idToken)
        {
            return FirestoreFormat.ParsePlayer(await Get(FirestoreFormat.PLAYER_COLLECTION, uid, idToken));
        }

        /// <summary>이름표의 주인을 받는다.</summary>
        /// <param name="id">이름표 문서 이름 (키#번호)</param>
        /// <param name="idToken">출입증</param>
        /// <returns>주인 아이디(없으면 빈 문자열), 실패면 null</returns>
        public async UniTask<string> ReadNicknameOwner(string id, string idToken)
        {
            return FirestoreFormat.ParseNicknameOwner(await Get(FirestoreFormat.NICKNAME_COLLECTION, id, idToken));
        }

        /// <summary>한 플레이어의 순위표 줄을 받는다.</summary>
        /// <param name="season">시즌</param>
        /// <param name="uid">플레이어 아이디</param>
        /// <param name="idToken">출입증</param>
        /// <returns>순위표 줄(아직 없으면 RP 0), 실패면 null</returns>
        public async UniTask<RankEntry> ReadRank(int season, string uid, string idToken)
        {
            List<RankEntry> found = RankFormat.ParseRanks(await Get(RankFormat.COLLECTION, RankFormat.RankId(season, uid), idToken));
            return found == null ? null : found.Count > 0 ? found[0] : new RankEntry(uid, "", 0, 0, "");
        }

        /// <summary>한 시즌의 순위표 위쪽을 받는다.</summary>
        /// <param name="season">시즌</param>
        /// <param name="limit">최대 줄 수</param>
        /// <param name="after">이 줄 다음부터 받는다, 처음부터면 null</param>
        /// <param name="idToken">출입증</param>
        /// <returns>RP가 높은 순서의 줄들, 실패면 null</returns>
        public async UniTask<List<RankEntry>> QueryTop(int season, int limit, RankEntry after, string idToken)
        {
            string afterName = after == null ? null : Name(RankFormat.COLLECTION, RankFormat.RankId(season, after.PlayerId));
            return RankFormat.ParseRanks(await PvpHttp.Send(documentsUrl + ":runQuery", UnityWebRequest.kHttpVerbPOST, RankFormat.ToTopQuery(season, limit, after, afterName), JSON, idToken, CancellationToken.None));
        }

        /// <summary>한 시즌에서 RP가 더 높은 플레이어 수를 센다.</summary>
        /// <param name="season">시즌</param>
        /// <param name="rp">기준 RP</param>
        /// <param name="idToken">출입증</param>
        /// <returns>플레이어 수, 실패면 -1</returns>
        public async UniTask<int> CountAbove(int season, int rp, string idToken)
        {
            return RankFormat.ParseCount(await PvpHttp.Send(documentsUrl + ":runAggregationQuery", UnityWebRequest.kHttpVerbPOST, RankFormat.ToCountQuery(season, rp), JSON, idToken, CancellationToken.None));
        }

        /// <summary>time이 after 이상인 대결 기록을 time 순으로 최대 300줄 받는다.</summary>
        /// <param name="after">시작 서버 시각, 비우면 처음부터</param>
        /// <param name="idToken">출입증</param>
        /// <returns>대결 기록 목록, 실패면 null</returns>
        public async UniTask<List<DuelRow>> QueryDuels(string after, string idToken)
        {
            string response = await PvpHttp.Send(documentsUrl + ":runQuery", UnityWebRequest.kHttpVerbPOST, FirestoreFormat.ToDuelQuery(after, DUEL_LIMIT), JSON, idToken, CancellationToken.None);
            return FirestoreFormat.ParseDuels(response);
        }

        /// <summary>버전·판(과 티어)이 같고 트로피가 목록 안이며 rand가 from 이상인 줄을 rand 순으로 찾는다.</summary>
        /// <param name="version">게임 버전</param>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">찾을 트로피 값들</param>
        /// <param name="from">rand 시작값</param>
        /// <param name="tier">찾을 티어, 모두면 null</param>
        /// <param name="idToken">출입증</param>
        /// <param name="token">취소 토큰</param>
        /// <returns>찾은 줄, 실패하면 빈 목록</returns>
        public async UniTask<List<CastleEntry>> Query(string version, int round, IReadOnlyList<int> trophies, float from, ERankTier? tier, string idToken, CancellationToken token)
        {
            string response = await PvpHttp.Send(documentsUrl + ":runQuery", UnityWebRequest.kHttpVerbPOST, FirestoreFormat.ToQuery(version, round, trophies, from, LIMIT, tier), JSON, idToken, token);
            return FirestoreFormat.ParseQuery(response);
        }

        /// <summary>같은 키의 이름표가 쓰고 있는 번호들을 받는다.</summary>
        /// <param name="key">소문자 등록 키</param>
        /// <param name="idToken">출입증</param>
        /// <returns>번호 목록, 실패하면 null</returns>
        public async UniTask<List<int>> QueryTags(string key, string idToken)
        {
            string response = await PvpHttp.Send(documentsUrl + ":runQuery", UnityWebRequest.kHttpVerbPOST, FirestoreFormat.ToTagQuery(key), JSON, idToken, CancellationToken.None);
            return FirestoreFormat.ParseTags(response);
        }

        /// <summary>문서가 없을 때만 만든다 (이미 있으면 실패).</summary>
        /// <param name="collection">표 이름</param>
        /// <param name="id">문서 이름</param>
        /// <param name="json">문서 JSON</param>
        /// <param name="idToken">출입증</param>
        /// <returns>만들었는지</returns>
        public async UniTask<bool> CreateIfAbsent(string collection, string id, string json, string idToken)
        {
            string url = $"{documentsUrl}/{collection}?documentId={Uri.EscapeDataString(id)}";
            return await PvpHttp.Send(url, UnityWebRequest.kHttpVerbPOST, json, JSON, idToken, CancellationToken.None) != null;
        }

        /// <summary>문서를 지운다.</summary>
        /// <param name="collection">표 이름</param>
        /// <param name="id">문서 이름</param>
        /// <param name="idToken">출입증</param>
        /// <returns>지웠는지</returns>
        public async UniTask<bool> Delete(string collection, string id, string idToken)
        {
            string url = $"{documentsUrl}/{collection}/{Uri.EscapeDataString(id)}";
            return await PvpHttp.Send(url, UnityWebRequest.kHttpVerbDELETE, null, JSON, idToken, CancellationToken.None) != null;
        }

        /// <summary>문서 하나를 받는다 (없는 문서도 실패가 아니다).</summary>
        /// <param name="collection">표 이름</param>
        /// <param name="id">문서 이름</param>
        /// <param name="idToken">출입증</param>
        /// <returns>batchGet 응답, 실패면 null</returns>
        private UniTask<string> Get(string collection, string id, string idToken)
        {
            return PvpHttp.Send(documentsUrl + ":batchGet", UnityWebRequest.kHttpVerbPOST, FirestoreFormat.ToGet(Name(collection, id)), JSON, idToken, CancellationToken.None);
        }
    }
}
