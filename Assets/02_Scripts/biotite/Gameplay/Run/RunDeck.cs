using Items;
using System.Collections.Generic;
using WagonSystem;

namespace RunSystem
{
    // 이번 판 덱, 다른 종족의 성을 뺀 모든 카드를 담고 판마다의 등급 확률로 카드를 뽑는다 (같은 등급이면 모두 같은 확률)
    public class RunDeck
    {
        private const int START_RANDOM_CARDS = 2;   // 시작 패에서 성 말고 무작위로 주는 카드 수

        private static readonly EItemGrade[] Grades = { EItemGrade.Normal, EItemGrade.Rare, EItemGrade.Unique, EItemGrade.Legend };   // 상점에 나오는 등급

        private readonly IReadOnlyList<WagonPartData> allCards;   // 공용·종족 카드 전체
        private readonly RunMapData map;   // 판마다의 등급 확률
        private readonly List<WagonPartData> cards = new List<WagonPartData>();
        private readonly System.Random random = new System.Random();

        public IReadOnlyList<WagonPartData> Cards => cards;

        /// <summary>전체 카드를 받는다.</summary>
        /// <param name="allCards">공용·종족 카드 전체</param>
        /// <param name="map">등급 확률을 가진 판 규칙</param>
        public RunDeck(IReadOnlyList<WagonPartData> allCards, RunMapData map)
        {
            this.map = map;
            this.allCards = allCards;
        }

        /// <summary>덱을 채우고 시작 패(그 종족 성 1장과 무작위 카드)를 돌려준다.</summary>
        /// <param name="faction">고른 종족</param>
        /// <returns>시작 패</returns>
        public List<WagonPartData> Begin(FactionData faction)
        {
            cards.Clear();
            List<WagonPartData> hand = new List<WagonPartData>();
            List<WagonPartData> others = new List<WagonPartData>();
            foreach (WagonPartData card in allCards)
            {
                bool castle = card.Kind == EWagonPartKind.Castle;
                if (castle && card.Faction != faction.Faction) continue;
                cards.Add(card);
                if (castle) hand.Add(card);
                else if (map.GradeChance(1, card.Grade) > 0f) others.Add(card);   // 첫 판 상점에 없는 등급은 주지 않는다
            }
            while (others.Count > 0 && hand.Count < 1 + START_RANDOM_CARDS)
            {
                int index = random.Next(others.Count);
                hand.Add(others[index]);
                others.RemoveAt(index);
            }
            return hand;
        }

        /// <summary>그 판의 확률로 등급을 정하고 그 등급에서 카드 하나를 뽑는다 (카드는 줄지 않는다).</summary>
        /// <param name="round">판 번호</param>
        /// <returns>뽑은 카드, 그 등급 카드가 없으면 null</returns>
        public WagonPartData Draw(int round)
        {
            EItemGrade grade = DrawGrade(round);
            List<WagonPartData> candidates = cards.FindAll(card => card.Grade == grade);
            return candidates.Count > 0 ? candidates[random.Next(candidates.Count)] : null;
        }

        /// <summary>그 판의 확률로 등급을 정한다.</summary>
        /// <param name="round">판 번호</param>
        /// <returns>등급</returns>
        private EItemGrade DrawGrade(int round)
        {
            double total = 0d;
            foreach (EItemGrade grade in Grades) total += map.GradeChance(round, grade);
            double roll = random.NextDouble() * total;
            foreach (EItemGrade grade in Grades)
            {
                roll -= map.GradeChance(round, grade);
                if (roll < 0d) return grade;
            }
            return EItemGrade.Normal;
        }
    }
}
