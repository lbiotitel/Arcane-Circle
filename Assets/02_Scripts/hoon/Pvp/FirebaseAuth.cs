using System;
using System.Globalization;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Pvp
{
    // Firebase 익명 로그인: 아이디를 PC에 저장해 다음 실행에도 같은 플레이어로 쓰고, 출입증(토큰)이 만료되면 갱신한다
    public class FirebaseAuth
    {
        private const string REFRESH_TOKEN_KEY = "Pvp.RefreshToken";   // PlayerPrefs에 저장하는 키
        private const int REQUEST_TIMEOUT = 10;     // 요청 하나의 최대 초
        private const double EXPIRY_MARGIN = 60d;   // 만료 몇 초 전부터 새로 받을지

        private readonly string apiKey;
        private DateTime expiresAt;
        private UniTask<bool> pending;   // 진행 중인 로그인, 여러 곳에서 동시에 불러도 한 번만 한다
        private bool signingIn;

        public string UserId { get; private set; }
        public string IdToken { get; private set; }

        /// <summary>웹 API 키로 로그인 객체를 만든다.</summary>
        /// <param name="apiKey">Firebase 웹 API 키</param>
        public FirebaseAuth(string apiKey)
        {
            this.apiKey = apiKey;
        }

        /// <summary>유효한 출입증이 있게 한다 (저장된 아이디로 갱신, 없거나 실패하면 새 익명 아이디).</summary>
        /// <param name="token">기다리기를 그만둘 때 쓰는 취소 토큰 (로그인 자체는 계속된다)</param>
        /// <returns>로그인됐는지</returns>
        public async UniTask<bool> SignIn(CancellationToken token)
        {
            if (IdToken != null && DateTime.UtcNow < expiresAt)
            {
                return true;
            }
            if (!signingIn)
            {
                signingIn = true;
                pending = Run().Preserve();
            }
            return await pending.AttachExternalCancellation(token);

            async UniTask<bool> Run()
            {
                try
                {
                    return PlayerPrefs.HasKey(REFRESH_TOKEN_KEY) && await Refresh() || await SignUp();
                }
                finally
                {
                    signingIn = false;
                }
            }
        }

        /// <summary>아이디·출입증과 저장된 갱신 토큰을 지운다 (다음 로그인은 새 익명 아이디).</summary>
        public void SignOut()
        {
            UserId = null;
            IdToken = null;
            PlayerPrefs.DeleteKey(REFRESH_TOKEN_KEY);
            PlayerPrefs.Save();
        }

        /// <summary>새 익명 아이디를 받는다.</summary>
        /// <returns>성공했는지</returns>
        private async UniTask<bool> SignUp()
        {
            string text = await Post("https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=" + apiKey, "{\"returnSecureToken\":true}", "application/json");
            if (text == null)
            {
                return false;
            }
            SignUpResponse response = JsonUtility.FromJson<SignUpResponse>(text);
            Apply(response.localId, response.idToken, response.refreshToken, response.expiresIn);
            return true;
        }

        /// <summary>저장된 갱신 토큰으로 출입증을 새로 받는다.</summary>
        /// <returns>성공했는지</returns>
        private async UniTask<bool> Refresh()
        {
            string body = "grant_type=refresh_token&refresh_token=" + UnityWebRequest.EscapeURL(PlayerPrefs.GetString(REFRESH_TOKEN_KEY));
            string text = await Post("https://securetoken.googleapis.com/v1/token?key=" + apiKey, body, "application/x-www-form-urlencoded");
            if (text == null)
            {
                PlayerPrefs.DeleteKey(REFRESH_TOKEN_KEY);
                return false;
            }
            RefreshResponse response = JsonUtility.FromJson<RefreshResponse>(text);
            Apply(response.user_id, response.id_token, response.refresh_token, response.expires_in);
            return true;
        }

        /// <summary>받은 아이디·출입증을 기억하고 갱신 토큰을 PC에 저장한다.</summary>
        /// <param name="userId">플레이어 아이디</param>
        /// <param name="idToken">출입증</param>
        /// <param name="refreshToken">갱신 토큰</param>
        /// <param name="expiresIn">출입증 유효 초 (문자열)</param>
        private void Apply(string userId, string idToken, string refreshToken, string expiresIn)
        {
            UserId = userId;
            IdToken = idToken;
            double seconds = double.Parse(expiresIn, CultureInfo.InvariantCulture);
            expiresAt = DateTime.UtcNow.AddSeconds(seconds - EXPIRY_MARGIN);
            PlayerPrefs.SetString(REFRESH_TOKEN_KEY, refreshToken);
            PlayerPrefs.Save();
        }

        /// <summary>POST 요청을 보내고 응답 글자를 받는다.</summary>
        /// <param name="url">주소</param>
        /// <param name="body">보낼 내용</param>
        /// <param name="contentType">내용 형식</param>
        /// <returns>응답 글자, 실패하면 null</returns>
        private static async UniTask<string> Post(string url, string body, string contentType)
        {
            using (UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = REQUEST_TIMEOUT;
                request.SetRequestHeader("Content-Type", contentType);
                try
                {
                    await request.SendWebRequest();
                    return request.downloadHandler.text;
                }
                catch (UnityWebRequestException e)
                {
                    Debug.LogWarning($"[Pvp] 로그인 실패: {e.ResponseCode} {e.Error} {e.Text}");
                    return null;
                }
            }
        }

        // 아래는 JsonUtility용 응답 모양, 필드 이름이 JSON 키와 같아야 한다
        [Serializable]
        private class SignUpResponse
        {
            public string localId;
            public string idToken;
            public string refreshToken;
            public string expiresIn;
        }

        [Serializable]
        private class RefreshResponse
        {
            public string user_id;
            public string id_token;
            public string refresh_token;
            public string expires_in;
        }
    }
}
