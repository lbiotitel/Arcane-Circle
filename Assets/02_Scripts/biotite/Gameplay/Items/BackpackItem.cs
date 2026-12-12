using UnityEngine;

namespace Items
{
    // 가방 격자에 놓인 전리품 한 자리: 전리품, 개수, 왼쪽 위 칸, 회전 여부
    public class BackpackItem
    {
        public LootData Loot { get; }
        public int Count { get; internal set; }
        public Vector2Int Position { get; internal set; }
        public bool Rotated { get; internal set; }
        public Vector2Int Size => Rotated ? new Vector2Int(Loot.Size.y, Loot.Size.x) : Loot.Size;   // 회전을 반영한 차지 칸

        /// <summary>가방 한 자리를 만든다.</summary>
        /// <param name="loot">전리품</param>
        /// <param name="count">개수</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotated">회전했는지</param>
        public BackpackItem(LootData loot, int count, Vector2Int position, bool rotated)
        {
            Loot = loot;
            Count = count;
            Position = position;
            Rotated = rotated;
        }
    }
}
