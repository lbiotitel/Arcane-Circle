using System.Collections.Generic;
using UnityEngine;

namespace Items
{
    // 몬스터가 떨어뜨리는 부산물, 장착하지 않고 손님에게 파는 거래 전용 아이템 (가방에서 칸 모양대로 차지한다)
    [CreateAssetMenu(fileName = "NewLootData", menuName = "Items/Loot Data")]
    public class LootData : ItemData
    {
        private const int ROTATION_COUNT = 4;

        [SerializeField] private Sprite icon;   // 정리 화면과 UI에 쓰는 아이콘 (PixelIcons16)

        [SerializeField] private List<Vector2Int> shape = new List<Vector2Int> { Vector2Int.zero };   // 가방에서 차지하는 칸 (왼쪽 위 기준, y는 아래로)
        [SerializeField, Min(1)] private int maxStack = 1;                                         // 가방 한 자리에 쌓을 수 있는 최대 개수
        private Vector2Int[][] rotatedCells;   // 회전 단계(0~3)마다 왼쪽 위로 붙인 칸, 처음 쓸 때 만든다

        public Sprite Icon => icon;
        public Vector2Int Size => GetSize(0);
        public int MaxStack => maxStack;

        /// <summary>회전 단계만큼 시계 방향으로 90°씩 돌린 칸을 왼쪽 위로 붙여 돌려준다.</summary>
        /// <param name="rotation">회전 단계 (4로 나눈 나머지를 쓴다)</param>
        /// <returns>차지하는 칸</returns>
        public IReadOnlyList<Vector2Int> GetCells(int rotation)
        {
            if (rotatedCells == null) BuildRotations();
            return rotatedCells[((rotation % ROTATION_COUNT) + ROTATION_COUNT) % ROTATION_COUNT];
        }

        /// <summary>회전한 모양을 감싸는 칸 수(가로×세로)를 구한다.</summary>
        /// <param name="rotation">회전 단계</param>
        /// <returns>감싸는 크기</returns>
        public Vector2Int GetSize(int rotation)
        {
            Vector2Int size = Vector2Int.zero;
            foreach (Vector2Int cell in GetCells(rotation)) size = Vector2Int.Max(size, cell + Vector2Int.one);
            return size;
        }

        /// <summary>인스펙터에서 모양을 고치면 회전 캐시를 버린다.</summary>
        private void OnValidate()
        {
            rotatedCells = null;
        }

        /// <summary>겹친 칸을 빼고 왼쪽 위로 붙인 모양에서 네 방향 회전을 만든다 (비었으면 한 칸).</summary>
        private void BuildRotations()
        {
            List<Vector2Int> cells = new List<Vector2Int>();
            if (shape != null) foreach (Vector2Int cell in shape) if (!cells.Contains(cell)) cells.Add(cell);
            if (cells.Count == 0) cells.Add(Vector2Int.zero);
            rotatedCells = new Vector2Int[ROTATION_COUNT][];
            rotatedCells[0] = Normalize(cells);
            for (int i = 1; i < ROTATION_COUNT; i++)
            {
                int height = 0;
                foreach (Vector2Int cell in rotatedCells[i - 1]) height = Mathf.Max(height, cell.y + 1);
                List<Vector2Int> turned = new List<Vector2Int>();
                foreach (Vector2Int cell in rotatedCells[i - 1]) turned.Add(new Vector2Int(height - 1 - cell.y, cell.x));   // y가 아래인 격자에서 시계 방향 90°
                rotatedCells[i] = Normalize(turned);
            }
        }

        /// <summary>가장 왼쪽·위 칸이 0이 되게 옮긴다.</summary>
        /// <param name="cells">칸 목록</param>
        /// <returns>옮긴 칸</returns>
        private static Vector2Int[] Normalize(List<Vector2Int> cells)
        {
            Vector2Int min = cells[0];
            foreach (Vector2Int cell in cells) min = Vector2Int.Min(min, cell);
            Vector2Int[] result = new Vector2Int[cells.Count];
            for (int i = 0; i < cells.Count; i++) result[i] = cells[i] - min;
            return result;
        }
    }
}
