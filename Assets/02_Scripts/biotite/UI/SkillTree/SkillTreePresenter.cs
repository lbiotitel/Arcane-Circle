using System;

namespace SkillTree.UI
{
    // 스킬 트리 런타임과 뷰를 잇는다: 노드 클릭 → 할당, 노드 변경 → 화면 갱신
    public class SkillTreePresenter : IDisposable
    {
        private readonly SkillTreeRuntime runtime;
        private readonly SkillTreeView view;

        /// <summary>런타임과 뷰 이벤트를 구독하고 화면을 한 번 갱신한다.</summary>
        /// <param name="runtime">스킬 트리 런타임</param>
        /// <param name="view">트리를 그리는 뷰 (레이아웃은 이미 생성돼 있어야 함)</param>
        public SkillTreePresenter(SkillTreeRuntime runtime, SkillTreeView view)
        {
            this.runtime = runtime;
            this.view = view;
            view.OnNodeClicked += HandleNodeClicked;
            runtime.OnNodeChanged += HandleNodeChanged;
            Refresh();
        }

        /// <summary>모든 노드의 할당·할당 가능 상태를 뷰에 넣는다.</summary>
        public void Refresh()
        {
            foreach (SkillTreeNode node in runtime.Asset.nodes)
            {
                view.SetNodeState(node.id, runtime.IsAllocated(node.id), runtime.CanAllocate(node.id));
            }
        }

        /// <summary>런타임과 뷰 구독을 해제한다.</summary>
        public void Dispose()
        {
            view.OnNodeClicked -= HandleNodeClicked;
            runtime.OnNodeChanged -= HandleNodeChanged;
        }

        /// <summary>클릭된 노드 할당을 런타임에 요청한다.</summary>
        /// <param name="nodeId">클릭된 노드 id</param>
        private void HandleNodeClicked(int nodeId)
        {
            runtime.Allocate(nodeId);
        }

        /// <summary>노드가 바뀌면 이웃·포인트 상태도 바뀌므로 전체를 다시 넣는다.</summary>
        /// <param name="nodeId">바뀐 노드 id</param>
        private void HandleNodeChanged(int nodeId)
        {
            Refresh();
        }
    }
}
