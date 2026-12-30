using System.Collections.Generic;
using System;
using RunSystem;

namespace Rank
{
    // RP 규칙: 도전이 끝날 때 트로피와 우승 보너스로 RP를 주고 티어 참가비를 뺀다 (Firestore 보안 규칙과 같은 식)
    public static class RankRules
    {
        private const int RP_PER_TROPHY = 5;
        private const int CLEAR_BONUS = 10;
        private const int RP_PER_HEART = 2;   // 우승했을 때 남은 하트마다

        private static readonly int[] StartRps = { 0, 200, 500, 900, 1400, 2000, 2700 };   // ERankTier 순서, 이 RP부터 그 티어
        private static readonly int[] Fees = { 0, 10, 18, 24, 30, 36, 42 };                // ERankTier 순서

        /// <summary>RP에 맞는 티어를 구한다.</summary>
        /// <param name="rp">RP (0 이상)</param>
        /// <returns>티어</returns>
        public static ERankTier TierOf(int rp)
        {
            int tier = StartRps.Length - 1;
            while (tier > 0 && rp < StartRps[tier])
            {
                tier--;
            }
            return (ERankTier)tier;
        }

        /// <summary>도전 한 번에 내는 참가비를 구한다.</summary>
        /// <param name="tier">티어</param>
        /// <returns>참가비 (RP)</returns>
        public static int Fee(ERankTier tier)
        {
            return Fees[(int)tier];
        }

        /// <summary>끝난 도전으로 바뀌는 RP를 구한다 (포기는 트로피 0개로 넣는다, 결과 RP는 0 아래로 내려가지 않는다).</summary>
        /// <param name="rp">도전 전 RP</param>
        /// <param name="trophies">모은 트로피</param>
        /// <param name="hearts">남은 하트, 우승했을 때만 쓴다</param>
        /// <returns>더할 RP, 잃으면 음수</returns>
        public static int Delta(int rp, int trophies, int hearts)
        {
            int reward = trophies * RP_PER_TROPHY;
            if (trophies >= RunRecord.GOAL_TROPHIES)
            {
                reward += CLEAR_BONUS + hearts * RP_PER_HEART;
            }
            return Math.Max(-rp, reward - Fee(TierOf(rp)));
        }

        /// <summary>순위표에서 몇 등인지 구한다 (RP가 같으면 같은 등수).</summary>
        /// <param name="entries">RP가 높은 순서의 줄들</param>
        /// <param name="index">줄 번호 (0부터)</param>
        /// <returns>등수 (1부터)</returns>
        public static int RankAt(List<RankEntry> entries, int index)
        {
            return entries.FindIndex(entry => entry.Rp == entries[index].Rp) + 1;
        }
    }
}
