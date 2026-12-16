using System;
using UnityEngine;

namespace Enemies
{
    // 층 하나에서 적에게 곱하는 배율 (체력·공격력)
    [Serializable]
    public struct FloorScale
    {
        public static readonly FloorScale One = new FloorScale(1f, 1f);   // 배율 없음

        [SerializeField, Min(0f)] private float hp;
        [SerializeField, Min(0f)] private float attack;

        public float Hp => hp;
        public float Attack => attack;

        /// <summary>두 배율로 만든다.</summary>
        /// <param name="hp">체력 배율</param>
        /// <param name="attack">공격력 배율</param>
        public FloorScale(float hp, float attack)
        {
            this.hp = hp;
            this.attack = attack;
        }
    }
}
