using System;
using System.Collections.Generic;
using UnityEngine;

namespace Items
{
    // 전리품 격자 가방: 열린 칸에만 전리품을 칸 모양대로 겹치지 않게 놓고, 90°씩 회전하고, 같은 전리품 위에 놓으면 최대 스택까지 한 자리에 쌓는다 (칸은 윗줄부터 열린다)
    public class BackpackGrid
    {
        private readonly List<BackpackItem> items = new List<BackpackItem>();

        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<BackpackItem> Items => items;
        public int UnlockedCount { get; private set; }   // 윗줄부터 왼→오 순서로 열린 칸 수

        public event Action OnChanged;   // 놓기·옮기기·빼기로 내용이 바뀜

        /// <summary>빈 가방을 만든다.</summary>
        /// <param name="width">가로 칸 수</param>
        /// <param name="height">세로 칸 수</param>
        public BackpackGrid(int width, int height)
        {
            Width = width;
            Height = height;
            UnlockedCount = width * height;
        }

        /// <summary>열린 칸 수를 정한다 (윗줄부터 왼→오 순서). 0~전체 칸 수로 맞춘다.</summary>
        /// <param name="count">열 칸 수</param>
        public void SetUnlockedCount(int count)
        {
            count = Mathf.Clamp(count, 0, Width * Height);
            if (count == UnlockedCount) return;
            UnlockedCount = count;
            OnChanged?.Invoke();
        }

        /// <summary>칸이 열려 있는지 검사한다.</summary>
        /// <param name="cell">칸</param>
        /// <returns>가방 안이고 열린 칸인지</returns>
        public bool IsUnlocked(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height && cell.y * Width + cell.x < UnlockedCount;
        }

        /// <summary>칸에 놓인 자리를 찾는다.</summary>
        /// <param name="cell">칸</param>
        /// <returns>그 칸을 차지한 자리, 비었으면 null</returns>
        public BackpackItem GetAt(Vector2Int cell)
        {
            foreach (BackpackItem item in items)
            {
                if (Covers(item, cell)) return item;
            }
            return null;
        }

        /// <summary>전리품 모양의 모든 칸이 가방 안의 열린 빈칸인지 검사한다.</summary>
        /// <param name="loot">놓을 전리품</param>
        /// <param name="position">모양의 왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="ignore">겹침 검사에서 뺄 자리 (옮기는 자기 자신), 없으면 null</param>
        /// <returns>놓을 수 있는지</returns>
        public bool CanPlace(LootData loot, Vector2Int position, int rotation, BackpackItem ignore = null)
        {
            foreach (Vector2Int offset in loot.GetCells(rotation))
            {
                Vector2Int cell = position + offset;
                if (!IsUnlocked(cell)) return false;
                BackpackItem occupant = GetAt(cell);
                if (occupant != null && occupant != ignore) return false;
            }
            return true;
        }

        /// <summary>모양이 놓일 칸에 걸친 자리가 같은 전리품 하나뿐이고 더 쌓을 수 있으면 그 자리를 돌려준다.</summary>
        /// <param name="loot">놓을 전리품</param>
        /// <param name="position">모양의 왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="ignore">뺄 자리 (옮기는 자기 자신), 없으면 null</param>
        /// <returns>쌓을 자리, 없으면 null</returns>
        public BackpackItem FindStackTarget(LootData loot, Vector2Int position, int rotation, BackpackItem ignore = null)
        {
            BackpackItem target = null;
            foreach (Vector2Int offset in loot.GetCells(rotation))
            {
                BackpackItem occupant = GetAt(position + offset);
                if (occupant == null || occupant == ignore) continue;
                if (target != null && occupant != target) return null;   // 두 자리 이상에 걸치면 쌓지 않는다
                target = occupant;
            }
            return target != null && target.Loot == loot && target.Count < loot.MaxStack ? target : null;
        }

        /// <summary>전리품을 놓는다. 빈자리면 새 자리를, 같은 전리품 한 자리에 걸치면 최대 스택까지 합친다.</summary>
        /// <param name="loot">놓을 전리품</param>
        /// <param name="count">놓을 개수</param>
        /// <param name="position">모양의 왼쪽 위 칸</param>
        /// <param name="rotation">새 자리일 때 회전 단계</param>
        /// <returns>못 놓고 남은 개수</returns>
        public int TryPlace(LootData loot, int count, Vector2Int position, int rotation)
        {
            if (loot == null || count <= 0) return count;
            int added;
            if (CanPlace(loot, position, rotation))
            {
                added = Mathf.Min(count, loot.MaxStack);
                items.Add(new BackpackItem(loot, added, position, rotation));
            }
            else
            {
                BackpackItem target = FindStackTarget(loot, position, rotation);
                if (target == null) return count;
                added = Mathf.Min(count, loot.MaxStack - target.Count);
                target.Count += added;
            }
            OnChanged?.Invoke();
            return count - added;
        }

        /// <summary>자리를 다른 위치로 옮기거나 회전한다.</summary>
        /// <param name="item">옮길 자리</param>
        /// <param name="position">새 왼쪽 위 칸</param>
        /// <param name="rotation">새 회전 단계</param>
        /// <returns>옮겼는지</returns>
        public bool TryMove(BackpackItem item, Vector2Int position, int rotation)
        {
            if (!items.Contains(item) || !CanPlace(item.Loot, position, rotation, item)) return false;
            item.Position = position;
            item.Rotation = rotation;
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>자리에서 개수를 뺀다. 0이 되면 자리를 비운다.</summary>
        /// <param name="item">뺄 자리</param>
        /// <param name="count">뺄 개수</param>
        public void Remove(BackpackItem item, int count)
        {
            if (count <= 0 || !items.Contains(item)) return;
            item.Count -= Mathf.Min(count, item.Count);
            if (item.Count == 0) items.Remove(item);
            OnChanged?.Invoke();
        }

        /// <summary>가방을 비운다.</summary>
        public void Clear()
        {
            if (items.Count == 0) return;
            items.Clear();
            OnChanged?.Invoke();
        }

        /// <summary>전리품별 총개수를 센다.</summary>
        /// <returns>전리품별 개수</returns>
        public Dictionary<LootData, int> CountAll()
        {
            Dictionary<LootData, int> counts = new Dictionary<LootData, int>();
            foreach (BackpackItem item in items)
            {
                counts.TryGetValue(item.Loot, out int count);
                counts[item.Loot] = count + item.Count;
            }
            return counts;
        }

        /// <summary>자리의 모양이 그 칸을 차지하는지 검사한다.</summary>
        /// <param name="item">검사할 자리</param>
        /// <param name="cell">검사할 칸</param>
        /// <returns>차지하는지</returns>
        private static bool Covers(BackpackItem item, Vector2Int cell)
        {
            Vector2Int offset = cell - item.Position;
            foreach (Vector2Int shapeCell in item.Cells)
            {
                if (shapeCell == offset) return true;
            }
            return false;
        }
    }
}
