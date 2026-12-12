using System;
using System.Collections.Generic;
using Items;
using UnityEngine;

namespace Enemies
{
    // 적 하나의 전리품 드롭 테이블, 줄마다 따로 확률을 굴린다
    [Serializable]
    public class LootTable
    {
        [SerializeField] private List<LootDrop> drops = new List<LootDrop>();

        public IReadOnlyList<LootDrop> Drops => drops;

        /// <summary>줄마다 확률을 굴려 나온 전리품과 개수를 results에 채운다.</summary>
        /// <param name="random">난수 생성기</param>
        /// <param name="results">결과를 담을 목록 (먼저 비운다)</param>
        public void Roll(System.Random random, List<(LootData loot, int count)> results)
        {
            results.Clear();
            foreach (LootDrop drop in drops)
            {
                int count = drop.RollCount(random);
                if (count > 0) results.Add((drop.Loot, count));
            }
        }
    }
}
