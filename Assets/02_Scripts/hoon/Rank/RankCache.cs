using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Rank
{
    // 받아 둔 순위표: PC에 저장해 게임을 껐다 켜도 한 시간 동안 다시 받지 않는다 (보여 주기만 하므로 고쳐도 서버 순위는 그대로다)
    [Serializable]
    public class RankCache
    {
        private const double FRESH_HOURS = 1d;   // 다시 받기까지의 시간

        [SerializeField] private int season;
        [SerializeField] private long updatedAt;   // 1등부터 새로 받은 시각 (UTC ticks)
        [SerializeField] private bool isEnd;       // 꼴찌까지 받았는지
        [SerializeField] private List<RankEntry> entries = new List<RankEntry>();   // 1등부터

        public DateTime UpdatedAt => new DateTime(updatedAt, DateTimeKind.Utc);
        public bool IsEnd => isEnd;
        public List<RankEntry> Entries => entries;

        /// <summary>아직 다시 받지 않아도 되는지 본다 (PC 시계를 뒤로 돌렸으면 새로 받는다).</summary>
        /// <param name="season">지금 시즌</param>
        /// <param name="now">지금 시각 (UTC)</param>
        /// <returns>그대로 써도 되는지</returns>
        public bool IsFresh(int season, DateTime now)
        {
            return this.season == season && updatedAt <= now.Ticks && now.Ticks - updatedAt < TimeSpan.FromHours(FRESH_HOURS).Ticks;
        }

        /// <summary>새로 받은 순위표를 만든다.</summary>
        /// <param name="season">시즌</param>
        /// <param name="now">받은 시각 (UTC)</param>
        /// <param name="top">1등부터 받은 줄들</param>
        /// <param name="isEnd">꼴찌까지 받았는지</param>
        /// <returns>순위표</returns>
        public static RankCache Create(int season, DateTime now, List<RankEntry> top, bool isEnd)
        {
            return new RankCache { season = season, updatedAt = now.Ticks, entries = top, isEnd = isEnd };
        }

        /// <summary>이어 받은 줄을 뒤에 붙인 새 순위표를 만든다 (그사이 RP가 바뀌어 두 번 온 사람은 앞 줄만 남긴다).</summary>
        /// <param name="more">이어 받은 줄들</param>
        /// <param name="isEnd">꼴찌까지 받았는지</param>
        /// <returns>합친 순위표, 받은 시각은 그대로다</returns>
        public RankCache Joined(List<RankEntry> more, bool isEnd)
        {
            HashSet<string> ids = new HashSet<string>();
            entries.ForEach(entry => ids.Add(entry.PlayerId));
            List<RankEntry> joined = new List<RankEntry>(entries);
            joined.AddRange(more.FindAll(entry => ids.Add(entry.PlayerId)));
            return Create(season, UpdatedAt, joined, isEnd);
        }

        /// <summary>파일에서 읽는다.</summary>
        /// <param name="path">파일 경로</param>
        /// <returns>저장한 순위표, 없거나 깨졌으면 빈 순위표</returns>
        public static RankCache Load(string path)
        {
            try
            {
                return File.Exists(path) ? JsonUtility.FromJson<RankCache>(File.ReadAllText(path)) ?? new RankCache() : new RankCache();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                return new RankCache();
            }
        }

        /// <summary>파일에 쓴다 (못 써도 다음에 다시 받으면 된다).</summary>
        /// <param name="path">파일 경로</param>
        public void Save(string path)
        {
            try
            {
                File.WriteAllText(path, JsonUtility.ToJson(this));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[Rank] 순위표를 저장하지 못함: {e.Message}");
            }
        }
    }
}
