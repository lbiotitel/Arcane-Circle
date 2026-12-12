using System;
using Items;
using UnityEngine;

namespace Enemies
{
    // 드롭 테이블 한 줄: 전리품, 나올 확률, 나올 때 개수 범위
    [Serializable]
    public class LootDrop
    {
        [SerializeField] private LootData loot;
        [SerializeField, Range(0f, 1f)] private float chance = 0.3f;
        [SerializeField] private Vector2Int countRange = new Vector2Int(1, 1);   // 나올 때 개수 최소·최대

        public LootData Loot => loot;
        public float Chance => chance;
        public Vector2Int CountRange => countRange;

        /// <summary>확률을 굴려 나온 개수를 정한다.</summary>
        /// <param name="random">난수 생성기</param>
        /// <returns>나온 개수, 안 나왔거나 전리품이 비었으면 0</returns>
        public int RollCount(System.Random random)
        {
            if (loot == null || random.NextDouble() >= chance) return 0;
            int min = Mathf.Max(0, countRange.x);
            return random.Next(min, Mathf.Max(min, countRange.y) + 1);
        }
    }
}
