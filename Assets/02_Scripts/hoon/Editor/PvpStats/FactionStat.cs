using System.Collections.Generic;

namespace PvpStats
{
    // 종족별 판 수·승수와 종족 대 종족 판 수·승수
    public class FactionStat
    {
        private readonly Dictionary<string, (int games, int wins)> totals = new Dictionary<string, (int games, int wins)>();
        private readonly Dictionary<(string mine, string enemy), (int games, int wins)> versus = new Dictionary<(string mine, string enemy), (int games, int wins)>();

        public List<string> Factions { get; } = new List<string>();   // 기록에 나온 종족 (우리·상대 모두), 이름 순

        /// <summary>대결 하나를 센다.</summary>
        /// <param name="mine">우리 종족</param>
        /// <param name="enemy">상대 종족</param>
        /// <param name="won">이겼는지</param>
        public void Add(string mine, string enemy, bool won)
        {
            int win = won ? 1 : 0;
            totals.TryGetValue(mine, out (int games, int wins) total);
            totals[mine] = (total.games + 1, total.wins + win);
            versus.TryGetValue((mine, enemy), out (int games, int wins) pair);
            versus[(mine, enemy)] = (pair.games + 1, pair.wins + win);
            AddFaction(mine);
            AddFaction(enemy);
        }

        /// <summary>그 종족으로 한 판 수와 이긴 수를 준다.</summary>
        /// <param name="faction">종족</param>
        /// <returns>판 수, 이긴 수</returns>
        public (int games, int wins) Of(string faction)
        {
            totals.TryGetValue(faction, out (int games, int wins) total);
            return total;
        }

        /// <summary>mine 종족이 enemy 종족을 만난 판 수와 이긴 수를 준다.</summary>
        /// <param name="mine">우리 종족</param>
        /// <param name="enemy">상대 종족</param>
        /// <returns>판 수, 이긴 수</returns>
        public (int games, int wins) Versus(string mine, string enemy)
        {
            versus.TryGetValue((mine, enemy), out (int games, int wins) pair);
            return pair;
        }

        /// <summary>처음 나온 종족을 이름 순 자리에 넣는다.</summary>
        /// <param name="faction">종족</param>
        private void AddFaction(string faction)
        {
            if (string.IsNullOrEmpty(faction) || Factions.Contains(faction))
            {
                return;
            }
            Factions.Add(faction);
            Factions.Sort(string.CompareOrdinal);
        }
    }
}
