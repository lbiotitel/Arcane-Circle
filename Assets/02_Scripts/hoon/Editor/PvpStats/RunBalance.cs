using System;
using System.Collections.Generic;
using Pvp;
using Sim;
using UnityEngine;

namespace PvpStats
{
    // 런 밸런스 집계: 종족·성향별 클리어율, 판마다 버틴 비율, 판별 평균 경제, 봇 성향끼리 맞붙은 승률
    public static class RunBalance
    {
        /// <summary>런을 묶음 이름(종족·성향 등)마다 모아 성적을 낸다.</summary>
        /// <param name="runs">런 기록</param>
        /// <param name="keyOf">런의 묶음 이름</param>
        /// <returns>묶음마다 성적 (이름 순)</returns>
        public static List<RunGroupStat> ByGroup(List<RunRow> runs, Func<RunRow, string> keyOf)
        {
            Dictionary<string, List<RunRow>> groups = new Dictionary<string, List<RunRow>>();
            foreach (RunRow run in runs)
            {
                string key = keyOf(run);
                if (!groups.TryGetValue(key, out List<RunRow> group))
                {
                    group = new List<RunRow>();
                    groups[key] = group;
                }
                group.Add(run);
            }
            List<RunGroupStat> result = new List<RunGroupStat>();
            foreach (KeyValuePair<string, List<RunRow>> pair in groups)
            {
                result.Add(Summarize(pair.Key, pair.Value));
            }
            result.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            return result;
        }

        /// <summary>런 묶음 하나의 성적을 낸다.</summary>
        /// <param name="name">묶음 이름</param>
        /// <param name="runs">런 기록</param>
        /// <returns>성적</returns>
        public static RunGroupStat Summarize(string name, List<RunRow> runs)
        {
            int cleared = 0;
            float trophies = 0f;
            float rounds = 0f;
            foreach (RunRow run in runs)
            {
                cleared += run.Cleared ? 1 : 0;
                trophies += run.Trophies;
                rounds += run.Rounds;
            }
            int count = Mathf.Max(1, runs.Count);
            return new RunGroupStat(name, runs.Count, cleared, trophies / count, rounds / count);
        }

        /// <summary>판마다 아직 탈락하지 않은 런 비율을 낸다 (클리어한 런은 끝까지 버틴 것으로 센다).</summary>
        /// <param name="runs">런 기록</param>
        /// <param name="maxRound">마지막 판</param>
        /// <returns>(판, 버틴 비율) 점</returns>
        public static List<Vector2> Survival(List<RunRow> runs, int maxRound)
        {
            List<Vector2> points = new List<Vector2>();
            if (runs.Count == 0)
            {
                return points;
            }
            for (int round = 1; round <= maxRound; round++)
            {
                int eliminated = 0;
                foreach (RunRow run in runs)
                {
                    if (!run.Cleared && run.Rounds <= round)
                    {
                        eliminated++;
                    }
                }
                points.Add(new Vector2(round, 1f - (float)eliminated / runs.Count));
            }
            return points;
        }

        /// <summary>판 번호마다 준비·결과 기록의 평균을 낸다.</summary>
        /// <param name="rounds">판 기록</param>
        /// <returns>판 순서대로 평균</returns>
        public static List<RoundEconomy> ByRound(List<RoundRow> rounds)
        {
            SortedDictionary<int, RoundEconomy> sums = new SortedDictionary<int, RoundEconomy>();
            foreach (RoundRow row in rounds)
            {
                if (!sums.TryGetValue(row.Round, out RoundEconomy sum))
                {
                    sum = new RoundEconomy(row.Round);
                    sums[row.Round] = sum;
                }
                sum.Samples++;
                sum.GoldStart += row.GoldStart;
                sum.GoldSpent += row.GoldSpent;
                sum.GoldLeft += row.GoldLeft;
                sum.Rerolls += row.Rerolls;
                sum.Sold += row.Sold.Count;
                sum.Fusions += row.Fusions;
                sum.CellsFree += row.CellsFree;
                sum.BoardScore += row.BoardScore;
                sum.WinRate += row.Won ? 1f : 0f;
            }
            List<RoundEconomy> result = new List<RoundEconomy>(sums.Values);
            foreach (RoundEconomy economy in result)
            {
                economy.Average();
            }
            return result;
        }

        /// <summary>대결 기록의 양쪽 봇 성향(런 기록에서 찾음)마다 대결 수와 승률을 낸다 (미리 만든 배치와 붙은 대결은 뺀다).</summary>
        /// <param name="duels">대결 기록</param>
        /// <param name="runs">런 기록 (봇 아이디 → 성향)</param>
        /// <returns>(우리 성향, 상대 성향)마다 승률</returns>
        public static List<StyleMatchup> HeadToHead(List<DuelRow> duels, List<RunRow> runs)
        {
            Dictionary<string, string> styleOf = new Dictionary<string, string>();
            foreach (RunRow run in runs)
            {
                styleOf[run.PlayerId] = run.Style;
            }
            Dictionary<(string, string), StyleMatchup> pairs = new Dictionary<(string, string), StyleMatchup>();
            foreach (DuelRow duel in duels)
            {
                if (!styleOf.TryGetValue(duel.PlayerId, out string style) || string.IsNullOrEmpty(duel.OpponentId) || !styleOf.TryGetValue(duel.OpponentId, out string opponent))
                {
                    continue;
                }
                if (!pairs.TryGetValue((style, opponent), out StyleMatchup pair))
                {
                    pair = new StyleMatchup(style, opponent);
                    pairs[(style, opponent)] = pair;
                }
                pair.Games++;
                pair.Wins += duel.Won ? 1 : 0;
            }
            List<StyleMatchup> result = new List<StyleMatchup>(pairs.Values);
            result.Sort((a, b) => a.Style != b.Style ? string.CompareOrdinal(a.Style, b.Style) : string.CompareOrdinal(a.Opponent, b.Opponent));
            return result;
        }
    }
}
