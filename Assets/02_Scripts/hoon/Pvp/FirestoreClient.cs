using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.Networking;

namespace Pvp
{
    // Firestore 데이터베이스에 배치 줄과 닉네임 이름표를 쓰고 검색하는 요청을 보낸다
    public class FirestoreClient
    {
        public const int LIMIT = 10;   // 검색 한 번에 받을 최대 줄 수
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

        /// <summary>배치를 "플레이어_버전_판_트로피" 이름으로 쓴다 (있으면 덮어쓴다, 오늘의 한도 문서와 한 묶음).</summary>
        /// <param name="entry">배치 한 줄</param>
        /// <param name="quotaId">오늘의 한도 문서 이름</param>
        /// <param name="idToken">출입증</param>
        /// <returns>성공했는지</returns>
        public async UniTask<bool> WriteCastle(CastleEntry entry, string quotaId, string idToken)
        {
            string write = FirestoreFormat.ToCastleWrite(Name(FirestoreFormat.COLLECTION, FirestoreFormat.CastleId(entry)), entry);
            return await Commit(write, quotaId, idToken);
        }

        /// <summary>대결 기록을 새 문서로 쓴다 (오늘의 한도 문서와 한 묶음).</summary>
        /// <param name="record">대결 기록</param>
        /// <param name="uid">내 아이디</param>
        /// <param name="opponentId">상대 아이디, 미리 만든 배치면 빈 문자열</param>
        /// <param name="version">게임 버전</param>
        /// <param name="quotaId">오늘의 한도 문서 이름</param>
        /// <param name="idToken">출입증</param>
        /// <returns>성공했는지</returns>
        public async UniTask<bool> WriteDuel(DuelRecord record, string uid, string opponentId, string version, string quotaId, string idToken)
        {
            string write = FirestoreFormat.ToDuelWrite(Name(FirestoreFormat.DUEL_COLLECTION, Guid.NewGuid().ToString("N")), record, uid, opponentId, version);
            return await Commit(write, quotaId, idToken);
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

        /// <summary>버전·판이 같고 트로피가 목록 안이며 rand가 from 이상인 줄을 rand 순으로 찾는다.</summary>
        /// <param name="version">게임 버전</param>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">찾을 트로피 값들</param>
        /// <param name="from">rand 시작값</param>
        /// <param name="idToken">출입증</param>
        /// <param name="token">취소 토큰</param>
        /// <returns>찾은 줄, 실패하면 빈 목록</returns>
        public async UniTask<List<CastleEntry>> Query(string version, int round, IReadOnlyList<int> trophies, float from, string idToken, CancellationToken token)
        {
            string response = await PvpHttp.Send(documentsUrl + ":runQuery", UnityWebRequest.kHttpVerbPOST, FirestoreFormat.ToQuery(version, round, trophies, from, LIMIT), JSON, idToken, token);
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

        /// <summary>쓰기 하나와 오늘의 한도 문서 갱신을 한 묶음으로 보낸다 (보안 규칙이 한도를 검사한다).</summary>
        /// <param name="write">쓰기 JSON</param>
        /// <param name="quotaId">오늘의 한도 문서 이름</param>
        /// <param name="idToken">출입증</param>
        /// <returns>성공했는지</returns>
        private async UniTask<bool> Commit(string write, string quotaId, string idToken)
        {
            string body = FirestoreFormat.ToCommit(write, FirestoreFormat.ToQuotaWrite(Name(FirestoreFormat.QUOTA_COLLECTION, quotaId)));
            return await PvpHttp.Send(commitUrl, UnityWebRequest.kHttpVerbPOST, body, JSON, idToken, CancellationToken.None) != null;
        }

        /// <summary>문서 전체 이름을 만든다.</summary>
        /// <param name="collection">표 이름</param>
        /// <param name="id">문서 이름</param>
        /// <returns>projects/.../documents/표/문서</returns>
        private string Name(string collection, string id)
        {
            return $"{documentsPath}/{collection}/{id}";
        }
    }
}
