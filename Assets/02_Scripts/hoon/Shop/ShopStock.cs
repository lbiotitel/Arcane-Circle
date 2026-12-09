using System;
using System.Collections.Generic;
using Currencies;
using Items;

namespace Shop
{
    // 등급 확률로 진열을 뽑고 품절 상태, 가격·구매·새로고침 규칙을 관리한다
    public class ShopStock
    {
        private readonly IReadOnlyList<ItemData> pool;
        private readonly IReadOnlyList<float> gradeWeights;
        private readonly int slotCount;
        private readonly double refreshPrice;
        private readonly double priceScale;
        private readonly Random random;
        private readonly List<ItemData> items = new List<ItemData>();
        private readonly List<bool> sold = new List<bool>();

        public int Count => items.Count;
        public double RefreshPrice => refreshPrice * priceScale;

        /// <summary>마법서 목록과 등급 확률로 상점을 만들고 처음 진열을 뽑는다.</summary>
        /// <param name="pool">진열될 수 있는 마법서 전체</param>
        /// <param name="gradeWeights">노말부터 등급 순서의 확률 가중치, 없는 등급은 0</param>
        /// <param name="slotCount">진열 칸 수</param>
        /// <param name="refreshPrice">배율 적용 전 새로고침 가격</param>
        /// <param name="priceScale">모든 가격에 곱할 배율 (기획서 economyScale)</param>
        /// <param name="random">진열에 쓸 난수</param>
        public ShopStock(IReadOnlyList<ItemData> pool, IReadOnlyList<float> gradeWeights, int slotCount, double refreshPrice, double priceScale, Random random)
        {
            this.pool = pool;
            this.gradeWeights = gradeWeights;
            this.slotCount = slotCount;
            this.refreshPrice = refreshPrice;
            this.priceScale = priceScale;
            this.random = random;
            Roll();
        }

        /// <summary>칸의 아이템을 반환한다.</summary>
        /// <param name="index">칸 번호</param>
        /// <returns>진열된 아이템</returns>
        public ItemData GetItem(int index)
        {
            return items[index];
        }

        /// <summary>칸이 팔렸는지 반환한다.</summary>
        /// <param name="index">칸 번호</param>
        /// <returns>팔렸으면 true</returns>
        public bool IsSold(int index)
        {
            return sold[index];
        }

        /// <summary>칸의 판매 가격을 반환한다.</summary>
        /// <param name="index">칸 번호</param>
        /// <returns>기본가 × 가격 배율</returns>
        public double GetPrice(int index)
        {
            return items[index].Price * priceScale;
        }

        /// <summary>안 팔린 칸이고 골드가 충분하면 차감하고 품절로 만든다.</summary>
        /// <param name="index">칸 번호</param>
        /// <param name="wallet">골드를 낼 재화 보관함</param>
        /// <returns>샀는지</returns>
        public bool TryBuy(int index, CurrencyContainer wallet)
        {
            if (index < 0 || index >= sold.Count || sold[index])
            {
                return false;
            }
            if (!wallet.TrySpend(ECurrencyType.Gold, GetPrice(index)))
            {
                return false;
            }
            sold[index] = true;
            return true;
        }

        /// <summary>새로고침 가격을 차감하고 모든 칸을 다시 뽑는다.</summary>
        /// <param name="wallet">골드를 낼 재화 보관함</param>
        /// <returns>새로고침했는지</returns>
        public bool TryRefresh(CurrencyContainer wallet)
        {
            if (!wallet.TrySpend(ECurrencyType.Gold, RefreshPrice))
            {
                return false;
            }
            Roll();
            return true;
        }

        /// <summary>칸마다 등급을 확률로 뽑고 그 등급에서 아직 안 나온 마법서를 고른다.</summary>
        private void Roll()
        {
            items.Clear();
            sold.Clear();
            for (int i = 0; i < slotCount; i++)
            {
                ItemData item = PickItem();
                if (item == null)
                {
                    break;
                }
                items.Add(item);
                sold.Add(false);
            }
        }

        /// <summary>남은 마법서가 있는 등급 중 확률로 하나를 뽑고 그 안에서 무작위로 고른다.</summary>
        /// <returns>고른 마법서, 남은 게 없으면 null</returns>
        private ItemData PickItem()
        {
            List<ItemData> candidates = new List<ItemData>();
            double total = 0d;
            foreach (ItemData item in pool)
            {
                double weight = GetWeight(item.Grade);
                if (weight > 0d && !items.Contains(item))
                {
                    candidates.Add(item);
                }
            }
            if (candidates.Count == 0)
            {
                return null;
            }

            // 등급 확률을 그 등급 후보 수로 나눠 책마다 가중치를 준다
            Dictionary<EItemGrade, int> gradeCounts = new Dictionary<EItemGrade, int>();
            foreach (ItemData item in candidates)
            {
                gradeCounts.TryGetValue(item.Grade, out int count);
                gradeCounts[item.Grade] = count + 1;
            }
            foreach (KeyValuePair<EItemGrade, int> pair in gradeCounts)
            {
                total += GetWeight(pair.Key);
            }

            double roll = random.NextDouble() * total;
            foreach (ItemData item in candidates)
            {
                roll -= GetWeight(item.Grade) / gradeCounts[item.Grade];
                if (roll < 0d)
                {
                    return item;
                }
            }
            return candidates[candidates.Count - 1];
        }

        /// <summary>등급의 확률 가중치를 반환한다.</summary>
        /// <param name="grade">아이템 등급</param>
        /// <returns>가중치, 정하지 않은 등급은 0</returns>
        private double GetWeight(EItemGrade grade)
        {
            int index = (int)grade;
            return index < gradeWeights.Count ? gradeWeights[index] : 0d;
        }
    }
}
