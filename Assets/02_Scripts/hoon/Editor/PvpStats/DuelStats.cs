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
        private const int PARTNER_COUNT = 5;   // 상세에 보일 같이 쓴 기물 수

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

        /// <summary>기물마다 선택률·놓았을 때 승률·평균 피해 비중과, 그 기물을 쓴 적 있는 종족에서 안 놓았을 때와의 승률 차를 구한다 (한 대결에 같은 기물이 여럿이어도 한 번으로 센다).</summary>
        /// <param name="rows">거른 기록</param>
        /// <returns>기물 통계, 놓은 대결이 많은 순</returns>
        public static List<PieceStat> ByPiece(IReadOnlyList<DuelRow> rows)
        {
            Dictionary<string, (int picks, int wins, double shareSum, int shareCount)> sums = new Dictionary<string, (int picks, int wins, double shareSum, int shareCount)>();
            Dictionary<string, double> damageInDuel = new Dictionary<string, double>();
            Dictionary<string, (int games, int wins)> factionTotals = new Dictionary<string, (int games, int wins)>();
            Dictionary<(string piece, string faction), (int picks, int wins)> byFaction = new Dictionary<(string piece, string faction), (int picks, int wins)>();
            foreach (DuelRow row in rows)
            {
                factionTotals.TryGetValue(row.Faction, out (int games, int wins) totals);
                factionTotals[row.Faction] = (totals.games + 1, totals.wins + (row.Won ? 1 : 0));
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
                    byFaction.TryGetValue((piece.Key, row.Faction), out (int picks, int wins) inFaction);
                    byFaction[(piece.Key, row.Faction)] = (inFaction.picks + 1, inFaction.wins + (row.Won ? 1 : 0));
                }
            }
            Dictionary<string, (int games, int wins)> without = new Dictionary<string, (int games, int wins)>();
            foreach (KeyValuePair<(string piece, string faction), (int picks, int wins)> entry in byFaction)
            {
                (int games, int wins) totals = factionTotals[entry.Key.faction];
                without.TryGetValue(entry.Key.piece, out (int games, int wins) sum);
                without[entry.Key.piece] = (sum.games + totals.games - entry.Value.picks, sum.wins + totals.wins - entry.Value.wins);
            }
            List<PieceStat> stats = new List<PieceStat>();
            foreach (KeyValuePair<string, (int picks, int wins, double shareSum, int shareCount)> entry in sums)
            {
                float share = entry.Value.shareCount > 0 ? (float)(entry.Value.shareSum / entry.Value.shareCount) : 0f;
                (int games, int wins) other = without[entry.Key];
                stats.Add(new PieceStat(entry.Key, entry.Value.picks, entry.Value.wins, rows.Count, share, other.games, other.wins));
            }
            stats.Sort((a, b) => b.Picks != a.Picks ? b.Picks.CompareTo(a.Picks) : string.CompareOrdinal(a.Id, b.Id));
            return stats;
        }

        /// <summary>종족별 승률과 종족 대 종족 승률을 센다.</summary>
        /// <param name="rows">거른 기록</param>
        /// <returns>종족 통계</returns>
        /// <summary>기물 하나의 판별 선택·승률, 같이 많이 놓인 기물, 상대로 만났을 때 우리 승률을 구한다.</summary>
        /// <param name="rows">거른 대결 기록</param>
        /// <param name="id">기물 id</param>
        /// <returns>상세</returns>
        public static PieceDetail Detail(IReadOnlyList<DuelRow> rows, string id)
        {
            PieceDetail detail = new PieceDetail(id);
            Dictionary<int, RoundStat> rounds = new Dictionary<int, RoundStat>();
            Dictionary<string, (int games, int wins)> partners = new Dictionary<string, (int games, int wins)>();
            HashSet<string> distinct = new HashSet<string>();
            foreach (DuelRow row in rows)
            {
                detail.RoundGames.TryGetValue(row.Round, out int games);
                detail.RoundGames[row.Round] = games + 1;
                if (Contains(row.EnemyPieces, id))
                {
                    detail.EnemyGames++;
                    detail.EnemyWins += row.Won ? 1 : 0;
                }
                distinct.Clear();
                distinct.UnionWith(row.Pieces);
                if (!distinct.Remove(id))
                {
                    continue;
                }
                if (!rounds.TryGetValue(row.Round, out RoundStat round))
                {
                    round = new RoundStat(row.Round, id);
                    rounds[row.Round] = round;
                }
                round.Games++;
                round.Wins += row.Won ? 1 : 0;
                foreach (string other in distinct)
                {
                    partners.TryGetValue(other, out (int games, int wins) pair);
                    partners[other] = (pair.games + 1, pair.wins + (row.Won ? 1 : 0));
                }
            }
            detail.ByRound.AddRange(rounds.Values);
            detail.ByRound.Sort((a, b) => a.Round.CompareTo(b.Round));
            foreach (KeyValuePair<string, (int games, int wins)> pair in partners)
            {
                detail.Partners.Add(new PartnerStat(pair.Key, pair.Value.games, pair.Value.wins));
            }
            detail.Partners.Sort((a, b) => b.Games != a.Games ? b.Games.CompareTo(a.Games) : string.CompareOrdinal(a.Id, b.Id));
            if (detail.Partners.Count > PARTNER_COUNT)
            {
                detail.Partners.RemoveRange(PARTNER_COUNT, detail.Partners.Count - PARTNER_COUNT);
            }
            return detail;
        }

        /// <summary>그 봇의 마지막 대결에서 기물마다 준 피해를 구한다.</summary>
        /// <param name="rows">대결 기록</param>
        /// <param name="playerId">봇 이름</param>
        /// <returns>기물 id → 피해 합, 기록이 없으면 비어 있음</returns>
        public static Dictionary<string, double> LastDamage(IReadOnlyList<DuelRow> rows, string playerId)
        {
            DuelRow last = null;
            foreach (DuelRow row in rows)
            {
                if (row.PlayerId == playerId && (last == null || row.Round >= last.Round))
                {
                    last = row;
                }
            }
            Dictionary<string, double> damage = new Dictionary<string, double>();
            if (last == null)
            {
                return damage;
            }
            for (int i = 0; i < last.Pieces.Count; i++)
            {
                damage.TryGetValue(last.Pieces[i], out double sum);
                damage[last.Pieces[i]] = sum + (i < last.Damage.Count ? last.Damage[i] : 0d);
            }
            return damage;
        }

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
        /// <summary>id 목록에 그 id가 있는지 본다.</summary>
        /// <param name="ids">id 목록</param>
        /// <param name="id">찾을 id</param>
        /// <returns>있는지</returns>
        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            foreach (string each in ids)
            {
                if (each == id)
                {
                    return true;
                }
            }
            return false;
        }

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
