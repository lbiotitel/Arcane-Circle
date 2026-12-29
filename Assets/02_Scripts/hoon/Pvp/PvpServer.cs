using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Random = System.Random;

namespace Pvp
{
    // 비동기 PvP 서버 입구: 배치를 올리고 판·트로피가 가까운 남의 배치를 받으며(실패·시간 초과·없음이면 null), 대결 기록과 닉네임 이름#번호를 남긴다
    public static class PvpServer
    {
        private const string PROJECT_ID = "arcane-circle-66765";
        private const string API_KEY = "AIzaSyDR2ss2uRZekSzBJOpQZqwtjeiRiJDZDXI";   // 공개돼도 되는 프로젝트 식별 키, 보호는 Firestore 보안 규칙이 한다
        private const float TIMEOUT_SECONDS = 3f;    // 상대 받기를 기다리는 최대 초
        private const int MAX_JSON_LENGTH = 32768;   // 서버 보안 규칙과 같은 배치 크기 제한
        private const string NICKNAME_KEY = "Pvp.Nickname";   // PlayerPrefs에 저장하는 키, 값은 "이름#번호"
        private const int CLAIM_ATTEMPTS = 3;     // 같은 번호를 남이 먼저 가져갔을 때 다시 시도할 횟수
        private const string INVALID_CHARS = "#/";   // 이름표 문서 이름과 #번호를 깨뜨리는 글자
        private const string TEMP_NICKNAME_KEY = "Pvp.TempNickname";   // 서버에 못 붙을 때 PC에서만 쓰는 임시 이름
        private const string TEMP_NICKNAME_PREFIX = "모험가";
        private const string RESET_AT_KEY = "Pvp.ResetAvailableAt";    // 다음 계정 초기화 가능 시각 (UTC ticks)
        private const int RESET_COOLDOWN_HOURS = 24;
        public const int MIN_NICKNAME_LENGTH = 2;
        public const int MAX_NICKNAME_LENGTH = 12;

        private static readonly FirebaseAuth auth = new FirebaseAuth(API_KEY);
        private static readonly FirestoreClient store = new FirestoreClient(PROJECT_ID);
        private static readonly Random random = new Random();
        private static readonly HashSet<string> facedPlayers = new HashSet<string>();   // 이번 플레이에서 만난 플레이어
        private static readonly HashSet<string> facedEntries = new HashSet<string>();   // 이번 플레이에서 본 배치 (CastleEntry.Key)
        private static CastleEntry lastOpponent;   // 이번 대결 상대, 서버에서 못 받았으면 null

        public static string UserId => auth.UserId;   // 로그인 전이면 null
        public static event Action OnNicknameChanged;   // 닉네임을 저장하거나 초기화로 지웠을 때
        public static event Action<DuelRecord> OnDuelRecorded;   // 대결 기록이 들어왔을 때 (Offline이어도 알린다)
        public static bool Offline { get; set; }   // 켜면 서버에 쓰지도 받지도 않는다 (밸런스 시뮬레이션용)

        public static string Nickname => NicknameTag.TrySplit(PlayerPrefs.GetString(NICKNAME_KEY, ""), out _, out _) ? PlayerPrefs.GetString(NICKNAME_KEY) : "";   // "이름#번호", 정하지 않았으면 ""
        public static string TemporaryNickname => PlayerPrefs.GetString(TEMP_NICKNAME_KEY, "");   // 서버 등록 전 임시 이름, 없으면 ""
        public static string DisplayName => Nickname != "" ? Nickname : TemporaryNickname;          // 보여 줄 이름, 둘 다 없으면 ""
        public static DateTime ResetAvailableAt => new DateTime(long.Parse(PlayerPrefs.GetString(RESET_AT_KEY, "0")), DateTimeKind.Utc);   // 이 시각(UTC)부터 계정 초기화 가능

