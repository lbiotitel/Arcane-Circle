using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Random = System.Random;

namespace Pvp
{
    // 비동기 PvP 서버 입구: 배치를 올리고 같은 판의 남의 배치를 받는다(실패·시간 초과·없음이면 null), 닉네임 이름#번호를 등록한다
    public static class PvpServer
    {
        private const string PROJECT_ID = "arcane-circle-66765";
        private const string API_KEY = "AIzaSyDR2ss2uRZekSzBJOpQZqwtjeiRiJDZDXI";   // 공개돼도 되는 프로젝트 식별 키, 보호는 Firestore 보안 규칙이 한다
        private const float TIMEOUT_SECONDS = 3f;    // 상대 받기를 기다리는 최대 초
        private const int MAX_JSON_LENGTH = 32768;   // 서버 보안 규칙과 같은 배치 크기 제한
        private const string NICKNAME_KEY = "Pvp.Nickname";   // PlayerPrefs에 저장하는 키, 값은 "이름#번호"
        private const int CLAIM_ATTEMPTS = 3;     // 같은 번호를 남이 먼저 가져갔을 때 다시 시도할 횟수
        private const string INVALID_CHARS = "#/";   // 이름표 문서 이름과 #번호를 깨뜨리는 글자
        public const int MIN_NICKNAME_LENGTH = 2;
        public const int MAX_NICKNAME_LENGTH = 12;

        private static readonly FirebaseAuth auth = new FirebaseAuth(API_KEY);
        private static readonly FirestoreClient store = new FirestoreClient(PROJECT_ID);
        private static readonly Random random = new Random();

        public static string UserId => auth.UserId;   // 로그인 전이면 null
        public static event Action OnNicknameChanged;   // 닉네임을 저장하거나 초기화로 지웠을 때

        public static string Nickname => NicknameTag.TrySplit(PlayerPrefs.GetString(NICKNAME_KEY, ""), out _, out _) ? PlayerPrefs.GetString(NICKNAME_KEY) : "";   // "이름#번호", 정하지 않았으면 ""

        /// <summary>미리 로그인해 매칭 때 기다리지 않게 한다 (기다리지 않음, 로그인돼 있으면 바로 끝난다).</summary>
        public static void SignIn()
        {
            auth.SignIn(CancellationToken.None).Forget();
        }

        /// <summary>닉네임으로 쓸 수 있는지 본다 (앞뒤 공백을 빼고 2~12자, #·/ 없음).</summary>
        /// <param name="name">닉네임</param>
        /// <returns>쓸 수 있는지</returns>
        public static bool IsValidNickname(string name)
        {
            int length = name == null ? 0 : name.Trim().Length;
            return length >= MIN_NICKNAME_LENGTH && length <= MAX_NICKNAME_LENGTH && name.IndexOfAny(INVALID_CHARS.ToCharArray()) < 0;
        }

        /// <summary>같은 이름 안에서 비어 있는 가장 작은 번호로 이름표를 등록하고, 예전 이름표는 지운다.</summary>
        /// <param name="name">닉네임 (번호 없이)</param>
        /// <param name="done">결과를 받을 콜백</param>
        public static void ClaimNickname(string name, Action<ENicknameResult> done)
        {
            if (!IsValidNickname(name))
            {
                done(ENicknameResult.Invalid);
                return;
            }
            UniTask.Void(async () => done(await ClaimAsync(name.Trim())));
        }

        /// <summary>로그인 정보와 이름표·닉네임을 지우고 새 익명 아이디로 다시 로그인한다.</summary>
        /// <param name="done">끝나면 부를 콜백 (로그인 실패여도 부른다)</param>
        public static void ResetAccount(Action done)
        {
            UniTask.Void(async () =>
            {
                if (await auth.SignIn(CancellationToken.None))
                {
                    await ReleaseNickname(Nickname);
                }
                auth.SignOut();
                PlayerPrefs.DeleteKey(NICKNAME_KEY);
                PlayerPrefs.Save();
                OnNicknameChanged?.Invoke();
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

        /// <summary>쓰는 번호를 받아 빈 번호로 등록하고, 남이 먼저 가져갔으면 다시 한다.</summary>
        /// <param name="name">앞뒤 공백을 뺀 닉네임</param>
        /// <returns>결과</returns>
        private static async UniTask<ENicknameResult> ClaimAsync(string name)
        {
            string key = NicknameTag.BaseKey(name);
            string old = Nickname;
            if (NicknameTag.TrySplit(old, out string oldName, out int oldTag) && NicknameTag.BaseKey(oldName) == key)
            {
                // 같은 이름이면 번호를 지키고 보여 줄 대소문자만 바꾼다 (이름표의 name은 처음 그대로)
                SaveNickname(NicknameTag.Join(name, oldTag));
                return ENicknameResult.Ok;
            }
            if (!await auth.SignIn(CancellationToken.None))
            {
                return ENicknameResult.Failed;
            }
            for (int attempt = 0; attempt < CLAIM_ATTEMPTS; attempt++)
            {
                List<int> used = await store.QueryTags(key, auth.IdToken);
                if (used == null)
                {
                    return ENicknameResult.Failed;
                }
                int tag = NicknameTag.FirstFree(used);
                if (tag == 0)
                {
                    return ENicknameResult.Full;
                }
                string document = FirestoreFormat.ToNicknameDocument(key, tag, name, auth.UserId);
                if (await store.CreateIfAbsent(FirestoreFormat.NICKNAME_COLLECTION, NicknameTag.Join(key, tag), document, auth.IdToken))
                {
                    await ReleaseNickname(old);
                    SaveNickname(NicknameTag.Join(name, tag));
                    return ENicknameResult.Ok;
                }
            }
            return ENicknameResult.Failed;
        }

        /// <summary>내 이름표를 지운다 (없거나 실패해도 넘어간다).</summary>
        /// <param name="nickname">이름#번호</param>
        /// <returns>작업</returns>
        private static async UniTask ReleaseNickname(string nickname)
        {
            if (NicknameTag.TrySplit(nickname, out string name, out int tag))
            {
                await store.Delete(FirestoreFormat.NICKNAME_COLLECTION, NicknameTag.Join(NicknameTag.BaseKey(name), tag), auth.IdToken);
            }
        }

        /// <summary>닉네임을 PC에 저장하고 알린다.</summary>
        /// <param name="nickname">이름#번호</param>
        private static void SaveNickname(string nickname)
        {
            PlayerPrefs.SetString(NICKNAME_KEY, nickname);
            PlayerPrefs.Save();
            OnNicknameChanged?.Invoke();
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
