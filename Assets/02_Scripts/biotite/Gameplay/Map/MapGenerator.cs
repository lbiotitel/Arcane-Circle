using System.Collections.Generic;
using System.Linq;

namespace Maps
{
    // 격자에 교차 없는 경로를 새겨 노드 지도를 만들고 가중치로 노드 종류를 정한다
    public static class MapGenerator
    {
        /// <summary>데이터와 시드로 지도 한 장을 만든다. 같은 시드면 같은 지도가 나온다.</summary>
        /// <param name="data">격자 크기·경로 수·가중치 데이터</param>
        /// <param name="seed">난수 시드</param>
        /// <returns>생성된 지도</returns>
        public static MapGraph Generate(MapGenerationData data, int seed)
        {
            System.Random random = new System.Random(seed);
            int pathFloors = data.FloorCount - 1;   // 보스 층을 뺀 층 수
            MapNode[,] grid = new MapNode[pathFloors, data.ColumnCount];
            CarvePaths(grid, data.PathCount, random);
            MapNode boss = new MapNode(pathFloors, data.ColumnCount / 2) { Type = EMapNodeType.Boss };
            List<MapNode>[] floors = CollectFloors(grid, boss);
            AssignTypes(floors, data, random);
            return new MapGraph(seed, data.ColumnCount, floors);
        }

        /// <summary>0층 무작위 열에서 출발해 한 층씩 올라가는 경로를 pathCount개 새긴다. 처음 두 경로는 출발 열이 다르다.</summary>
        /// <param name="grid">[층, 열] 노드 격자</param>
        /// <param name="pathCount">경로 수</param>
        /// <param name="random">난수</param>
        private static void CarvePaths(MapNode[,] grid, int pathCount, System.Random random)
        {
            int columns = grid.GetLength(1);
            int firstStart = -1;
            for (int path = 0; path < pathCount; path++)
            {
                int column = random.Next(columns);
                while (path == 1 && columns > 1 && column == firstStart) column = random.Next(columns);
                if (path == 0) firstStart = column;

                MapNode current = GetOrCreate(grid, 0, column);
                for (int floor = 0; floor < grid.GetLength(0) - 1; floor++)
                {
                    column = PickNextColumn(grid, floor, column, random);
                    MapNode nextNode = GetOrCreate(grid, floor + 1, column);
                    current.Connect(nextNode);
                    current = nextNode;
                }
            }
        }

        /// <summary>왼쪽 위·위·오른쪽 위 중 격자 안이고 기존 선과 X자로 교차하지 않는 열을 무작위로 고른다.</summary>
        /// <param name="grid">[층, 열] 노드 격자</param>
        /// <param name="floor">지금 층</param>
        /// <param name="column">지금 열</param>
        /// <param name="random">난수</param>
        /// <returns>다음 층의 열</returns>
        private static int PickNextColumn(MapNode[,] grid, int floor, int column, System.Random random)
        {
            List<int> candidates = new List<int>(3);
            for (int offset = -1; offset <= 1; offset++)
            {
                int next = column + offset;
                if (next < 0 || next >= grid.GetLength(1)) continue;
                if (offset != 0 && IsConnected(grid, floor, next, column)) continue;   // 옆 노드가 반대 방향으로 건너오면 교차
                candidates.Add(next);
            }
            return candidates[random.Next(candidates.Count)];
        }

        /// <summary>floor층 fromColumn 노드가 위층 toColumn 노드와 이어져 있는지 확인한다.</summary>
        /// <param name="grid">[층, 열] 노드 격자</param>
        /// <param name="floor">아래 층</param>
        /// <param name="fromColumn">아래 노드 열</param>
        /// <param name="toColumn">위 노드 열</param>
        /// <returns>이어져 있는지</returns>
        private static bool IsConnected(MapNode[,] grid, int floor, int fromColumn, int toColumn)
        {
            MapNode from = grid[floor, fromColumn];
            MapNode to = grid[floor + 1, toColumn];
            return from != null && to != null && from.Next.Contains(to);
        }

        /// <summary>격자 칸의 노드를 반환하고, 없으면 만들어 넣는다.</summary>
        /// <param name="grid">[층, 열] 노드 격자</param>
        /// <param name="floor">층</param>
        /// <param name="column">열</param>
        /// <returns>그 칸의 노드</returns>
        private static MapNode GetOrCreate(MapNode[,] grid, int floor, int column)
        {
            if (grid[floor, column] == null) grid[floor, column] = new MapNode(floor, column);
            return grid[floor, column];
        }

