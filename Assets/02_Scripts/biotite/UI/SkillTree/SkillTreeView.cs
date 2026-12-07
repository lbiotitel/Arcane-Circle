using System.Collections.Generic;
using UnityEngine;

namespace SkillTree.UI
{
    // SkillTreeRuntime 상태를 노드·라인 뷰에 그리고, 노드 클릭은 런타임에 위임한다
    public class SkillTreeView : MonoBehaviour
    {
        [SerializeField] private List<SkillNodeView> nodeViews = new List<SkillNodeView>();
        [SerializeField] private List<SkillLineView> lineViews = new List<SkillLineView>();

        private SkillTreeRuntime runtime;

        /// <summary>노드 뷰에 클릭 콜백을 연결한다.</summary>
        private void Awake()
        {
            foreach (SkillNodeView nodeView in nodeViews)
            {
                nodeView.Init(OnNodeClicked);
            }
        }

        /// <summary>런타임 이벤트 구독을 해제한다.</summary>
        private void OnDestroy()
        {
            if (runtime != null)
            {
                runtime.OnNodeChanged -= OnNodeChanged;
            }
        }

        /// <summary>바깥에서 만든 런타임을 연결하고 화면을 그린다.</summary>
        /// <param name="runtime">표시할 스킬 트리 런타임</param>
        public void Init(SkillTreeRuntime runtime)
        {
            if (this.runtime != null)
            {
                this.runtime.OnNodeChanged -= OnNodeChanged;
            }
            this.runtime = runtime;
            runtime.OnNodeChanged += OnNodeChanged;
            Refresh();
        }

        /// <summary>클릭된 노드 할당을 런타임에 맡긴다. Init 전 클릭은 무시한다.</summary>
        /// <param name="nodeId">클릭된 노드 id</param>
        private void OnNodeClicked(int nodeId)
        {
            runtime?.Allocate(nodeId);
        }

        /// <summary>노드가 바뀌면 이웃·포인트 상태도 바뀌므로 전체를 다시 그린다.</summary>
        /// <param name="nodeId">바뀐 노드 id</param>
        private void OnNodeChanged(int nodeId)
        {
            Refresh();
        }

        /// <summary>모든 노드·라인 뷰를 런타임 상태로 갱신한다.</summary>
        public void Refresh()
        {
            foreach (SkillNodeView nodeView in nodeViews)
            {
                nodeView.Refresh(runtime.IsAllocated(nodeView.NodeId), runtime.CanAllocate(nodeView.NodeId));
            }
            foreach (SkillLineView lineView in lineViews)
            {
                lineView.Refresh(runtime.IsAllocated(lineView.FromId) && runtime.IsAllocated(lineView.ToId));
            }
        }
    }
}
