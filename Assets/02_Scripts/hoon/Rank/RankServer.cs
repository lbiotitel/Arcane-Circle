using System;
using System.Collections.Generic;
using System.IO;
using Cysharp.Threading.Tasks;
using Pvp;
using UnityEngine;

namespace Rank
{
    // RP와 리더보드 입구: 끝난 도전을 서버의 승·패로 정산하고, 내 RP와 순위표를 받는다
    public static class RankServer
    {
        public const int SEASON = 1;              // 규칙이 크게 바뀌면 올려서 순위를 새로 시작한다
        private const int EDITOR_SEASON = 0;      // 에디터 Play는 실제 순위와 섞이지 않게 따로 쌓는다

        private static RankCache top;   // 받아 둔 순위표, 아직 파일에서 안 읽었으면 null

        private static string TopPath => Path.Combine(Application.persistentDataPath, Application.isEditor ? "ranks_editor.json" : "ranks.json");
        public static DateTime TopUpdatedAt => top.UpdatedAt;   // 순위표를 마지막으로 받은 시각 (UTC), FetchTop 뒤에 읽는다
        public static RankEntry Mine { get; private set; }   // 지금 시즌의 내 줄, 아직 못 받았으면 null
        public static event Action OnMineChanged;
        public static int Season => Application.isEditor ? EDITOR_SEASON : SEASON;

        /// <summary>끝났는데 정산하지 못한 도전을 정산하고 내 RP를 받는다 (이미 받았으면 바로 끝난다).</summary>
        /// <returns>작업</returns>
        public static async UniTask Load()
        {
            if (PvpServer.Offline || Mine != null && Mine.PlayerId == PvpServer.UserId)
            {
                return;
            }
            await PvpServer.Writer.Enqueue(state => state.IsFinished ? BuildSettle(state, null) : UniTask.FromResult<PvpWrite>(null));
            RankEntry entry = await PvpServer.ReadRank(Season);
            if (entry != null)
            {
                SetMine(entry);
            }
        }

        /// <summary>서버에 승·패가 남은 도전을 정산한다 (끝난 도전이면 보상을 받고, 아니면 포기라 참가비만 낸다).</summary>
        /// <param name="faction">도전한 종족, 모르면 null</param>
        /// <returns>남은 도전이 없거나 정산했는지</returns>
        public static UniTask<bool> Settle(string faction)
        {
            return PvpServer.Writer.Enqueue(state => state.IsRunning ? BuildSettle(state, faction) : UniTask.FromResult<PvpWrite>(null));
        }

        /// <summary>순위표 위쪽을 받는다 (한 시간 안에 받은 줄은 다시 쓰고 모자란 줄만 이어 받는다).</summary>
        /// <param name="count">몇 줄까지 받을지</param>
        /// <param name="done">RP가 높은 순서의 줄들을 받을 콜백, 실패면 null</param>
        public static void FetchTop(int count, Action<List<RankEntry>> done)
        {
            UniTask.Void(async () =>
            {
                top ??= RankCache.Load(TopPath);
                RankCache known = top;
                bool isFresh = known.IsFresh(Season, DateTime.UtcNow);
                int missing = isFresh ? count - known.Entries.Count : count;
                if (!isFresh || missing > 0 && !known.IsEnd)
                {
                    List<RankEntry> more = await PvpServer.QueryTop(Season, missing, isFresh && known.Entries.Count > 0 ? known.Entries[known.Entries.Count - 1] : null);
                    if (more == null)
                    {
                        done(null);
                        return;
                    }
                    bool isEnd = more.Count < missing;
                    known = isFresh ? known.Joined(more, isEnd) : RankCache.Create(Season, DateTime.UtcNow, more, isEnd);
                    top = known;
                    top.Save(TopPath);
                }
                done(known.Entries.GetRange(0, Math.Min(count, known.Entries.Count)));
            });
        }

