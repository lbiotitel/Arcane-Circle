using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Rank;
using RunSaving;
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
        private const float WRITE_GAP_SECONDS = 3.2f;   // 보안 규칙의 3초 간격보다 조금 길게
        public const int MIN_NICKNAME_LENGTH = 2;
        public const int MAX_NICKNAME_LENGTH = 12;

        private static readonly FirebaseAuth auth = new FirebaseAuth(API_KEY);
        private static readonly FirestoreClient store = new FirestoreClient(PROJECT_ID);
        private static readonly Random random = new Random();

        // 서버 쓰기는 모두 이 줄로 보낸다, 실패하면 1분쯤 다시 해 본다
        internal static PvpWriter Writer { get; } = new PvpWriter(ReadPlayer, Commit, WRITE_GAP_SECONDS, 1f, 5f, 15f, 30f);
        public static PvpRun Run { get; private set; } = new PvpRun();   // 지금 도전
        internal static string Today => FirestoreFormat.DayOf(DateTime.UtcNow);

        public static string UserId => auth.UserId;   // 로그인 전이면 null
        public static event Action OnNicknameChanged;   // 닉네임을 저장하거나 초기화로 지웠을 때
        public static event Action<DuelRecord> OnDuelRecorded;   // 대결 기록이 들어왔을 때 (Offline이어도 알린다)
        public static bool Offline { get; set; }   // 켜면 서버에 쓰지도 받지도 않는다 (밸런스 시뮬레이션용)

        public static string Nickname => NicknameTag.TrySplit(PlayerPrefs.GetString(NICKNAME_KEY, ""), out _, out _) ? PlayerPrefs.GetString(NICKNAME_KEY) : "";   // "이름#번호", 정하지 않았으면 ""
        public static string TemporaryNickname => PlayerPrefs.GetString(TEMP_NICKNAME_KEY, "");   // 서버 등록 전 임시 이름, 없으면 ""
        public static string DisplayName => Nickname != "" ? Nickname : TemporaryNickname;          // 보여 줄 이름, 둘 다 없으면 ""
        public static DateTime ResetAvailableAt => new DateTime(long.Parse(PlayerPrefs.GetString(RESET_AT_KEY, "0")), DateTimeKind.Utc);   // 이 시각(UTC)부터 계정 초기화 가능

        /// <summary>미리 로그인하고 결과까지 난 저장을 정산한 뒤 내 RP를 받아 매칭 때 기다리지 않게 한다 (기다리지 않음, 로그인돼 있으면 바로 끝난다, Offline이면 안 한다).</summary>
        public static void SignIn()    
        {
            if (Offline)
            {
                return;
            }
            UniTask.Void(async () =>
            {
                if (await auth.SignIn(CancellationToken.None))
                {
                    await FinishSavedRun();
                    await RankServer.Load();
                }
            });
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

        /// <summary>새 도전을 시작한다 (저장한 도전은 포기하고, 서버에 남은 지난 도전을 정산한 뒤부터 승·패를 센다).</summary>
        public static void BeginRun()
        {
            PvpRun started = new PvpRun();
            Run = started;
            if (Offline)
            {
                return;
            }
            RunSave old = RunSaveStore.Current;
            RunSaveStore.Delete();
            UniTask.Void(async () =>
            {
                if (await ForfeitAsync(old))
                {
                    started.StartRanked(auth.UserId, Writer.State);
                    RunSaveStore.Refresh(started);
                }
            });
        }

        /// <summary>하던 도전을 포기한다 (저장을 지우고 참가비만 낸다).</summary>
        public static void Forfeit()
        {
            RunSave old = RunSaveStore.Current;
            RunSaveStore.Delete();
            Run = new PvpRun();   // 나가는 동안 끝난 대결은 세지 않는다
            ForfeitAsync(old).Forget();
        }

        /// <summary>저장한 도전이 서버 기록과 맞는지 보고 이어서 세게 한다 (맞지 않아도 RP 없이 이어할 수 있다).</summary>
        /// <param name="save">저장한 도전</param>
        /// <param name="done">결과를 받을 콜백</param>
        public static void ResumeRun(RunSave save, Action<EResumeResult> done)
        {
            Run = save.Server;
            UniTask.Void(async () => done(await ReconnectAsync(save)));
        }

        /// <summary>로그인 정보와 이름표·닉네임·순위를 지우고 새 익명 아이디로 다시 로그인한다 (24시간 동안 다시 못 한다).</summary>
        /// <param name="done">끝나면 부를 콜백 (로그인 실패여도 부른다)</param>
        public static void ResetAccount(Action done)
        {
            UniTask.Void(async () =>
            {
                if (await auth.SignIn(CancellationToken.None))
                {
                    await ReleaseNickname(Nickname);
                    await store.Delete(RankFormat.COLLECTION, RankFormat.RankId(RankServer.Season, auth.UserId), auth.IdToken);
                }
                auth.SignOut();
                Run = new PvpRun();   // 하던 도전은 새 계정의 RP로 세지 않는다
                Writer.Forget();
                RankServer.Forget();
                PlayerPrefs.DeleteKey(NICKNAME_KEY);
                PlayerPrefs.SetString(RESET_AT_KEY, DateTime.UtcNow.AddHours(RESET_COOLDOWN_HOURS).Ticks.ToString());
                PlayerPrefs.Save();
                OnNicknameChanged?.Invoke();
                if (await auth.SignIn(CancellationToken.None))
                {
                    await RankServer.Load();
                }
                done?.Invoke();
            });
        }

        /// <summary>내 배치를 맡아 두었다가 대결이 끝나면 결과와 한 묶음으로 올린다 (서버 쓰기를 줄인다, 같은 판·트로피에 올린 것은 덮어쓴다).</summary>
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
                Run.HoldCastle("", 0, 0);
                Debug.LogWarning($"[Pvp] 배치가 너무 커서 올리지 않음: {json.Length}자");
                return;
            }
            Run.HoldCastle(json, round, trophies);
        }

        /// <summary>내 배치를 올리는 쓰기 JSON을 만든다.</summary>
        /// <param name="json">배치 JSON</param>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">트로피 수</param>
        /// <returns>쓰기 JSON</returns>
        private static string ToCastleWrite(string json, int round, int trophies)
        {
            CastleEntry entry = new CastleEntry(auth.UserId, Nickname, Application.version, round, trophies, (float)random.NextDouble(), json, RankServer.Mine?.Tier);
            return FirestoreFormat.ToCastleWrite(store.Name(FirestoreFormat.COLLECTION, FirestoreFormat.CastleId(entry)), entry);
        }

        /// <summary>대결 기록을 알리고 맡아 둔 배치와 함께 서버에 남기며 도전의 승·패를 세고, 도전이 끝났으면 RP를 정산한다 (실패해도 게임은 계속된다).</summary>
        /// <param name="record">대결 기록</param>
        public static void RecordDuel(DuelRecord record)
        {
            OnDuelRecorded?.Invoke(record);
            if (Offline)
            {
                return;
            }
            string name = store.Name(FirestoreFormat.DUEL_COLLECTION, Guid.NewGuid().ToString("N"));   // 다시 보내도 같은 기록이 두 번 쌓이지 않게 먼저 정한다
            PvpRun current = Run;
            string opponentId = current.OpponentId;
            (string castleJson, int castleRound, int castleTrophies) = (current.CastleJson, current.CastleRound, current.CastleTrophies);
            current.HoldCastle("", 0, 0);
            UniTask.Void(async () =>
            {
                bool isSent = await Writer.Enqueue(state =>
                {
                    PlayerState next = current.IsRanked ? state.AddResult(Today, RankServer.Season, record.Won, record.Lost) : state.Touch(Today);
                    List<string> writes = new List<string> { FirestoreFormat.ToDuelWrite(name, record, auth.UserId, opponentId, Application.version) };
                    if (!string.IsNullOrEmpty(castleJson))
                    {
                        writes.Add(ToCastleWrite(castleJson, castleRound, castleTrophies));
                    }
                    return UniTask.FromResult(new PvpWrite(next, writes.ToArray()));
                });
                if (current.IsRanked && !isSent)
                {
                    current.IsRanked = false;   // 빠진 승패가 있으면 이 도전은 RP로 세지 않는다 (다음 도전 때 포기로 정산)
                    RunSaveStore.Refresh(current);
                }
                if (record.EndsRun)
                {
                    await FinishRun(current, record.Faction);
                }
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
                    RankServer.Rename().Forget();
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

        /// <summary>같은 티어·같은 판 → 모든 티어·같은 판 → 앞뒤 판 순으로 트로피 ±2 안을 검색해, 덜 만난 배치를 고르고 없으면 이미 본 배치라도 고른다.</summary>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">내 트로피 수</param>
        /// <param name="token">시간 초과 취소 토큰</param>
        /// <returns>배치 JSON, 없으면 null</returns>
        private static async UniTask<string> FindAsync(int round, int trophies, CancellationToken token)
        {
            Run.OpponentId = "";
            if (!await auth.SignIn(token))
            {
                return null;
            }
            List<CastleEntry> seen = new List<CastleEntry>();   // 안 만난 배치가 없을 때 고를 후보, 가까운 검색부터
            CastleEntry picked = RankServer.Mine != null ? await SearchAsync(round, trophies, RankServer.Mine.Tier, seen, token) : null;
            foreach (int searchRound in OpponentPicker.SearchRounds(round))
            {
                picked ??= await SearchAsync(searchRound, trophies, null, seen, token);
            }
            picked ??= seen.Count > 0 ? seen[0] : null;
            return picked != null ? Face(picked) : null;
        }

        /// <summary>한 판을 무작위 지점부터 검색하고, 고를 배치가 없으면 처음부터 한 번 더 받아 고른다.</summary>
        /// <param name="round">찾을 판 번호</param>
        /// <param name="trophies">내 트로피 수</param>
        /// <param name="tier">찾을 티어, 모두면 null</param>
        /// <param name="seen">이미 본 배치뿐이면 그중 하나를 넣을 목록</param>
        /// <param name="token">시간 초과 취소 토큰</param>
        /// <returns>덜 만난 배치, 없으면 null</returns>
        private static async UniTask<CastleEntry> SearchAsync(int round, int trophies, ERankTier? tier, List<CastleEntry> seen, CancellationToken token)
        {
            List<int> range = OpponentPicker.TrophyRange(round, trophies);
            if (range.Count == 0)
            {
                return null;
            }
            List<CastleEntry> entries = await store.Query(Application.version, round, range, (float)random.NextDouble(), tier, auth.IdToken, token);
            CastleEntry picked = OpponentPicker.Pick(entries, auth.UserId, trophies, Run.FacedPlayers, Run.FacedEntries, random);
            if (picked != null)
            {
                return picked;
            }
            entries.AddRange(await store.Query(Application.version, round, range, 0f, tier, auth.IdToken, token));
            picked = OpponentPicker.Pick(entries, auth.UserId, trophies, Run.FacedPlayers, Run.FacedEntries, random);
            CastleEntry any = picked == null ? OpponentPicker.PickAny(entries, auth.UserId, trophies, random) : null;
            if (any != null)
            {
                seen.Add(any);
            }
            return picked;
        }

        /// <summary>고른 배치를 이번 상대로 기억하고 만난 목록에 넣는다.</summary>
        /// <param name="entry">고른 배치</param>
        /// <returns>배치 JSON</returns>
        private static string Face(CastleEntry entry)
        {
            Run.OpponentId = entry.PlayerId;
            Run.FacedPlayers.Add(entry.PlayerId);
            Run.FacedEntries.Add(entry.Key);
            return entry.Json;
        }

        /// <summary>끝난 도전을 정산하고 저장을 지운다 (서버에 못 붙으면 저장을 남겨 다음 접속 때 정산한다).</summary>
        /// <param name="finished">끝난 도전</param>
        /// <param name="faction">도전한 종족</param>
        /// <returns>작업</returns>
        private static async UniTask FinishRun(PvpRun finished, string faction)
        {
            RankEntry before = RankServer.Mine;
            bool isSettled = finished.IsRanked && await RankServer.Settle(faction);
            finished.Settle(before, isSettled ? RankServer.Mine : null);
            if ((isSettled || !finished.IsRanked) && RunSaveStore.Current?.Server == finished)
            {
                RunSaveStore.Delete();
            }
        }

        /// <summary>도전을 포기해 정산한다 (첫 대결 중이었으면 1패를 먼저 남겨 참가비를 피하지 못하게 한다).</summary>
        /// <param name="save">저장해 둔 도전, 없으면 null</param>
        /// <returns>남은 도전이 없거나 정산했는지</returns>
        private static async UniTask<bool> ForfeitAsync(RunSave save)
        {
            if (save != null && save.Opponent != null && save.Server.IsRanked)
            {
                await Writer.Enqueue(state => UniTask.FromResult(state.IsRunning || save.Server.UserId != auth.UserId ? null : new PvpWrite(state.AddResult(Today, RankServer.Season, false, true))));
            }
            return await RankServer.Settle(null);
        }

        /// <summary>저장한 도전이 서버 기록과 맞는지 보고, 저장한 뒤 못 보낸 승패를 보낸다.</summary>
        /// <param name="save">저장한 도전</param>
        /// <returns>결과</returns>
        private static async UniTask<EResumeResult> ReconnectAsync(RunSave save)
        {
            if (!save.Server.IsRanked)
            {
                return EResumeResult.Ok;
            }
            if (await ReadPlayer() == null)
            {
                return EResumeResult.Unreachable;   // 줄에 넣으면 1분쯤 다시 해 보니 먼저 확인한다
            }
            int wins = 0;     // 못 보낸 승
            int losses = 0;   // 못 보낸 패
            bool isMatched = false;
            bool isSent = await Writer.Enqueue(state =>
            {
                wins = save.Trophies - state.Wins;
                losses = save.Losses - state.Losses;
                bool isSettled = save.IsOver && !state.IsRunning;   // 정산은 들어갔는데 저장을 지우기 전에 꺼졌다
                isMatched = save.Server.Matches(auth.UserId, state) && wins >= 0 && losses >= 0 && !isSettled;
                return UniTask.FromResult<PvpWrite>(null);   // 확인만 한다
            });
            for (int i = 0; isMatched && isSent && i < wins + losses; i++)
            {
                bool isWin = i < wins;
                isSent = await Writer.Enqueue(state => UniTask.FromResult(new PvpWrite(state.AddResult(Today, RankServer.Season, isWin, !isWin))));
            }
            return !isSent ? EResumeResult.Unreachable : isMatched ? EResumeResult.Ok : EResumeResult.Mismatch;
        }

        /// <summary>결과까지 났는데 정산하기 전에 꺼진 도전을 정산한다 (서버에 못 붙으면 다음에 다시 한다).</summary>
        /// <returns>작업</returns>
        private static async UniTask FinishSavedRun()
        {
            RunSave save = RunSaveStore.Current;
            if (save == null || !save.IsOver || save.Server == Run)
            {
                return;   // 지금 도전이면 RecordDuel이 정산한다
            }
            EResumeResult result = await ReconnectAsync(save);
            if (result == EResumeResult.Ok && save.Server.IsRanked && !await RankServer.Settle(save.Faction.ToString()) || result == EResumeResult.Unreachable)
            {
                return;
            }
            if (RunSaveStore.Current == save)
            {
                RunSaveStore.Delete();
            }
        }

        /// <summary>내 플레이어 문서를 받는다.</summary>
        /// <returns>플레이어 문서, 실패면 null</returns>
        private static async UniTask<PlayerState> ReadPlayer()
        {
            return await auth.SignIn(CancellationToken.None) ? await store.ReadPlayer(auth.UserId, auth.IdToken) : null;
        }

        /// <summary>쓰기 묶음에 플레이어 문서를 더해 보낸다 (보안 규칙이 한도와 승·패를 검사한다).</summary>
        /// <param name="write">보낼 묶음</param>
        /// <returns>성공했는지</returns>
        private static async UniTask<bool> Commit(PvpWrite write)
        {
            if (!await auth.SignIn(CancellationToken.None))
            {
                return false;
            }
            List<string> writes = new List<string>(write.Writes) { FirestoreFormat.ToPlayerWrite(store.Name(FirestoreFormat.PLAYER_COLLECTION, auth.UserId), write.Next) };
            PvpRun saved = RunSaveStore.Current?.Server;
            if (saved != null && saved.BeginWrite(auth.UserId, Writer.State, write.Next))
            {
                RunSaveStore.Refresh(saved);
            }
            bool isSent = await store.Commit(auth.IdToken, writes.ToArray());
            if (isSent && saved != null && saved.EndWrite(write.Next))
            {
                RunSaveStore.Refresh(saved);
            }
            return isSent;
        }

        /// <summary>내 순위표 줄을 받는다.</summary>
        /// <param name="season">시즌</param>
        /// <returns>순위표 줄(아직 없으면 RP 0), 실패면 null</returns>
        internal static async UniTask<RankEntry> ReadRank(int season)
        {
            return await auth.SignIn(CancellationToken.None) ? await store.ReadRank(season, auth.UserId, auth.IdToken) : null;
        }

        /// <summary>내 순위 문서를 쓰는 쓰기 JSON을 만든다.</summary>
        /// <param name="season">시즌</param>
        /// <param name="entry">순위표 줄</param>
        /// <returns>쓰기 JSON</returns>
        internal static string ToRankWrite(int season, RankEntry entry)
        {
            return RankFormat.ToRankWrite(store.Name(RankFormat.COLLECTION, RankFormat.RankId(season, entry.PlayerId)), season, entry);
        }

        /// <summary>순위표 위쪽을 받는다.</summary>
        /// <param name="season">시즌</param>
        /// <param name="limit">최대 줄 수</param>
        /// <param name="after">이 줄 다음부터 받는다, 처음부터면 null</param>
        /// <returns>RP가 높은 순서의 줄들, 실패면 null</returns>
        internal static async UniTask<List<RankEntry>> QueryTop(int season, int limit, RankEntry after)
        {
            return !Offline && await auth.SignIn(CancellationToken.None) ? await store.QueryTop(season, limit, after, auth.IdToken) : null;
        }

        /// <summary>RP가 더 높은 플레이어 수를 센다.</summary>
        /// <param name="season">시즌</param>
        /// <param name="rp">기준 RP</param>
        /// <returns>플레이어 수, 실패면 -1</returns>
        internal static async UniTask<int> CountAbove(int season, int rp)
        {
            return await auth.SignIn(CancellationToken.None) ? await store.CountAbove(season, rp, auth.IdToken) : -1;
        }

        /// <summary>서버에서도 내 것인 닉네임을 구한다 (남의 이름표로 순위를 올리면 규칙이 거부한다).</summary>
        /// <returns>이름#번호, 등록하지 않았거나 내 것이 아니면 빈 문자열, 확인하지 못했으면 null</returns>
        internal static async UniTask<string> OwnedNickname()
        {
            string nickname = Nickname;
            if (!NicknameTag.TrySplit(nickname, out string name, out int tag))
            {
                return "";
            }
            string owner = await store.ReadNicknameOwner(NicknameTag.Join(NicknameTag.BaseKey(name), tag), auth.IdToken);
            return owner == null ? null : owner == auth.UserId ? nickname : "";
        }
    }
}
