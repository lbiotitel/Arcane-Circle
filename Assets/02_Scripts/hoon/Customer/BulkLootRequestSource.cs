using System;
using System.Collections.Generic;
using Items;
using UnityEngine;

namespace Customer
{
    // 도매상 손님: 많이 쌓인 전리품 한 종류를 보유량의 일정 비율만큼 싸게 사 가는 요청을 만든다
    [Serializable]
    public class BulkLootRequestSource : CustomerRequestSource
    {
        [SerializeField, Min(1)] private int minOwned = 30;               // 이만큼 이상 가진 종류만 산다
        [SerializeField, Range(0f, 1f)] private float minRatio = 0.2f;    // 보유량 중 사 가는 최소 비율
        [SerializeField, Range(0f, 1f)] private float maxRatio = 0.5f;    // 보유량 중 사 가는 최대 비율
        [SerializeField] private double priceScale = 0.8d;               // 기본가에 곱하는 배율 (도매 할인)

        private readonly List<LootData> eligible = new List<LootData>();

        /// <summary>인스펙터용 기본 생성자.</summary>
        public BulkLootRequestSource()
        {
        }

        /// <summary>등장 비율·최소 보유량·비율 범위·가격 배율을 정해 만든다.</summary>
        /// <param name="weight">등장 비율</param>
        /// <param name="minOwned">이만큼 이상 가진 종류만 산다</param>
        /// <param name="minRatio">보유량 중 사 가는 최소 비율</param>
        /// <param name="maxRatio">보유량 중 사 가는 최대 비율</param>
        /// <param name="priceScale">기본가에 곱하는 배율</param>
        public BulkLootRequestSource(float weight, int minOwned, float minRatio, float maxRatio, double priceScale) : base(weight)
        {
            this.minOwned = minOwned;
            this.minRatio = minRatio;
            this.maxRatio = maxRatio;
            this.priceScale = priceScale;
        }

        /// <summary>최소 보유량 이상인 종류 중 하나를 골라 보유량의 비율만큼 도매 요청을 만든다.</summary>
        /// <param name="progress">플레이어 진행 데이터</param>
        /// <param name="catalog">아이템 목록 (쓰지 않음)</param>
        /// <param name="day">지난 날 수 (쓰지 않음)</param>
        /// <param name="random">난수</param>
        /// <returns>도매 요청, 많이 가진 종류가 없으면 null</returns>
        public override CustomerRequest TryCreate(PlayerProgress progress, CustomerCatalog catalog, int day, System.Random random)
        {
            eligible.Clear();
            foreach (KeyValuePair<LootData, int> pair in progress.Loot.Counts)
            {
                if (pair.Value >= minOwned)
                {
                    eligible.Add(pair.Key);
                }
            }
            if (eligible.Count == 0)
            {
                return null;
            }
            LootData loot = eligible[random.Next(eligible.Count)];
            double ratio = minRatio + (maxRatio - minRatio) * random.NextDouble();
            int count = Math.Max(1, (int)Math.Floor(progress.Loot.Get(loot) * ratio));
            return new BulkLootRequest(loot, count, priceScale);
        }
    }
}
