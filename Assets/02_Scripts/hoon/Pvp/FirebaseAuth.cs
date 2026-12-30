using System;
using System.Globalization;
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
        private const double EXPIRY_MARGIN = 60d;   // 만료 몇 초 전부터 새로 받을지

        private readonly string apiKey;
        private DateTime expiresAt;
        private UniTaskCompletionSource<bool> pending;   // 진행 중인 로그인(없으면 null), 여러 곳에서 동시에 불러도 한 번만 하고 함께 기다린다

        public string UserId { get; private set; }
        public string IdToken { get; private set; }

        /// <summary>웹 API 키로 로그인 객체를 만든다.</summary>
        /// <param name="apiKey">Firebase 웹 API 키</param>
        public FirebaseAuth(string apiKey)
        {
            this.apiKey = apiKey;
        }

        /// <summary>유효한 출입증이 있게 한다 (저장된 아이디로 갱신, 없거나 서버에서 사라졌으면 새 익명 아이디).</summary>
        /// <param name="token">기다리기를 그만둘 때 쓰는 취소 토큰 (로그인 자체는 계속된다)</param>
        /// <returns>로그인됐는지</returns>
        public async UniTask<bool> SignIn(CancellationToken token)
        {
            if (IdToken != null && DateTime.UtcNow < expiresAt)
            {
                return true;
            }
            UniTaskCompletionSource<bool> current = pending;
            if (current == null)
            {
                current = pending = new UniTaskCompletionSource<bool>();
                Run(current).Forget();
            }
            return await current.Task.AttachExternalCancellation(token);
        }

        /// <summary>로그인하고 기다리던 곳에 모두 알린다.</summary>
        /// <param name="source">결과를 알릴 곳</param>
        /// <returns>작업</returns>
        private async UniTaskVoid Run(UniTaskCompletionSource<bool> source)
        {
            bool isSignedIn = false;
            try
            {
                isSignedIn = PlayerPrefs.HasKey(REFRESH_TOKEN_KEY) && await Refresh()
                    || !PlayerPrefs.HasKey(REFRESH_TOKEN_KEY) && await SignUp();   // 연결 문제면 저장된 아이디를 지키고 다음에 다시 한다
            }
            finally
            {
                pending = null;
                source.TrySetResult(isSignedIn);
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
            string text = await PvpHttp.Send("https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=" + apiKey, UnityWebRequest.kHttpVerbPOST, "{\"returnSecureToken\":true}", "application/json", null, CancellationToken.None);
            if (text == null)
            {
                return false;
            }
            SignUpResponse response = JsonUtility.FromJson<SignUpResponse>(text);
            Apply(response.localId, response.idToken, response.refreshToken, response.expiresIn);
            return true;
        }

        /// <summary>갱신 실패 이유가 저장된 아이디를 다시는 쓸 수 없다는 뜻인지 본다 (막힌 계정과 연결 문제는 아니다).</summary>
        /// <param name="error">서버가 보낸 실패 내용</param>
        /// <returns>새 아이디를 받아야 하는지</returns>
        public static bool IsAccountGone(string error)
        {
            return error.Contains("USER_NOT_FOUND") || error.Contains("INVALID_REFRESH_TOKEN") || error.Contains("TOKEN_EXPIRED");
        }

        /// <summary>저장된 갱신 토큰으로 출입증을 새로 받는다.</summary>
        /// <returns>성공했는지</returns>
        private async UniTask<bool> Refresh()
        {
            string body = "grant_type=refresh_token&refresh_token=" + UnityWebRequest.EscapeURL(PlayerPrefs.GetString(REFRESH_TOKEN_KEY));
            (string text, string error) = await PvpHttp.SendWithError("https://securetoken.googleapis.com/v1/token?key=" + apiKey, UnityWebRequest.kHttpVerbPOST, body, "application/x-www-form-urlencoded", null, CancellationToken.None);
            if (text == null)
            {
                if (IsAccountGone(error))
                {
                    PlayerPrefs.DeleteKey(REFRESH_TOKEN_KEY);
                }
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
