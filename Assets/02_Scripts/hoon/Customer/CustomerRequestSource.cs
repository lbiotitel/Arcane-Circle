using System;
using UnityEngine;

namespace Customer
{
    // 손님 요청 한 종류의 등장 규칙, 창구 인스펙터에 SerializeReference 목록으로 넣는다
    [Serializable]
    public abstract class CustomerRequestSource
    {
        [SerializeField, Min(0f)] private float weight = 1f;   // 다른 출처와 비교한 등장 비율

        public float Weight => weight;

        /// <summary>인스펙터용 기본 생성자.</summary>
        protected CustomerRequestSource()
        {
        }

        /// <summary>등장 비율을 정해 만든다.</summary>
        /// <param name="weight">등장 비율</param>
        protected CustomerRequestSource(float weight)
        {
            this.weight = weight;
        }

        /// <summary>지금 상태로 요청을 하나 만든다.</summary>
        /// <param name="progress">플레이어 진행 데이터</param>
        /// <param name="catalog">아이템 목록</param>
        /// <param name="day">지난 날 수 (진행도)</param>
        /// <param name="random">난수 생성기</param>
        /// <returns>요청, 만들 수 없으면 null</returns>
        public abstract CustomerRequest TryCreate(PlayerProgress progress, CustomerCatalog catalog, int day, System.Random random);
    }
}
