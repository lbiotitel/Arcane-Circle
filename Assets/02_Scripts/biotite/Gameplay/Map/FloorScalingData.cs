using System.Collections.Generic;
using Enemies;
using UnityEngine;

namespace Maps
{
    // 층마다 적에게 곱할 체력·정수·공격력 배율 표, 0층부터 한 줄씩 적고 표보다 깊은 층은 마지막 줄을 쓴다
    [CreateAssetMenu(fileName = "NewFloorScalingData", menuName = "Map/Floor Scaling Data")]
    public class FloorScalingData : ScriptableObject
    {
        [SerializeField] private List<FloorScale> floors = new List<FloorScale>();

        public IReadOnlyList<FloorScale> Floors => floors;

        /// <summary>floor 층의 배율을 꺼낸다. 표가 비었으면 배율 없음, 표보다 깊으면 마지막 줄이다.</summary>
        /// <param name="floor">층 (0부터)</param>
        /// <returns>그 층의 배율</returns>
        public FloorScale Get(int floor)
        {
            if (floors.Count == 0) return FloorScale.One;
            return floors[Mathf.Clamp(floor, 0, floors.Count - 1)];
        }
    }
}
