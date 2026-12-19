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
        private const int LIMIT = 5;   // 검색 한 번에 받을 최대 줄 수
        private const string JSON = "application/json";

        private readonly string documentsUrl;

        /// <summary>프로젝트의 기본 데이터베이스 주소로 만든다.</summary>
        /// <param name="projectId">Firebase 프로젝트 ID</param>
        public FirestoreClient(string projectId)
        {
            documentsUrl = $"https://firestore.googleapis.com/v1/projects/{projectId}/databases/(default)/documents";
        }

        /// <summary>배치 줄을 "플레이어_버전_판" 이름으로 쓴다 (있으면 덮어쓴다).</summary>
        /// <param name="entry">배치 줄</param>
        /// <param name="idToken">출입증</param>
        /// <returns>성공했는지</returns>
        public async UniTask<bool> Write(WagonEntry entry, string idToken)
        {
            string id = Uri.EscapeDataString($"{entry.PlayerId}_{entry.Version}_{entry.Round}");
            string url = $"{documentsUrl}/{FirestoreFormat.COLLECTION}/{id}";
            return await PvpHttp.Send(url, "PATCH", FirestoreFormat.ToDocument(entry), JSON, idToken, CancellationToken.None) != null;
        }

        /// <summary>버전·판이 같고 rand가 from 이상인 줄을 rand 순으로 찾는다.</summary>
        /// <param name="version">게임 버전</param>
        /// <param name="round">판 번호</param>
        /// <param name="from">rand 시작값</param>
        /// <param name="idToken">출입증</param>
        /// <param name="token">취소 토큰</param>
        /// <returns>찾은 줄, 실패하면 빈 목록</returns>
        public async UniTask<List<WagonEntry>> Query(string version, int round, float from, string idToken, CancellationToken token)
        {
            string response = await PvpHttp.Send(documentsUrl + ":runQuery", UnityWebRequest.kHttpVerbPOST, FirestoreFormat.ToQuery(version, round, from, LIMIT), JSON, idToken, token);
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
    }
}
