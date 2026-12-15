using System.Collections.Generic;
using WagonSystem;

namespace RunSystem
{
    // 이번 판 덱, 계약 종족으로 덱과 시작 패를 만들고 부순 적의 부품 카드를 뽑거나 보상 카드를 더한다
    public class RunDeck
    {
        private const int START_RANDOM_CARDS = 2;   // 시작 패에서 성 말고 무작위로 주는 종족 카드 수

        private readonly IReadOnlyList<WagonPartData> allCards;   // 공용·종족 카드 전체
        private readonly List<WagonPartData> cards = new List<WagonPartData>();
        private readonly System.Random random = new System.Random();

        public IReadOnlyList<WagonPartData> Cards => cards;

        /// <summary>전체 카드를 받는다.</summary>
        /// <param name="allCards">공용·종족 카드 전체</param>
        public RunDeck(IReadOnlyList<WagonPartData> allCards)
        {
            this.allCards = allCards;
        }

        /// <summary>덱을 공용 + 계약 종족 카드로 만들고 시작 패(그 종족 성 1장과 무작위 종족 카드)를 돌려준다.</summary>
        /// <param name="faction">계약한 종족</param>
        /// <returns>시작 패</returns>
        public List<WagonPartData> Begin(EFaction faction)
        {
            cards.Clear();
            List<WagonPartData> hand = new List<WagonPartData>();
            List<WagonPartData> others = new List<WagonPartData>();
            foreach (WagonPartData card in allCards)
            {
                if (card.Faction != EFaction.Common && card.Faction != faction) continue;
                cards.Add(card);
                if (card.Faction == EFaction.Common) continue;
                if (card.Kind == EWagonPartKind.Castle) hand.Add(card);
                else others.Add(card);
            }
            Draw(others, hand.Count + START_RANDOM_CARDS, hand);
            return hand;
        }

        /// <summary>부순 적이 달고 있던 부품에서 겹치지 않게 뽑는다 (종족 부품 먼저, 그다음 공용 부품, 모자라면 그 종족의 다른 카드, 성은 나오지 않는다).</summary>
        /// <param name="enemy">부순 적 마차 조립 모델</param>
        /// <param name="faction">적 종족</param>
        /// <param name="count">뽑을 장 수</param>
        /// <param name="result">뽑은 카드를 채울 목록 (먼저 비운다)</param>
        public void RollSpoils(WagonLayout enemy, EFaction faction, int count, List<WagonPartData> result)
        {
            result.Clear();
            List<WagonPartData> own = new List<WagonPartData>();
            List<WagonPartData> common = new List<WagonPartData>();
            foreach (PlacedPart part in enemy.Placed)
            {
                if (part.Data.Kind == EWagonPartKind.Plank || part.Data.Kind == EWagonPartKind.Castle) continue;
                List<WagonPartData> group = part.Data.Faction == faction ? own : common;
                if (!group.Contains(part.Data)) group.Add(part.Data);
            }
            Draw(own, count, result);
            Draw(common, count, result);
            List<WagonPartData> others = new List<WagonPartData>();
            foreach (WagonPartData card in allCards) if (card.Faction == faction && card.Kind != EWagonPartKind.Castle && !result.Contains(card)) others.Add(card);
            Draw(others, count, result);
        }

        /// <summary>목록이 그 수만큼 찰 때까지 후보에서 하나씩 무작위로 옮긴다.</summary>
        /// <param name="candidates">후보 (뽑힌 카드는 빠진다)</param>
        /// <param name="count">채울 장 수</param>
        /// <param name="result">채울 목록</param>
        private void Draw(List<WagonPartData> candidates, int count, List<WagonPartData> result)
        {
            while (result.Count < count && candidates.Count > 0)
            {
                int index = random.Next(candidates.Count);
                result.Add(candidates[index]);
                candidates.RemoveAt(index);
            }
        }

        /// <summary>카드 한 장을 덱에 더한다.</summary>
        /// <param name="card">더할 카드</param>
        public void Add(WagonPartData card)
        {
            cards.Add(card);
        }
    }
}
