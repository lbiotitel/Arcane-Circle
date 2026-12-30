using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Pvp
{
    // 로그인·데이터베이스가 함께 쓰는 서버 요청: 보내고 응답 글자를 받는다, 실패하면 경고를 남기고 null
    public static class PvpHttp
    {
        private const int REQUEST_TIMEOUT = 10;   // 요청 하나의 최대 초

        /// <summary>요청을 보내고 응답 글자를 받는다.</summary>
        /// <param name="url">주소</param>
        /// <param name="method">HTTP 메서드</param>
        /// <param name="body">보낼 내용, 없으면 null</param>
        /// <param name="contentType">내용 형식</param>
        /// <param name="idToken">붙일 출입증, 없으면 null</param>
        /// <param name="token">취소 토큰</param>
        /// <returns>응답 글자, 실패하면 null</returns>
        public static async UniTask<string> Send(string url, string method, string body, string contentType, string idToken, CancellationToken token)
        {
            return (await SendWithError(url, method, body, contentType, idToken, token)).text;
        }

        /// <summary>요청을 보내고 응답 글자와 실패 이유를 받는다.</summary>
        /// <param name="url">주소</param>
        /// <param name="method">HTTP 메서드</param>
        /// <param name="body">보낼 내용, 없으면 null</param>
        /// <param name="contentType">내용 형식</param>
        /// <param name="idToken">붙일 출입증, 없으면 null</param>
        /// <param name="token">취소 토큰</param>
        /// <returns>응답 글자(실패하면 null)와 서버가 보낸 실패 내용(연결 문제면 빈 문자열)</returns>
        public static async UniTask<(string text, string error)> SendWithError(string url, string method, string body, string contentType, string idToken, CancellationToken token)
        {
            using (UnityWebRequest request = new UnityWebRequest(url, method))
            {
                if (body != null)
                {
                    request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                }
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = REQUEST_TIMEOUT;
                request.SetRequestHeader("Content-Type", contentType);
                if (idToken != null)
                {
                    request.SetRequestHeader("Authorization", "Bearer " + idToken);
                }
                try
                {
                    await request.SendWebRequest().ToUniTask(cancellationToken: token);
                    return (request.downloadHandler.text, "");
                }
                catch (UnityWebRequestException e)
                {
                    Debug.LogWarning($"[Pvp] {method} 실패: {e.ResponseCode} {e.Error} {e.Text}");
                    return (null, e.Text ?? "");
                }
            }
        }
    }
}
