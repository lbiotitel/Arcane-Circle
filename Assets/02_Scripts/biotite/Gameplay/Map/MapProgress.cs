using System;
using System.Collections.Generic;
using System.Linq;

namespace Maps
{
    // 지도 진행 상태: 현재 노드, 지나온 노드, 앞으로 갈 수 있는 노드
    public class MapProgress
    {
        private readonly HashSet<MapNode> visited = new HashSet<MapNode>();
        private readonly HashSet<MapNode> reachable = new HashSet<MapNode>();   // 현재 노드에서 앞으로 닿을 수 있는 노드

        public MapGraph Graph { get; }
        public MapNode Current { get; private set; }   // 출발 전이면 null

        public event Action<MapNode> OnMoved;

        /// <summary>지도를 받아 출발 전 상태로 만든다.</summary>
        /// <param name="graph">진행할 지도</param>
        public MapProgress(MapGraph graph)
        {
            Graph = graph;
            foreach (MapNode start in graph.GetFloor(0)) AddReachable(start);
        }

        /// <summary>출발 전이면 0층 노드, 아니면 현재 노드와 이어진 위층 노드로만 갈 수 있다.</summary>
        /// <param name="node">갈 노드</param>
        /// <returns>갈 수 있는지</returns>
        public bool CanMoveTo(MapNode node)
        {
            return Current == null ? node.Floor == 0 : Current.Next.Contains(node);
        }

        /// <summary>갈 수 있으면 이동하고 알린다.</summary>
        /// <param name="node">갈 노드</param>
        /// <returns>이동했는지</returns>
        public bool MoveTo(MapNode node)
        {
            if (!CanMoveTo(node)) return false;
            Current = node;
            visited.Add(node);
            reachable.Clear();
            foreach (MapNode next in node.Next) AddReachable(next);
            OnMoved?.Invoke(node);
            return true;
        }

        /// <summary>지나온 노드인지 확인한다.</summary>
        /// <param name="node">확인할 노드</param>
        /// <returns>지나왔는지</returns>
        public bool IsVisited(MapNode node)
        {
            return visited.Contains(node);
        }

        /// <summary>현재 위치에서 앞으로 닿을 수 있는 노드인지 확인한다.</summary>
        /// <param name="node">확인할 노드</param>
        /// <returns>닿을 수 있는지</returns>
        public bool IsReachable(MapNode node)
        {
            return reachable.Contains(node);
        }

        /// <summary>node와 그 위로 이어진 노드를 모두 닿을 수 있는 노드에 넣는다.</summary>
        /// <param name="node">시작 노드</param>
        private void AddReachable(MapNode node)
        {
            if (!reachable.Add(node)) return;
            foreach (MapNode next in node.Next) AddReachable(next);
        }
    }
}