        /// <summary>격자의 노드를 층별 목록(열 순)으로 모으고, 마지막 일반 층을 모두 보스에 잇는다.</summary>
        /// <param name="grid">[층, 열] 노드 격자</param>
        /// <param name="boss">보스 노드</param>
        /// <returns>층별 노드 목록 (마지막 층은 보스)</returns>
        private static List<MapNode>[] CollectFloors(MapNode[,] grid, MapNode boss)
        {
            int pathFloors = grid.GetLength(0);
            List<MapNode>[] floors = new List<MapNode>[pathFloors + 1];
            for (int floor = 0; floor < pathFloors; floor++)
            {
                floors[floor] = new List<MapNode>();
                for (int column = 0; column < grid.GetLength(1); column++)
                {
                    if (grid[floor, column] != null) floors[floor].Add(grid[floor, column]);
                }
            }
            foreach (MapNode node in floors[pathFloors - 1]) node.Connect(boss);
            floors[pathFloors] = new List<MapNode> { boss };
            return floors;
        }

        /// <summary>아래 층부터 열 순으로 고정 층은 고정 종류, 나머지는 가중치로 종류를 정한다.</summary>
        /// <param name="floors">층별 노드 목록 (마지막 층은 보스)</param>
        /// <param name="data">가중치·고정 층 데이터</param>
        /// <param name="random">난수</param>
        private static void AssignTypes(List<MapNode>[] floors, MapGenerationData data, System.Random random)
        {
            for (int floor = 0; floor < floors.Length - 1; floor++)
            {
                bool isFixed = data.TryGetFixedType(floor, out EMapNodeType fixedType);
                foreach (MapNode node in floors[floor])
                {
                    node.Type = isFixed ? fixedType : RollType(node, data.Weights, random);
                }
            }
        }

        /// <summary>층 제한·연속 금지·형제 중복 금지를 통과한 종류 중 가중치로 하나를 고른다. 없으면 전투.</summary>
        /// <param name="node">종류를 정할 노드</param>
        /// <param name="weights">종류별 가중치</param>
        /// <param name="random">난수</param>
        /// <returns>고른 종류</returns>
        private static EMapNodeType RollType(MapNode node, IReadOnlyList<MapGenerationData.NodeTypeWeight> weights, System.Random random)
        {
            HashSet<EMapNodeType> blocked = CollectBlocked(node, weights);
            float total = 0f;
            foreach (MapGenerationData.NodeTypeWeight weight in weights)
            {
                if (IsAllowed(weight, node.Floor, blocked)) total += weight.Weight;
            }
            if (total <= 0f) return EMapNodeType.Battle;

            double roll = random.NextDouble() * total;
            EMapNodeType picked = EMapNodeType.Battle;
            foreach (MapGenerationData.NodeTypeWeight weight in weights)
            {
                if (!IsAllowed(weight, node.Floor, blocked)) continue;
                picked = weight.Type;
                roll -= weight.Weight;
                if (roll < 0d) break;
            }
            return picked;
        }

        /// <summary>연속 금지인 부모 종류와, 같은 부모에서 갈라져 이미 정해진 형제(왼쪽 열) 종류를 모은다.</summary>
        /// <param name="node">종류를 정할 노드</param>
        /// <param name="weights">종류별 가중치 (연속 금지 여부 조회용)</param>
        /// <returns>고를 수 없는 종류</returns>
        private static HashSet<EMapNodeType> CollectBlocked(MapNode node, IReadOnlyList<MapGenerationData.NodeTypeWeight> weights)
        {
            HashSet<EMapNodeType> blocked = new HashSet<EMapNodeType>();
            foreach (MapNode parent in node.Prev)
            {
                if (IsNoConsecutive(parent.Type, weights)) blocked.Add(parent.Type);
                foreach (MapNode sibling in parent.Next)
                {
                    if (sibling.Column < node.Column) blocked.Add(sibling.Type);   // 열 순으로 정하므로 왼쪽 형제는 이미 정해짐
                }
            }
            return blocked;
        }

        /// <summary>type 종류가 연속 금지인지 확인한다.</summary>
        /// <param name="type">확인할 종류</param>
        /// <param name="weights">종류별 가중치</param>
        /// <returns>연속 금지인지</returns>
        private static bool IsNoConsecutive(EMapNodeType type, IReadOnlyList<MapGenerationData.NodeTypeWeight> weights)
        {
            foreach (MapGenerationData.NodeTypeWeight weight in weights)
            {
                if (weight.Type == type) return weight.NoConsecutive;
            }
            return false;
        }

        /// <summary>가중치가 있고 층 제한을 넘었으며 막히지 않은 종류인지 확인한다.</summary>
        /// <param name="weight">확인할 종류 가중치</param>
        /// <param name="floor">노드 층</param>
        /// <param name="blocked">고를 수 없는 종류</param>
        /// <returns>고를 수 있는지</returns>
        private static bool IsAllowed(MapGenerationData.NodeTypeWeight weight, int floor, HashSet<EMapNodeType> blocked)
        {
            return weight.Weight > 0f && floor >= weight.MinFloor && !blocked.Contains(weight.Type);
        }
    }
}
