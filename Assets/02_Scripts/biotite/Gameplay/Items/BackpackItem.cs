using System.Collections.Generic;
using UnityEngine;

namespace Items
{
    // 가방 격자에 놓인 전리품 한 자리: 전리품, 개수, 왼쪽 위 칸, 회전 단계
    public class BackpackItem
    {
        public LootData Loot { get; }
        public int Count { get; internal set; }
        public Vector2Int Position { get; internal set; }
        public int Rotation { get; internal set; }                              // 시계 방향 90° 단위 (0~3)
        public IReadOnlyList<Vector2Int> Cells => Loot.GetCells(Rotation);      // 회전을 반영한 차지 칸 (Position 기준)
        public Vector2Int Size => Loot.GetSize(Rotation);                       // 회전을 반영한 감싸는 크기

        /// <summary>가방 한 자리를 만든다.</summary>
        /// <param name="loot">전리품</param>
        /// <param name="count">개수</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        public BackpackItem(LootData loot, int count, Vector2Int position, int rotation)
        {
            Loot = loot;
            Count = count;
            Position = position;
            Rotation = rotation;
        }
    }
}
