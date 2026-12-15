using System.Collections.Generic;
using WagonSystem;

namespace RunSystem
{
    // 이번 판 덱, 계약 종족으로 덱과 시작 패를 만들고 부순 적의 부품 카드를 뽑거나 보상 카드를 더한다
    public class RunDeck
    {
        private const int START_PLANKS = 2;   // 시작할 때 주는 판자 수

        private readonly IReadOnlyList<WagonPartData> allCards;   // 공용·종족 카드 전체
        private readonly WagonPartData startPlank;
        private readonly WagonPartData startTurret;   // 시작 카드에 포탑이 없으면 주는 기본 포탑
        private readonly List<WagonPartData> cards = new List<WagonPartData>();
        private readonly System.Random random = new System.Random();

        public IReadOnlyList<WagonPartData> Cards => cards;

        /// <summary>전체 카드와 시작 판자·기본 포탑을 받는다.</summary>
        /// <param name="allCards">공용·종족 카드 전체</param>
        /// <param name="startPlank">시작할 때 주는 판자</param>
        /// <param name="startTurret">시작 카드에 포탑이 없으면 주는 기본 포탑</param>
        public RunDeck(IReadOnlyList<WagonPartData> allCards, WagonPartData startPlank, WagonPartData startTurret)
        {
            this.allCards = allCards;
            this.startPlank = startPlank;
            this.startTurret = startTurret;
        }

        /// <summary>덱을 공용 + 계약 종족 카드로 만들고 시작 패(판자·종족 카드·필요하면 기본 포탑)를 돌려준다.</summary>
        /// <param name="faction">계약한 종족</param>
        /// <param name="factionCards">시작 패에 넣을 종족 카드 수</param>
        /// <returns>시작 패</returns>
        public List<WagonPartData> Begin(EFaction faction, int factionCards)
        {
            cards.Clear();
            foreach (WagonPartData card in allCards) if (card.Faction == EFaction.Common || card.Faction == faction) cards.Add(card);
            List<WagonPartData> hand = new List<WagonPartData>();
            for (int i = 0; i < START_PLANKS; i++) hand.Add(startPlank);
            List<WagonPartData> rolled = new List<WagonPartData>();
            Roll(faction, factionCards, rolled);
            hand.AddRange(rolled);
            if (!rolled.Exists(card => card.Kind == EWagonPartKind.Turret)) hand.Add(startTurret);
            return hand;
        }

        /// <summary>그 종족 카드에서 겹치지 않게 몇 장을 뽑는다.</summary>
        /// <param name="faction">종족</param>
        /// <param name="count">뽑을 장 수</param>
        /// <param name="result">뽑은 카드를 채울 목록 (먼저 비운다)</param>
        public void Roll(EFaction faction, int count, List<WagonPartData> result)
        {
            result.Clear();
            List<WagonPartData> candidates = new List<WagonPartData>();
            foreach (WagonPartData card in allCards) if (card.Faction == faction) candidates.Add(card);
            Draw(candidates, count, result);
        }

        /// <summary>부순 적이 달고 있던 부품에서 겹치지 않게 뽑는다 (종족 부품 먼저, 그다음 공용 부품, 모자라면 그 종족의 다른 카드).</summary>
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
                if (part.Data.Kind == EWagonPartKind.Plank) continue;
                List<WagonPartData> group = part.Data.Faction == faction ? own : common;
                if (!group.Contains(part.Data)) group.Add(part.Data);
            }
            Draw(own, count, result);
            Draw(common, count, result);
            List<WagonPartData> others = new List<WagonPartData>();
            foreach (WagonPartData card in allCards) if (card.Faction == faction && !result.Contains(card)) others.Add(card);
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
