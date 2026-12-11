using System.Collections.Generic;

namespace Maps
{
    // 지도 노드 하나: 격자 위치, 종류, 위·아래 층과의 연결
    public class MapNode
    {
        private readonly List<MapNode> next = new List<MapNode>();
        private readonly List<MapNode> prev = new List<MapNode>();

        public int Floor { get; }
        public int Column { get; }
        public EMapNodeType Type { get; internal set; }

        public IReadOnlyList<MapNode> Next => next;
        public IReadOnlyList<MapNode> Prev => prev;

        /// <summary>격자 위치를 정해 노드를 만든다.</summary>
        /// <param name="floor">층 (0부터)</param>
        /// <param name="column">열 (0부터)</param>
        public MapNode(int floor, int column)
        {
            Floor = floor;
            Column = column;
        }

        /// <summary>위층 노드와 잇는다. 이미 이어져 있으면 무시한다.</summary>
        /// <param name="to">이을 위층 노드</param>
        internal void Connect(MapNode to)
        {
            if (next.Contains(to)) return;
            next.Add(to);
            to.prev.Add(this);
        }
    }
}
