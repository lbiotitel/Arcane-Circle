using System;
using UnityEngine;

namespace Enemies
{
    // 층 하나에서 적에게 곱하는 배율 (체력·정수·공격력)
    [Serializable]
    public struct FloorScale
    {
        public static readonly FloorScale One = new FloorScale(1f, 1f, 1f);   // 배율 없음

        [SerializeField, Min(0f)] private float hp;
        [SerializeField, Min(0f)] private float essence;
        [SerializeField, Min(0f)] private float attack;

        public float Hp => hp;
        public float Essence => essence;
        public float Attack => attack;

        /// <summary>세 배율로 만든다.</summary>
        /// <param name="hp">체력 배율</param>
        /// <param name="essence">정수 보상 배율</param>
        /// <param name="attack">공격력 배율</param>
        public FloorScale(float hp, float essence, float attack)
        {
            this.hp = hp;
            this.essence = essence;
            this.attack = attack;
        }
    }
}
