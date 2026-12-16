using System;
using System.Collections.Generic;

namespace Pvp
{
    // 상대를 찾을 판 순서를 정하고 받은 줄 중 남의 배치 하나를 고른다
    public static class OpponentPicker
    {
        private const int MAX_GAP = 2;   // 지금 판에서 앞뒤로 몇 판까지 찾을지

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

        /// <summary>내 것을 뺀 줄 중 하나를 무작위로 고른다.</summary>
        /// <param name="entries">받은 줄</param>
        /// <param name="selfId">내 아이디</param>
        /// <param name="random">난수</param>
        /// <returns>고른 줄, 없으면 null</returns>
        public static WagonEntry Pick(IReadOnlyList<WagonEntry> entries, string selfId, Random random)
        {
            List<WagonEntry> others = new List<WagonEntry>();
            foreach (WagonEntry entry in entries)
            {
                if (entry.PlayerId != selfId)
                {
                    others.Add(entry);
                }
            }
            return others.Count > 0 ? others[random.Next(others.Count)] : null;
        }
    }
}
