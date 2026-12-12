using System.Collections.Generic;

namespace Customer
{
    // 요청을 만들 수 있는 출처들 중에서 가중치로 하나를 뽑아 손님 요청을 만든다
    public class CustomerRequestGenerator
    {
        private readonly IReadOnlyList<CustomerRequestSource> sources;
        private readonly CustomerCatalog catalog;
        private readonly List<(CustomerRequest request, float weight)> candidates = new List<(CustomerRequest, float)>();

        /// <summary>요청 출처 목록과 아이템 목록으로 만든다.</summary>
        /// <param name="sources">요청 출처</param>
        /// <param name="catalog">아이템 목록</param>
        public CustomerRequestGenerator(IReadOnlyList<CustomerRequestSource> sources, CustomerCatalog catalog)
        {
            this.sources = sources;
            this.catalog = catalog;
        }

        /// <summary>손님 요청 하나를 만든다.</summary>
        /// <param name="progress">플레이어 진행 데이터</param>
        /// <param name="day">지난 날 수 (진행도)</param>
        /// <param name="random">난수 생성기</param>
        /// <returns>요청, 만들 수 있는 출처가 없으면 null</returns>
        public CustomerRequest Create(PlayerProgress progress, int day, System.Random random)
        {
            candidates.Clear();
            float total = 0f;
            foreach (CustomerRequestSource source in sources)
            {
                if (source == null || source.Weight <= 0f)
                {
                    continue;
                }
                CustomerRequest request = source.TryCreate(progress, catalog, day, random);
                if (request != null)
                {
                    candidates.Add((request, source.Weight));
                    total += source.Weight;
                }
            }
            double roll = random.NextDouble() * total;
            foreach ((CustomerRequest request, float weight) in candidates)
            {
                roll -= weight;
                if (roll < 0d)
                {
                    return request;
                }
            }
            return candidates.Count > 0 ? candidates[candidates.Count - 1].request : null;
        }
    }
}
