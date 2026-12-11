namespace Maps.UI
{
    // 지도 노드의 표시 상태
    public enum EMapNodeState
    {
        Visited,     // 지나온 노드
        Movable,     // 지금 갈 수 있는 노드
        Reachable,   // 앞으로 닿을 수 있는 노드
        Locked,      // 더는 갈 수 없는 노드
    }
}
