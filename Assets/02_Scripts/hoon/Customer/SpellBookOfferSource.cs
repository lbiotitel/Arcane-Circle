using System;
using UnityEngine;

namespace Customer
{
    // 마법서 목록에서 하나를 골라 플레이어에게 파는 요청을 만든다
    [Serializable]
    public class SpellBookOfferSource : CustomerRequestSource
    {
        [SerializeField, Min(0)] private double priceScale = 0.8d;   // 마법서 기본가에 곱할 판매가 배율

        /// <summary>인스펙터용 기본 생성자.</summary>
        public SpellBookOfferSource()
        {
        }

        /// <summary>등장 비율과 판매가 배율을 정해 만든다.</summary>
        /// <param name="weight">등장 비율</param>
        /// <param name="priceScale">판매가 배율</param>
        public SpellBookOfferSource(float weight, double priceScale) : base(weight)
        {
            this.priceScale = priceScale;
        }

        /// <summary>마법서 하나를 골라 판매 요청을 만든다.</summary>
        /// <param name="progress">플레이어 진행 데이터 (쓰지 않음)</param>
        /// <param name="catalog">아이템 목록</param>
        /// <param name="day">지난 날 수 (쓰지 않음)</param>
        /// <param name="random">난수 생성기</param>
        /// <returns>요청, 마법서가 없으면 null</returns>
        public override CustomerRequest TryCreate(PlayerProgress progress, CustomerCatalog catalog, int day, System.Random random)
        {
            if (catalog.Books.Count == 0)
            {
                return null;
            }
            return new SpellBookOffer(catalog.Books[random.Next(catalog.Books.Count)], priceScale);
        }
    }
}
