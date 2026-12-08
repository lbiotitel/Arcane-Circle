using System.Collections.Generic;
using Currencies;
using Items;

namespace Shop
{
    // 상점 진열 목록과 품절 상태, 가격·구매·새로고침 규칙
    public class ShopStock
    {
        private readonly IReadOnlyList<ItemData> items;
        private readonly bool[] sold;
        private readonly double refreshPrice;
        private readonly double priceScale;

        public int Count => items.Count;
        public double RefreshPrice => refreshPrice * priceScale;

        /// <summary>진열할 아이템과 새로고침 가격, 가격 배율로 상점을 만든다.</summary>
        /// <param name="items">칸 순서대로 진열할 아이템</param>
        /// <param name="refreshPrice">배율 적용 전 새로고침 가격</param>
        /// <param name="priceScale">모든 가격에 곱할 배율 (기획서 economyScale)</param>
        public ShopStock(IReadOnlyList<ItemData> items, double refreshPrice, double priceScale)
        {
            this.items = items;
            this.refreshPrice = refreshPrice;
            this.priceScale = priceScale;
            sold = new bool[items.Count];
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
            if (index < 0 || index >= sold.Length || sold[index])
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

        /// <summary>새로고침 가격을 차감하고 팔린 칸을 모두 다시 채운다. 팔린 칸이 없어도 차감한다.</summary>
        /// <param name="wallet">골드를 낼 재화 보관함</param>
        /// <returns>새로고침했는지</returns>
        public bool TryRefresh(CurrencyContainer wallet)
        {
            if (!wallet.TrySpend(ECurrencyType.Gold, RefreshPrice))
            {
                return false;
            }
            for (int i = 0; i < sold.Length; i++)
            {
                sold[i] = false;
            }
            return true;
        }
    }
}