        /// <summary>순위에 오른(RP가 0보다 큰) 사람 수를 받는다.</summary>
        /// <param name="done">사람 수를 받을 콜백, 실패면 -1</param>
        public static void FetchPlayerCount(Action<int> done)
        {
            UniTask.Void(async () => done(await PvpServer.CountAbove(Season, 0)));
        }

        /// <summary>내 순위를 받는다 (나보다 RP가 높은 사람 수 + 1).</summary>
        /// <param name="done">순위를 받을 콜백, RP가 없거나 실패면 0</param>
        public static void FetchMyRank(Action<int> done)
        {
            UniTask.Void(async () =>
            {
                await Load();
                int above = Mine != null && Mine.Rp > 0 ? await PvpServer.CountAbove(Season, Mine.Rp) : -1;
                done(above + 1);
            });
        }

        /// <summary>순위표의 내 닉네임을 지금 닉네임으로 바꾼다 (RP가 없으면 순위표에 안 나오니 넘어간다).</summary>
        /// <returns>바꿨거나 넘어갔는지</returns>
        public static UniTask<bool> Rename()
        {
            return PvpServer.Writer.Enqueue(async state =>
            {
                RankEntry old = await PvpServer.ReadRank(Season);
                string nickname = await PvpServer.OwnedNickname();
                if (old == null || nickname == null)
                {
                    return PvpWrite.Failed;
                }
                if (old.Rp == 0)
                {
                    return null;
                }
                RankEntry renamed = new RankEntry(old.PlayerId, nickname, old.Rp, old.BestTrophies, old.Faction);
                return new PvpWrite(state.Touch(PvpServer.Today), PvpServer.ToRankWrite(Season, renamed));
            });
        }

        /// <summary>내 줄을 잊는다 (계정이 바뀌었을 때).</summary>
        public static void Forget()
        {
            Mine = null;
        }

        /// <summary>서버의 승·패로 RP를 계산해 순위 문서를 쓰고 승·패를 비우는 묶음을 만든다.</summary>
        /// <param name="state">서버의 플레이어 문서</param>
        /// <param name="faction">도전한 종족, 모르면 null</param>
        /// <returns>보낼 묶음</returns>
        private static async UniTask<PvpWrite> BuildSettle(PlayerState state, string faction)
        {
            RankEntry old = await PvpServer.ReadRank(state.Season);
            string nickname = await PvpServer.OwnedNickname();
            if (old == null || nickname == null)
            {
                return PvpWrite.Failed;
            }
            RankEntry entry = Settled(old, state, nickname, faction);
            PvpWrite write = new PvpWrite(state.ClearRun(PvpServer.Today), PvpServer.ToRankWrite(state.Season, entry));
            if (state.Season == Season)
            {
                write.OnSent = () => SetMine(entry);
            }
            return write;
        }

        /// <summary>도전을 정산한 뒤의 순위표 줄을 구한다 (끝나지 않은 도전은 포기라 트로피 0개로 친다).</summary>
        /// <param name="old">정산 전 줄</param>
        /// <param name="state">도전의 승·패</param>
        /// <param name="nickname">지금 닉네임</param>
        /// <param name="faction">도전한 종족, 모르면 null</param>
        /// <returns>정산한 줄</returns>
        public static RankEntry Settled(RankEntry old, PlayerState state, string nickname, string faction)
        {
            int trophies = state.IsFinished ? state.Wins : 0;
            int hearts = Math.Max(0, PlayerState.MAX_LOSSES - state.Losses);
            int rp = old.Rp + RankRules.Delta(old.Rp, trophies, hearts);
            return new RankEntry(old.PlayerId, nickname, rp, Math.Max(old.BestTrophies, trophies), faction ?? old.Faction);
        }

        /// <summary>내 줄을 바꾸고 알린다.</summary>
        /// <param name="entry">새 줄</param>
        private static void SetMine(RankEntry entry)
        {
            Mine = entry;
            OnMineChanged?.Invoke();
        }
    }
}
