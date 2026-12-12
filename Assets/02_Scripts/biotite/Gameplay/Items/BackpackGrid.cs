using System;
using System.Collections.Generic;
using UnityEngine;

namespace Items
{
    // 전리품 격자 가방: 열린 칸에만 직사각형 전리품을 겹치지 않게 놓고, 회전하고, 같은 전리품은 최대 스택까지 한 자리에 쌓는다 (칸은 윗줄부터 열린다)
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
                if (Contains(item.Position, item.Size, cell)) return item;
            }
            return null;
        }

        /// <summary>전리품을 그 위치에 겹치지 않게 놓을 수 있는지 검사한다.</summary>
        /// <param name="loot">놓을 전리품</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotated">회전했는지</param>
        /// <param name="ignore">겹침 검사에서 뺄 자리 (옮기는 자기 자신), 없으면 null</param>
        /// <returns>놓을 수 있는지</returns>
        public bool CanPlace(LootData loot, Vector2Int position, bool rotated, BackpackItem ignore = null)
        {
            Vector2Int size = rotated ? new Vector2Int(loot.Size.y, loot.Size.x) : loot.Size;
            if (position.x < 0 || position.y < 0 || position.x + size.x > Width || position.y + size.y > Height) return false;
            if (!IsUnlocked(new Vector2Int(position.x + size.x - 1, position.y + size.y - 1))) return false;   // 윗줄부터 열리므로 오른쪽 아래 칸만 보면 된다
            foreach (BackpackItem item in items)
            {
                if (item != ignore && Overlaps(position, size, item.Position, item.Size)) return false;
            }
            return true;
        }

        /// <summary>전리품을 놓는다. 그 칸에 같은 전리품이 있으면 최대 스택까지 합친다.</summary>
        /// <param name="loot">놓을 전리품</param>
        /// <param name="count">놓을 개수</param>
        /// <param name="position">놓을 칸 (새 자리면 왼쪽 위 칸)</param>
        /// <param name="rotated">새 자리일 때 회전할지</param>
        /// <returns>못 놓고 남은 개수</returns>
        public int TryPlace(LootData loot, int count, Vector2Int position, bool rotated)
        {
            if (loot == null || count <= 0) return count;
            BackpackItem target = GetAt(position);
            int added;
            if (target != null)
            {
                if (target.Loot != loot) return count;
                added = Mathf.Min(count, loot.MaxStack - target.Count);
                if (added <= 0) return count;
                target.Count += added;
            }
            else
            {
                if (!CanPlace(loot, position, rotated)) return count;
                added = Mathf.Min(count, loot.MaxStack);
                items.Add(new BackpackItem(loot, added, position, rotated));
            }
            OnChanged?.Invoke();
            return count - added;
        }

        /// <summary>자리를 다른 위치로 옮기거나 회전한다.</summary>
        /// <param name="item">옮길 자리</param>
        /// <param name="position">새 왼쪽 위 칸</param>
        /// <param name="rotated">회전할지</param>
        /// <returns>옮겼는지</returns>
        public bool TryMove(BackpackItem item, Vector2Int position, bool rotated)
        {
            if (!items.Contains(item) || !CanPlace(item.Loot, position, rotated, item)) return false;
            item.Position = position;
            item.Rotated = rotated;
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

        /// <summary>직사각형 안에 칸이 들어 있는지 검사한다.</summary>
        /// <param name="position">직사각형 왼쪽 위 칸</param>
        /// <param name="size">직사각형 크기</param>
        /// <param name="cell">검사할 칸</param>
        /// <returns>들어 있는지</returns>
        private static bool Contains(Vector2Int position, Vector2Int size, Vector2Int cell)
        {
            return cell.x >= position.x && cell.x < position.x + size.x && cell.y >= position.y && cell.y < position.y + size.y;
        }

        /// <summary>두 직사각형이 겹치는지 검사한다.</summary>
        /// <param name="aPosition">첫째 왼쪽 위 칸</param>
        /// <param name="aSize">첫째 크기</param>
        /// <param name="bPosition">둘째 왼쪽 위 칸</param>
        /// <param name="bSize">둘째 크기</param>
        /// <returns>겹치는지</returns>
        private static bool Overlaps(Vector2Int aPosition, Vector2Int aSize, Vector2Int bPosition, Vector2Int bSize)
        {
            return aPosition.x < bPosition.x + bSize.x && bPosition.x < aPosition.x + aSize.x
                && aPosition.y < bPosition.y + bSize.y && bPosition.y < aPosition.y + aSize.y;
        }
    }
}