        /// <summary>미리 로그인해 매칭 때 기다리지 않게 한다 (기다리지 않음, 로그인돼 있으면 바로 끝난다, Offline이면 안 한다).</summary>
        public static void SignIn()    
        {
            if (Offline)
            {
                return;
            }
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

        /// <summary>서버에 못 붙을 때 PC에서만 쓰는 임시 이름을 정한다 (이미 있으면 그대로, 서버 등록되면 지워진다).</summary>
        public static void UseTemporaryNickname()
        {
            if (TemporaryNickname != "")
            {
                return;
            }
            PlayerPrefs.SetString(TEMP_NICKNAME_KEY, TEMP_NICKNAME_PREFIX + random.Next(1000, 10000));
            PlayerPrefs.Save();
            OnNicknameChanged?.Invoke();
        }

        /// <summary>새 플레이를 시작한다 (이번 플레이에서 만난 상대 목록을 비운다).</summary>
        public static void BeginRun()
        {
            facedPlayers.Clear();
            facedEntries.Clear();
            lastOpponent = null;
        }

        /// <summary>로그인 정보와 이름표·닉네임을 지우고 새 익명 아이디로 다시 로그인한다 (24시간 동안 다시 못 한다).</summary>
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
                PlayerPrefs.SetString(RESET_AT_KEY, DateTime.UtcNow.AddHours(RESET_COOLDOWN_HOURS).Ticks.ToString());
                PlayerPrefs.Save();
                OnNicknameChanged?.Invoke();
                await auth.SignIn(CancellationToken.None);
                done?.Invoke();
            });
        }

        /// <summary>내 배치를 올린다 (같은 판·트로피에 올린 것은 덮어쓴다, 하루 한도를 넘거나 실패해도 게임은 계속된다).</summary>
        /// <param name="json">배치 JSON</param>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">트로피 수</param>
        public static void Upload(string json, int round, int trophies)
        {
            if (Offline)
            {
                return;
            }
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
                CastleEntry entry = new CastleEntry(auth.UserId, Nickname, Application.version, round, trophies, (float)random.NextDouble(), json);
                await store.WriteCastle(entry, FirestoreFormat.QuotaId(auth.UserId, DateTime.UtcNow), auth.IdToken);
            });
        }

        /// <summary>대결 기록을 알리고 통계용으로 서버에 남긴다 (상대는 마지막으로 받은 배치, 실패해도 게임은 계속된다).</summary>
        /// <param name="record">대결 기록</param>
        public static void RecordDuel(DuelRecord record)
        {
            OnDuelRecorded?.Invoke(record);
            if (Offline)
            {
                return;
            }
            string opponentId = lastOpponent?.PlayerId ?? "";
            UniTask.Void(async () =>
            {
                if (!await auth.SignIn(CancellationToken.None))
                {
                    return;
                }
                await store.WriteDuel(record, auth.UserId, opponentId, Application.version, FirestoreFormat.QuotaId(auth.UserId, DateTime.UtcNow), auth.IdToken);
            });
        }

        /// <summary>통계 창용으로 서버 시각 after 이후의 대결 기록을 한 묶음(최대 300줄) 받는다.</summary>
        /// <param name="after">시작 서버 시각, 비우면 처음부터</param>
        /// <param name="done">기록 목록을 받을 콜백, 실패면 null</param>
        public static void FetchDuels(string after, Action<List<DuelRow>> done)
        {
            UniTask.Void(async () =>
            {
                if (!await auth.SignIn(CancellationToken.None))
                {
                    done(null);
                    return;
                }
                done(await store.QueryDuels(after, auth.IdToken));
            });
        }

        /// <summary>같은 버전에서 판·트로피가 가까운 남의 배치 하나를 받는다 (이번 플레이에서 덜 만난 것부터).</summary>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">내 트로피 수</param>
        /// <param name="found">배치 JSON을 받을 콜백, 실패·시간 초과·없음이면 null</param>
        public static void FindOpponent(int round, int trophies, Action<string> found)
        {
            if (Offline)
            {
                found(null);
                return;
            }
            UniTask.Void(async () =>
            {
                string json = null;
                using (CancellationTokenSource timeout = new CancellationTokenSource())
                using (timeout.CancelAfterSlim(TimeSpan.FromSeconds(TIMEOUT_SECONDS), DelayType.Realtime))   // 먼저 끝나면 타이머도 함께 멈춘다
                {
                    try
                    {
                        json = await FindAsync(round, trophies, timeout.Token);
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
            PlayerPrefs.DeleteKey(TEMP_NICKNAME_KEY);
            PlayerPrefs.Save();
            OnNicknameChanged?.Invoke();
        }

        /// <summary>가까운 판부터 트로피 ±2 안을 검색해, 안 만난 플레이어 → 안 본 배치 순으로 고르고 없으면 이미 본 배치라도 고른다.</summary>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">내 트로피 수</param>
        /// <param name="token">시간 초과 취소 토큰</param>
        /// <returns>배치 JSON, 없으면 null</returns>
        private static async UniTask<string> FindAsync(int round, int trophies, CancellationToken token)
        {
            lastOpponent = null;
            if (!await auth.SignIn(token))
            {
                return null;
            }
            CastleEntry fallback = null;   // 다 봤을 때 쓸 가장 가까운 판의 배치
            foreach (int searchRound in OpponentPicker.SearchRounds(round))
            {
                List<int> range = OpponentPicker.TrophyRange(searchRound, trophies);
                if (range.Count == 0)
                {
                    continue;
                }
                // 무작위 지점부터 받고, 꽉 차지 않았으면 처음부터 한 번 더 받아 한 바퀴를 채운다
                List<CastleEntry> entries = await store.Query(Application.version, searchRound, range, (float)random.NextDouble(), auth.IdToken, token);
                if (entries.Count < FirestoreClient.LIMIT)
                {
                    HashSet<string> keys = new HashSet<string>();
                    entries.ForEach(entry => keys.Add(entry.Key));
                    foreach (CastleEntry entry in await store.Query(Application.version, searchRound, range, 0f, auth.IdToken, token))
                    {
                        if (keys.Add(entry.Key))
                        {
                            entries.Add(entry);
                        }
                    }
                }
                CastleEntry picked = OpponentPicker.Pick(entries, auth.UserId, trophies, facedPlayers, facedEntries, random);
                if (picked != null)
                {
                    return Face(picked);
                }
                fallback ??= OpponentPicker.PickAny(entries, auth.UserId, trophies, random);
            }
            return fallback != null ? Face(fallback) : null;
        }

        /// <summary>고른 배치를 이번 상대로 기억하고 만난 목록에 넣는다.</summary>
        /// <param name="entry">고른 배치</param>
        /// <returns>배치 JSON</returns>
        private static string Face(CastleEntry entry)
        {
            lastOpponent = entry;
            facedPlayers.Add(entry.PlayerId);
            facedEntries.Add(entry.Key);
            return entry.Json;
        }
    }
}
