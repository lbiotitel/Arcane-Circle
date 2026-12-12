using System.Collections.Generic;
using Items;

namespace Customer
{
    // 가진 전리품 중에서 사 갈 요청을, 없거나 확률에 안 걸리면 마법서 판매 요청을 만든다
    public class CustomerRequestGenerator
    {
        private readonly IReadOnlyList<LootData> lootPool;
        private readonly IReadOnlyList<SpellBookData> bookPool;
        private readonly int maxLootCount;
        private readonly float lootChance;
        private readonly double bookPriceScale;
        private readonly List<LootData> ownedBuffer = new List<LootData>();

        /// <summary>전리품·마법서 목록과 요청 규칙으로 만든다.</summary>
        /// <param name="lootPool">전체 전리품</param>
        /// <param name="bookPool">손님이 팔 수 있는 마법서</param>
        /// <param name="maxLootCount">한 번에 요청할 최대 개수</param>
        /// <param name="lootChance">전리품을 가졌을 때 전리품 요청이 나올 확률 (0~1)</param>
        /// <param name="bookPriceScale">마법서 판매가 배율</param>
        public CustomerRequestGenerator(IReadOnlyList<LootData> lootPool, IReadOnlyList<SpellBookData> bookPool, int maxLootCount, float lootChance, double bookPriceScale)
        {
            this.lootPool = lootPool;
            this.bookPool = bookPool;
            this.maxLootCount = maxLootCount;
            this.lootChance = lootChance;
            this.bookPriceScale = bookPriceScale;
        }

        /// <summary>손님 요청 하나를 만든다.</summary>
        /// <param name="owned">가진 전리품</param>
        /// <param name="random">난수 생성기</param>
        /// <returns>요청, 만들 게 없으면 null</returns>
        public CustomerRequest Create(LootContainer owned, System.Random random)
        {
            ownedBuffer.Clear();
            foreach (LootData loot in lootPool)
            {
                if (owned.Get(loot) > 0)
                {
                    ownedBuffer.Add(loot);
                }
            }
            if (ownedBuffer.Count > 0 && random.NextDouble() < lootChance)
            {
                LootData loot = ownedBuffer[random.Next(ownedBuffer.Count)];
                int max = System.Math.Min(owned.Get(loot), maxLootCount);
                return new LootRequest(loot, random.Next(1, max + 1));
            }
            if (bookPool.Count > 0)
            {
                return new SpellBookOffer(bookPool[random.Next(bookPool.Count)], bookPriceScale);
            }
            return null;
        }
    }
}
