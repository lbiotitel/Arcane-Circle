using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Pvp
{
    // Firestore 데이터베이스에 배치 줄을 쓰고 검색하는 요청을 보낸다
    public class FirestoreClient
    {
        private const int LIMIT = 5;              // 검색 한 번에 받을 최대 줄 수
        private const int REQUEST_TIMEOUT = 10;   // 요청 하나의 최대 초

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
            return await Send(url, "PATCH", FirestoreFormat.ToDocument(entry), idToken, CancellationToken.None) != null;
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
            string response = await Send(documentsUrl + ":runQuery", UnityWebRequest.kHttpVerbPOST, FirestoreFormat.ToQuery(version, round, from, LIMIT), idToken, token);
            return FirestoreFormat.ParseQuery(response);
        }

        /// <summary>출입증을 붙여 JSON 요청을 보내고 응답 글자를 받는다.</summary>
        /// <param name="url">주소</param>
        /// <param name="method">HTTP 메서드</param>
        /// <param name="body">보낼 JSON</param>
        /// <param name="idToken">출입증</param>
        /// <param name="token">취소 토큰</param>
        /// <returns>응답 글자, 실패하면 null</returns>
        private static async UniTask<string> Send(string url, string method, string body, string idToken, CancellationToken token)
        {
            using (UnityWebRequest request = new UnityWebRequest(url, method))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = REQUEST_TIMEOUT;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", "Bearer " + idToken);
                try
                {
                    await request.SendWebRequest().ToUniTask(cancellationToken: token);
                    return request.downloadHandler.text;
                }
                catch (UnityWebRequestException e)
                {
                    Debug.LogWarning($"[Pvp] {method} 실패: {e.ResponseCode} {e.Error} {e.Text}");
                    return null;
                }
            }
        }
    }
}
