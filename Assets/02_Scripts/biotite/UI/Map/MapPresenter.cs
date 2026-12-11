using System;

namespace Maps.UI
{
    // 지도 진행 모델과 MapUI를 잇는다 (보기 전용, 고르기는 방 안 표지판): 이동하면 모든 노드 상태를 다시 그린다
    public class MapPresenter : IDisposable
    {
        private readonly MapProgress progress;
        private readonly MapUI ui;

        /// <summary>지도를 그리게 하고 이동 이벤트를 구독한 뒤 현재 상태를 그린다.</summary>
        /// <param name="progress">지도 진행 모델</param>
        /// <param name="ui">지도 시트</param>
        public MapPresenter(MapProgress progress, MapUI ui)
        {
            this.progress = progress;
            this.ui = ui;
            ui.Build(progress.Graph);
            progress.OnMoved += HandleMoved;
            Refresh();
        }

        /// <summary>구독을 해제한다.</summary>
        public void Dispose()
        {
            progress.OnMoved -= HandleMoved;
        }

        /// <summary>이동하면 다시 그린다.</summary>
        /// <param name="node">이동한 노드</param>
        private void HandleMoved(MapNode node)
        {
            Refresh();
        }

        /// <summary>모든 노드의 표시 상태를 정해 UI에 넘긴다.</summary>
        private void Refresh()
        {
            for (int floor = 0; floor < progress.Graph.FloorCount; floor++)
            {
                foreach (MapNode node in progress.Graph.GetFloor(floor)) ui.SetNodeState(node, GetState(node));
            }
        }

        /// <summary>진행 모델로 노드의 표시 상태를 정한다.</summary>
        /// <param name="node">상태를 정할 노드</param>
        /// <returns>표시 상태</returns>
        private EMapNodeState GetState(MapNode node)
        {
            if (progress.IsVisited(node)) return EMapNodeState.Visited;
            if (progress.CanMoveTo(node)) return EMapNodeState.Movable;
            return progress.IsReachable(node) ? EMapNodeState.Reachable : EMapNodeState.Locked;
        }
    }
}
