using System.Collections.Generic;

namespace Maps
{
    // 생성된 지도 한 장: 층별 노드 목록(열 순), 마지막 층은 보스 하나
    public class MapGraph
    {
        private readonly List<MapNode>[] floors;

        public int Seed { get; }
        public int ColumnCount { get; }
        public int FloorCount => floors.Length;
        public MapNode Boss => floors[floors.Length - 1][0];

        /// <summary>층별 노드 목록으로 지도를 만든다.</summary>
        /// <param name="seed">생성에 쓴 시드</param>
        /// <param name="columnCount">격자 열 수</param>
        /// <param name="floors">층별 노드 목록 (열 오름차순, 마지막 층은 보스)</param>
        public MapGraph(int seed, int columnCount, List<MapNode>[] floors)
        {
            Seed = seed;
            ColumnCount = columnCount;
            this.floors = floors;
        }

        /// <summary>floor 층의 노드 목록을 반환한다.</summary>
        /// <param name="floor">층 (0부터)</param>
        /// <returns>열 오름차순 노드 목록</returns>
        public IReadOnlyList<MapNode> GetFloor(int floor)
        {
            return floors[floor];
        }
    }
}
