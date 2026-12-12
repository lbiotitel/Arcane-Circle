using UnityEngine;

namespace Customer
{
    // 요청이 수락될 때 창구가 넘겨주는 진행 데이터와 위치
    public class CustomerContext
    {
        public PlayerProgress Progress { get; }
        public Transform Customer { get; }
        public Transform Counter { get; }

        /// <summary>진행 데이터와 손님·카운터 위치로 만든다.</summary>
        /// <param name="progress">플레이어 진행 데이터</param>
        /// <param name="customer">손님 위치</param>
        /// <param name="counter">물건을 놓을 카운터 위치</param>
        public CustomerContext(PlayerProgress progress, Transform customer, Transform counter)
        {
            Progress = progress;
            Customer = customer;
            Counter = counter;
        }
    }
}
