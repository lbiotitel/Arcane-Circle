using System;
using System.Collections.Generic;

namespace Items
{
    // 가진 전리품의 종류별 개수, 외부는 이 클래스 메서드로만 전리품을 다룬다
    public class LootContainer
    {
        private readonly Dictionary<LootData, int> counts = new Dictionary<LootData, int>();

        // 전리품 개수 변경 (loot, old, new)
        public event Action<LootData, int, int> OnLootChanged;

        public IReadOnlyDictionary<LootData, int> Counts => counts;   // 얻은 순서대로 든 전리품별 개수

        /// <summary>가진 개수를 반환한다.</summary>
        /// <param name="loot">조회할 전리품</param>
        /// <returns>가진 개수, 없으면 0</returns>
        public int Get(LootData loot)
        {
            return loot != null && counts.TryGetValue(loot, out int count) ? count : 0;
        }

        /// <summary>전리품을 더한다. null이거나 0 이하면 무시한다.</summary>
        /// <param name="loot">더할 전리품</param>
        /// <param name="amount">더할 개수</param>
        public void Add(LootData loot, int amount)
        {
            if (loot == null || amount <= 0) return;
            int oldCount = Get(loot);
            counts[loot] = oldCount + amount;
            OnLootChanged?.Invoke(loot, oldCount, oldCount + amount);
        }

        /// <summary>개수가 충분하면 빼고 true를 반환한다. 0개가 되면 목록에서 지운다.</summary>
        /// <param name="loot">뺄 전리품</param>
        /// <param name="amount">뺄 개수 (0보다 커야 함)</param>
        /// <returns>뺐는지</returns>
        public bool TrySpend(LootData loot, int amount)
        {
            int oldCount = Get(loot);
            if (loot == null || amount <= 0 || oldCount < amount) return false;
            int newCount = oldCount - amount;
            if (newCount == 0) counts.Remove(loot);
            else counts[loot] = newCount;
            OnLootChanged?.Invoke(loot, oldCount, newCount);
            return true;
        }

        /// <summary>가진 전리품을 모두 버린다.</summary>
        public void Clear()
        {
            List<KeyValuePair<LootData, int>> removed = new List<KeyValuePair<LootData, int>>(counts);
            counts.Clear();
            foreach (KeyValuePair<LootData, int> pair in removed) OnLootChanged?.Invoke(pair.Key, pair.Value, 0);
        }

        /// <summary>가진 전리품을 모두 target에 더하고 자신은 비운다.</summary>
        /// <param name="target">옮겨 받을 보관함</param>
        /// <param name="moved">옮긴 전리품과 개수를 채울 목록 (먼저 비운다)</param>
        public void MoveAllTo(LootContainer target, List<(LootData loot, int count)> moved)
        {
            moved.Clear();
            foreach (KeyValuePair<LootData, int> pair in counts) moved.Add((pair.Key, pair.Value));
            counts.Clear();
            foreach ((LootData loot, int count) in moved)
            {
                target.Add(loot, count);
                OnLootChanged?.Invoke(loot, count, 0);
            }
        }
    }
}
