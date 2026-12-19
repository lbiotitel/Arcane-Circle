using System;
using System.Collections.Generic;
using System.Globalization;
using Pvp;

namespace PvpStats
{
    // 대결 기록을 거르고 기물·종족·판별로 집계한다 (순수 계산)
    public static class DuelStats
    {
        public const int MAX_PER_ACCOUNT_DAY = 50;   // 한 계정이 하루에 남긴 기록은 이만큼만 센다 (매크로 악용 막기)
        private const double KST_OFFSET_HOURS = 9d;

        /// <summary>조건에 맞는 기록만 남기고, 한 계정의 하루(한국 날짜) 기록은 앞에서부터 50판까지만 남긴다.</summary>
        /// <param name="rows">시간 순 대결 기록</param>
        /// <param name="filter">거르기 조건</param>
        /// <returns>남은 기록</returns>
        public static List<DuelRow> Filter(IReadOnlyList<DuelRow> rows, StatsFilter filter)
        {
            List<DuelRow> kept = new List<DuelRow>();
            Dictionary<string, int> perDay = new Dictionary<string, int>();
            foreach (DuelRow row in rows)
            {
                if ((filter.Version != "" && row.Version != filter.Version) || (filter.Faction != "" && row.Faction != filter.Faction)
                    || row.Round < filter.MinRound || row.Round > filter.MaxRound)
                {
                    continue;
                }
                string key = row.PlayerId + "_" + KoreanDate(row.Time);
                perDay.TryGetValue(key, out int count);
                if (count >= MAX_PER_ACCOUNT_DAY)
                {
                    continue;
                }
                perDay[key] = count + 1;
                kept.Add(row);
            }
            return kept;
        }

        /// <summary>기물마다 선택률·놓았을 때 승률·평균 피해 비중을 구한다 (한 대결에 같은 기물이 여럿이어도 한 번으로 센다).</summary>
        /// <param name="rows">거른 기록</param>
        /// <returns>기물 통계, 놓은 대결이 많은 순</returns>
        public static List<PieceStat> ByPiece(IReadOnlyList<DuelRow> rows)
        {
            Dictionary<string, (int picks, int wins, double shareSum, int shareCount)> sums = new Dictionary<string, (int picks, int wins, double shareSum, int shareCount)>();
            Dictionary<string, double> damageInDuel = new Dictionary<string, double>();
            foreach (DuelRow row in rows)
            {
                damageInDuel.Clear();
                double total = 0d;
                for (int i = 0; i < row.Pieces.Count; i++)
                {
                    double amount = i < row.Damage.Count ? row.Damage[i] : 0d;
                    damageInDuel.TryGetValue(row.Pieces[i], out double sum);
                    damageInDuel[row.Pieces[i]] = sum + amount;
                    total += amount;
                }
                foreach (KeyValuePair<string, double> piece in damageInDuel)
                {
                    sums.TryGetValue(piece.Key, out (int picks, int wins, double shareSum, int shareCount) stat);
                    stat.picks++;
                    stat.wins += row.Won ? 1 : 0;
                    if (total > 0d)
                    {
                        stat.shareSum += piece.Value / total;
                        stat.shareCount++;
                    }
                    sums[piece.Key] = stat;
                }
            }
            List<PieceStat> stats = new List<PieceStat>();
            foreach (KeyValuePair<string, (int picks, int wins, double shareSum, int shareCount)> entry in sums)
            {
                float share = entry.Value.shareCount > 0 ? (float)(entry.Value.shareSum / entry.Value.shareCount) : 0f;
                stats.Add(new PieceStat(entry.Key, entry.Value.picks, entry.Value.wins, rows.Count, share));
            }
            stats.Sort((a, b) => b.Picks != a.Picks ? b.Picks.CompareTo(a.Picks) : string.CompareOrdinal(a.Id, b.Id));
            return stats;
        }

        /// <summary>종족별 승률과 종족 대 종족 승률을 센다.</summary>
        /// <param name="rows">거른 기록</param>
        /// <returns>종족 통계</returns>
        public static FactionStat ByFaction(IReadOnlyList<DuelRow> rows)
        {
            FactionStat stat = new FactionStat();
            foreach (DuelRow row in rows)
            {
                stat.Add(row.Faction, row.EnemyFaction, row.Won);
            }
            return stat;
        }

        /// <summary>판 번호·종족마다 판 수와 승수를 센다.</summary>
        /// <param name="rows">거른 기록</param>
        /// <returns>판·종족 통계, 판 번호와 종족 순</returns>
        public static List<RoundStat> ByRound(IReadOnlyList<DuelRow> rows)
        {
            Dictionary<(int round, string faction), RoundStat> cells = new Dictionary<(int round, string faction), RoundStat>();
            foreach (DuelRow row in rows)
            {
                if (!cells.TryGetValue((row.Round, row.Faction), out RoundStat cell))
                {
                    cell = new RoundStat(row.Round, row.Faction);
                    cells[(row.Round, row.Faction)] = cell;
                }
                cell.Games++;
                cell.Wins += row.Won ? 1 : 0;
            }
            List<RoundStat> stats = new List<RoundStat>(cells.Values);
            stats.Sort((a, b) => a.Round != b.Round ? a.Round.CompareTo(b.Round) : string.CompareOrdinal(a.Faction, b.Faction));
            return stats;
        }

        /// <summary>서버 시각을 한국 날짜로 바꾼다.</summary>
        /// <param name="time">RFC 3339 UTC 시각</param>
        /// <returns>yyyy-MM-dd, 읽지 못하면 빈 문자열</returns>
        private static string KoreanDate(string time)
        {
            if (!DateTime.TryParse(time, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime utc))
            {
                return "";
            }
            return utc.AddHours(KST_OFFSET_HOURS).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
    }
}
