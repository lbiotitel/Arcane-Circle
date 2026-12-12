using System;
using System.Collections.Generic;
using Items;
using UnityEngine;

namespace Customer
{
    // 가진 전리품 중 한 종류를 1~최대 개수만큼 사 가는 요청을 만든다
    [Serializable]
    public class LootRequestSource : CustomerRequestSource
    {
        [SerializeField, Min(1)] private int maxCount = 5;   // 한 번에 요청할 최대 개수

        private readonly List<LootData> ownedBuffer = new List<LootData>();

        /// <summary>인스펙터용 기본 생성자.</summary>
        public LootRequestSource()
        {
        }

        /// <summary>등장 비율과 최대 개수를 정해 만든다.</summary>
        /// <param name="weight">등장 비율</param>
        /// <param name="maxCount">한 번에 요청할 최대 개수</param>
        public LootRequestSource(float weight, int maxCount) : base(weight)
        {
            this.maxCount = maxCount;
        }

        /// <summary>가진 전리품 중 하나를 골라 요청을 만든다.</summary>
        /// <param name="progress">플레이어 진행 데이터</param>
        /// <param name="catalog">아이템 목록 (쓰지 않음)</param>
        /// <param name="random">난수 생성기</param>
        /// <returns>요청, 가진 전리품이 없으면 null</returns>
        public override CustomerRequest TryCreate(PlayerProgress progress, CustomerCatalog catalog, System.Random random)
        {
            ownedBuffer.Clear();
            foreach (KeyValuePair<LootData, int> pair in progress.Loot.Counts)
            {
                if (pair.Value > 0)
                {
                    ownedBuffer.Add(pair.Key);
                }
            }
            if (ownedBuffer.Count == 0)
            {
                return null;
            }
            LootData loot = ownedBuffer[random.Next(ownedBuffer.Count)];
            int max = Math.Min(progress.Loot.Get(loot), maxCount);
            return new LootRequest(loot, random.Next(1, max + 1));
        }
    }
}
