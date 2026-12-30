using System;
using System.Collections.Generic;
using System.Linq;
using CastleSystem;
using Items;
using Random = System.Random;

namespace RunSystem
{
    // 공동 시장: 펼친 공용 기물을 하트가 적은 사람부터 하나씩 가져간다
    public class Market
    {
        private const int EXTRA_OFFERS = 1;    // 마지막 사람도 고를 수 있게 사람 수보다 더 놓는 수
        private const int GRADE_LEAD = 2;      // 상점보다 몇 판 앞선 등급 확률로 뽑을지

        private readonly List<PieceData> offers = new List<PieceData>();
        public IReadOnlyList<PieceData> Offers => offers;
        private readonly LobbyMember[] takers;   // 칸마다 가져간 사람, 남았으면 null

        private readonly List<LobbyMember> order;
        public IReadOnlyList<LobbyMember> Order => order;
        private int turn;
        public LobbyMember Current => turn < order.Count ? order[turn] : null;   // 지금 고를 사람, 끝났으면 null

        public event Action OnChanged;   // 누가 기물을 가져감

        /// <summary>고를 순서를 정하고 기물을 펼친다.</summary>
        /// <param name="alive">살아 있는 사람</param>
        /// <param name="pieces">기물 전체</param>
        /// <param name="map">등급 확률을 가진 판 규칙</param>
        /// <param name="round">다음 판 번호</param>
        /// <param name="random">난수</param>
        public Market(IEnumerable<LobbyMember> alive, IReadOnlyList<PieceData> pieces, RunMapData map, int round, Random random)
        {
            order = alive.OrderBy(member => member.Hearts).ThenBy(member => random.Next()).ToList();
            List<PieceData> pool = pieces.Where(piece => piece.Faction == EFaction.Common && !piece.IsShopExcluded && !piece.IsTower).ToList();
            int count = Math.Min(order.Count + EXTRA_OFFERS, pool.Count);
            while (offers.Count < count) offers.Add(Draw(pool, map, round + GRADE_LEAD, random));
            takers = new LobbyMember[offers.Count];
        }

        /// <summary>등급 확률을 무게로 삼아 기물 하나를 뽑아 목록에서 뺀다.</summary>
        /// <param name="pool">남은 공용 기물</param>
        /// <param name="map">판 규칙</param>
        /// <param name="round">등급 확률을 읽을 판 번호</param>
        /// <param name="random">난수</param>
        /// <returns>뽑은 기물</returns>
        private static PieceData Draw(List<PieceData> pool, RunMapData map, int round, Random random)
        {
            List<IGrouping<EItemGrade, PieceData>> grades = pool.GroupBy(piece => piece.Grade).ToList();
            double roll = random.NextDouble() * grades.Sum(grade => (double)map.GradeChance(round, grade.Key));
            IGrouping<EItemGrade, PieceData> chosen = grades[0];
            foreach (IGrouping<EItemGrade, PieceData> grade in grades)
            {
                double chance = map.GradeChance(round, grade.Key);
                if (chance <= 0d) continue;
                chosen = grade;
                roll -= chance;
                if (roll < 0d) break;
            }
            PieceData piece = chosen.ElementAt(random.Next(chosen.Count()));
            pool.Remove(piece);
            return piece;
        }

        /// <summary>그 칸을 가져간 사람을 준다.</summary>
        /// <param name="index">칸 번호</param>
        /// <returns>가져간 사람, 남았으면 null</returns>
        public LobbyMember TakerOf(int index)
        {
            return takers[index];
        }

        /// <summary>지금 차례인 사람이 기물을 가져가 창고에 넣고 다음 차례로 넘긴다.</summary>
        /// <param name="index">칸 번호</param>
        /// <returns>가져갔는지 (끝났거나 이미 나간 칸이면 false)</returns>
        public bool TryPick(int index)
        {
            if (Current == null || takers[index] != null) return false;
            takers[index] = Current;
            Current.Context.Layout.AddToStorage(offers[index]);
            turn++;
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>남은 기물 중 가장 비싼 것을 가져간다 (봇과 시간이 다 된 사람).</summary>
        public void PickBest()
        {
            int best = -1;
            for (int i = 0; i < offers.Count; i++) if (takers[i] == null && (best < 0 || offers[i].Price > offers[best].Price)) best = i;
            TryPick(best);
        }
    }
}
