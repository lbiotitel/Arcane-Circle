using System;
using Items;
using UnityEngine;

namespace Customer
{
    // 전리품 한 종류를 날짜만큼 커진 개수 범위로 사 가는 요청을 만든다
    [Serializable]
    public class LootRequestSource : CustomerRequestSource
    {
        [SerializeField, Min(1)] private int maxCount = 5;   // 0일에 한 번에 요청할 최대 개수
        [SerializeField, Min(1f)] private float dayGrowth = 1.15f;   // 하루마다 개수 범위에 곱하는 배율

        /// <summary>인스펙터용 기본 생성자.</summary>
        public LootRequestSource()
        {
        }

        /// <summary>등장 비율·최대 개수·하루 배율을 정해 만든다.</summary>
        /// <param name="weight">등장 비율</param>
        /// <param name="maxCount">0일에 한 번에 요청할 최대 개수</param>
        /// <param name="dayGrowth">하루마다 개수 범위에 곱하는 배율</param>
        public LootRequestSource(float weight, int maxCount, float dayGrowth) : base(weight)
        {
            this.maxCount = maxCount;
            this.dayGrowth = dayGrowth;
        }

        /// <summary>전체 전리품 중 하나를 골라, 날짜만큼 커진 개수 범위에서 요청한다 (가졌는지는 보지 않음).</summary>
        /// <param name="progress">플레이어 진행 데이터 (쓰지 않음)</param>
        /// <param name="catalog">아이템 목록</param>
        /// <param name="day">지난 날 수</param>
        /// <param name="random">난수</param>
        /// <returns>전리품 요청, 전리품 목록이 비면 null</returns>
        public override CustomerRequest TryCreate(PlayerProgress progress, CustomerCatalog catalog, int day, System.Random random)
        {
            if (catalog.Loots.Count == 0)
            {
                return null;
            }
            double scale = Math.Pow(dayGrowth, day);
            int min = Math.Max(1, (int)Math.Round(scale));
            int max = Math.Max(min, (int)Math.Round(maxCount * scale));
            LootData loot = catalog.Loots[random.Next(catalog.Loots.Count)];
            return new LootRequest(loot, random.Next(min, max + 1));
        }
    }
}
