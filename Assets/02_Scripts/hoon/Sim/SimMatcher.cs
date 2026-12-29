using System;
using System.Collections.Generic;
using Pvp;
using UnityEngine;
using Random = System.Random;

namespace Sim
{
    // 시뮬레이션 매칭: 봇들이 올린 배치를 메모리에 모으고 서버와 같은 규칙(OpponentPicker)으로 상대를 고른다
    public class SimMatcher
    {
        private readonly List<CastleEntry> pool = new List<CastleEntry>();
        private readonly Dictionary<string, int> indexByKey = new Dictionary<string, int>();   // CastleEntry.Key → pool 칸 (같은 판·트로피는 덮어쓴다)
        private readonly HashSet<string> facedPlayers = new HashSet<string>();
        private readonly HashSet<string> facedEntries = new HashSet<string>();
        private readonly Random random;

        public string BotId { get; private set; } = "";
        public string LastOpponentId { get; private set; } = "";   // 이번 대결 상대 봇, 미리 만든 배치면 ""
        public int PoolCount => pool.Count;

        /// <summary>난수 씨앗을 받는다.</summary>
        /// <param name="seed">난수 씨앗</param>
        public SimMatcher(int seed)
        {
            random = new Random(seed);
        }

        /// <summary>새 런을 시작한다 (이번 런에서 만난 상대를 비운다).</summary>
        /// <param name="botId">이번 런 봇 이름</param>
        public void BeginRun(string botId)
        {
            BotId = botId;
            LastOpponentId = "";
            facedPlayers.Clear();
            facedEntries.Clear();
        }

        /// <summary>봇 배치를 모은다 (같은 봇·판·트로피는 덮어쓴다).</summary>
        /// <param name="json">배치 JSON</param>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">트로피 수</param>
        public void Upload(string json, int round, int trophies)
        {
            CastleEntry entry = new CastleEntry(BotId, "", Application.version, round, trophies, (float)random.NextDouble(), json);
            if (indexByKey.TryGetValue(entry.Key, out int index))
            {
                pool[index] = entry;
                return;
            }
            indexByKey[entry.Key] = pool.Count;
            pool.Add(entry);
        }

        /// <summary>가까운 판부터 트로피 ±2 안에서, 안 만난 봇 → 안 본 배치 → 본 배치 순으로 하나를 준다.</summary>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">내 트로피 수</param>
        /// <param name="found">배치 JSON을 받을 콜백, 없으면 null (미리 만든 배치로 대신한다)</param>
        public void FindOpponent(int round, int trophies, Action<string> found)
        {
            LastOpponentId = "";
            CastleEntry fallback = null;
            foreach (int searchRound in OpponentPicker.SearchRounds(round))
            {
                List<int> range = OpponentPicker.TrophyRange(searchRound, trophies);
                List<CastleEntry> entries = pool.FindAll(entry => entry.Round == searchRound && range.Contains(entry.Trophies));
                CastleEntry picked = OpponentPicker.Pick(entries, BotId, trophies, facedPlayers, facedEntries, random);
                if (picked != null)
                {
                    found(Face(picked));
                    return;
                }
                fallback ??= OpponentPicker.PickAny(entries, BotId, trophies, random);
            }
            found(fallback != null ? Face(fallback) : null);
        }

        /// <summary>고른 배치를 이번 상대로 기억한다.</summary>
        /// <param name="entry">고른 배치</param>
        /// <returns>배치 JSON</returns>
        private string Face(CastleEntry entry)
        {
            LastOpponentId = entry.PlayerId;
            facedPlayers.Add(entry.PlayerId);
            facedEntries.Add(entry.Key);
            return entry.Json;
        }
    }
}
