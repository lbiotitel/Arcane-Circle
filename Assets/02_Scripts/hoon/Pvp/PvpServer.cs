using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Random = System.Random;

namespace Pvp
{
    // 비동기 PvP 서버 입구: 배치를 올리고 같은 판의 남의 배치를 받는다, 실패·시간 초과·없음이면 null
    public static class PvpServer
    {
        private const string PROJECT_ID = "arcane-circle-66765";
        private const string API_KEY = "AIzaSyDR2ss2uRZekSzBJOpQZqwtjeiRiJDZDXI";   // 공개돼도 되는 프로젝트 식별 키, 보호는 Firestore 보안 규칙이 한다
        private const float TIMEOUT_SECONDS = 3f;    // 상대 받기를 기다리는 최대 초
        private const int MAX_JSON_LENGTH = 32768;   // 서버 보안 규칙과 같은 배치 크기 제한
        private const string NICKNAME_KEY = "Pvp.Nickname";   // PlayerPrefs에 저장하는 키
        public const int MIN_NICKNAME_LENGTH = 2;
        public const int MAX_NICKNAME_LENGTH = 12;

        private static readonly FirebaseAuth auth = new FirebaseAuth(API_KEY);
        private static readonly FirestoreClient store = new FirestoreClient(PROJECT_ID);
        private static readonly Random random = new Random();

        public static string UserId => auth.UserId;   // 로그인 전이면 null
        public static string Nickname => PlayerPrefs.GetString(NICKNAME_KEY, "");

        /// <summary>게임이 켜지면 미리 로그인해 매칭 때 기다리지 않게 한다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            auth.SignIn(CancellationToken.None).Forget();
        }

        /// <summary>닉네임으로 쓸 수 있는지 본다 (앞뒤 공백을 빼고 2~12자).</summary>
        /// <param name="name">닉네임</param>
        /// <returns>쓸 수 있는지</returns>
        public static bool IsValidNickname(string name)
        {
            int length = name == null ? 0 : name.Trim().Length;
            return length >= MIN_NICKNAME_LENGTH && length <= MAX_NICKNAME_LENGTH;
        }

        /// <summary>닉네임을 PC에 저장한다 (다음에 올리는 배치부터 같이 올라간다).</summary>
        /// <param name="name">닉네임</param>
        /// <returns>저장했는지, 규칙에 안 맞으면 false</returns>
        public static bool SetNickname(string name)
        {
            if (!IsValidNickname(name))
            {
                return false;
            }
            PlayerPrefs.SetString(NICKNAME_KEY, name.Trim());
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>로그인 정보와 닉네임을 지우고 새 익명 아이디로 다시 로그인한다.</summary>
        /// <param name="done">끝나면 부를 콜백 (로그인 실패여도 부른다)</param>
        public static void ResetAccount(Action done)
        {
            auth.SignOut();
            PlayerPrefs.DeleteKey(NICKNAME_KEY);
            PlayerPrefs.Save();
            UniTask.Void(async () =>
            {
                await auth.SignIn(CancellationToken.None);
                done?.Invoke();
            });
        }

        /// <summary>내 배치를 올린다 (같은 판에 올린 것은 덮어쓴다, 실패해도 게임은 계속된다).</summary>
        /// <param name="json">배치 JSON</param>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">트로피 수</param>
        public static void Upload(string json, int round, int trophies)
        {
            if (json.Length > MAX_JSON_LENGTH)
            {
                Debug.LogWarning($"[Pvp] 배치가 너무 커서 올리지 않음: {json.Length}자");
                return;
            }
            UniTask.Void(async () =>
            {
                if (!await auth.SignIn(CancellationToken.None))
                {
                    return;
                }
                await store.Write(new WagonEntry(auth.UserId, Nickname, Application.version, round, trophies, (float)random.NextDouble(), json), auth.IdToken);
            });
        }

        /// <summary>같은 버전·판(없으면 가까운 판)의 남의 배치 하나를 무작위로 받는다.</summary>
        /// <param name="round">판 번호</param>
        /// <param name="found">배치 JSON을 받을 콜백, 실패·시간 초과·없음이면 null</param>
        public static void FindOpponent(int round, Action<string> found)
        {
            UniTask.Void(async () =>
            {
                string json = null;
                using (CancellationTokenSource timeout = new CancellationTokenSource())
                using (timeout.CancelAfterSlim(TimeSpan.FromSeconds(TIMEOUT_SECONDS), DelayType.Realtime))   // 먼저 끝나면 타이머도 함께 멈춘다
                {
                    try
                    {
                        json = await FindAsync(round, timeout.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        Debug.LogWarning("[Pvp] 상대 받기 시간 초과");
                    }
                }
                found(json);
            });
        }

        /// <summary>가까운 판부터 검색해 남의 배치를 찾는다.</summary>
        /// <param name="round">판 번호</param>
        /// <param name="token">시간 초과 취소 토큰</param>
        /// <returns>배치 JSON, 없으면 null</returns>
        private static async UniTask<string> FindAsync(int round, CancellationToken token)
        {
            if (!await auth.SignIn(token))
            {
                return null;
            }
            foreach (int searchRound in OpponentPicker.SearchRounds(round))
            {
                // 무작위 지점부터 찾고, 그 뒤에 없으면 처음부터 다시 (한 바퀴)
                WagonEntry picked = OpponentPicker.Pick(await store.Query(Application.version, searchRound, (float)random.NextDouble(), auth.IdToken, token), auth.UserId, random)
                    ?? OpponentPicker.Pick(await store.Query(Application.version, searchRound, 0f, auth.IdToken, token), auth.UserId, random);
                if (picked != null)
                {
                    return picked.Json;
                }
            }
            return null;
        }
    }
}
