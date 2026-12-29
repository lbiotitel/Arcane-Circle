using System;
using System.Collections.Generic;

namespace Pvp
{
    // 상대를 찾을 판·트로피 범위를 정하고, 받은 줄 중 트로피가 가깝고 이번 플레이에서 덜 만난 배치를 고른다
    public static class OpponentPicker
    {
        private const int MAX_GAP = 2;           // 지금 판에서 앞뒤로 몇 판까지 찾을지
        private const int MAX_TROPHY_GAP = 2;    // 트로피를 몇 개 차이까지 볼지
        private const int MAX_TROPHIES = 9;      // 판을 시작할 때 가질 수 있는 최대 트로피 (10이면 클리어로 끝남)

        /// <summary>찾을 판 번호를 가까운 순서로 준다.</summary>
        /// <param name="round">지금 판 번호</param>
        /// <returns>판 번호 목록</returns>
        public static List<int> SearchRounds(int round)
        {
            List<int> rounds = new List<int> { round };
            for (int gap = 1; gap <= MAX_GAP; gap++)
            {
                if (round - gap >= 1)
                {
                    rounds.Add(round - gap);
                }
                rounds.Add(round + gap);
            }
            return rounds;
        }

        /// <summary>그 판에 있을 수 있는 트로피 중 내 트로피와 ±2 안의 값을 가까운 순서로 준다.</summary>
        /// <param name="round">찾을 판 번호</param>
        /// <param name="trophies">내 트로피 수</param>
        /// <returns>트로피 목록, 없으면 빈 목록</returns>
        public static List<int> TrophyRange(int round, int trophies)
        {
            int max = Math.Min(round - 1, MAX_TROPHIES);
            List<int> range = new List<int>();
            for (int gap = 0; gap <= MAX_TROPHY_GAP; gap++)
            {
                if (trophies - gap >= 0 && trophies - gap <= max)
                {
                    range.Add(trophies - gap);
                }
                if (gap > 0 && trophies + gap <= max)
                {
                    range.Add(trophies + gap);
                }
            }
            return range;
        }

        /// <summary>트로피가 가까운 순서로, 같은 거리에선 안 만난 플레이어 → 안 본 배치 순으로 하나를 고른다.</summary>
        /// <param name="entries">받은 줄</param>
        /// <param name="selfId">내 아이디</param>
        /// <param name="trophies">내 트로피 수</param>
        /// <param name="facedPlayers">이번 플레이에서 만난 플레이어</param>
        /// <param name="facedEntries">이번 플레이에서 본 배치 (CastleEntry.Key)</param>
        /// <param name="random">난수</param>
        /// <returns>고른 줄, 안 본 배치가 없으면 null</returns>
        public static CastleEntry Pick(IReadOnlyList<CastleEntry> entries, string selfId, int trophies, ICollection<string> facedPlayers, ICollection<string> facedEntries, Random random)
        {
            for (int gap = 0; gap <= MAX_TROPHY_GAP; gap++)
            {
                CastleEntry picked = PickAt(entries, selfId, trophies, gap, entry => !facedPlayers.Contains(entry.PlayerId), random)
                    ?? PickAt(entries, selfId, trophies, gap, entry => !facedEntries.Contains(entry.Key), random);
                if (picked != null)
                {
                    return picked;
                }
            }
            return null;
        }

        /// <summary>이미 본 배치라도 트로피가 가장 가까운 남의 배치 하나를 고른다.</summary>
        /// <param name="entries">받은 줄</param>
        /// <param name="selfId">내 아이디</param>
        /// <param name="trophies">내 트로피 수</param>
        /// <param name="random">난수</param>
        /// <returns>고른 줄, 남의 배치가 없으면 null</returns>
        public static CastleEntry PickAny(IReadOnlyList<CastleEntry> entries, string selfId, int trophies, Random random)
        {
            for (int gap = 0; gap <= MAX_TROPHY_GAP; gap++)
            {
                CastleEntry picked = PickAt(entries, selfId, trophies, gap, entry => true, random);
                if (picked != null)
                {
                    return picked;
                }
            }
            return null;
        }

        /// <summary>트로피 차이가 정확히 gap이고 조건에 맞는 남의 배치 중 하나를 무작위로 고른다.</summary>
        /// <param name="entries">받은 줄</param>
        /// <param name="selfId">내 아이디</param>
        /// <param name="trophies">내 트로피 수</param>
        /// <param name="gap">트로피 차이</param>
        /// <param name="allowed">고를 수 있는지</param>
        /// <param name="random">난수</param>
        /// <returns>고른 줄, 없으면 null</returns>
        private static CastleEntry PickAt(IReadOnlyList<CastleEntry> entries, string selfId, int trophies, int gap, Predicate<CastleEntry> allowed, Random random)
        {
            List<CastleEntry> candidates = new List<CastleEntry>();
            foreach (CastleEntry entry in entries)
            {
                if (entry.PlayerId != selfId && Math.Abs(entry.Trophies - trophies) == gap && allowed(entry))
                {
                    candidates.Add(entry);
                }
            }
            return candidates.Count > 0 ? candidates[random.Next(candidates.Count)] : null;
        }
    }
}
