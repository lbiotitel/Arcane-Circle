using System;
using System.Collections.Generic;
using Currencies;

namespace SkillTree.UI
{
    // 스킬 트리 런타임과 뷰를 잇는다: 노드 클릭 → 활성화, 환불 버튼 → 전체 환불, 활성화·환불·정수 변경 → 화면 갱신
    public class SkillTreePresenter : IDisposable
    {
        private readonly SkillTreeRuntime runtime;
        private readonly CurrencyContainer currency;
        private readonly SkillTreeView view;

        /// <summary>런타임·재화·뷰 이벤트를 구독하고 화면을 한 번 갱신한다.</summary>
        /// <param name="runtime">스킬 트리 런타임</param>
        /// <param name="currency">정수 변경을 받을 재화 컨테이너</param>
        /// <param name="view">트리를 그리는 뷰 (레이아웃은 이미 생성돼 있어야 함)</param>
        public SkillTreePresenter(SkillTreeRuntime runtime, CurrencyContainer currency, SkillTreeView view)
        {
            this.runtime = runtime;
            this.currency = currency;
            this.view = view;
            view.OnNodeClicked += HandleNodeClicked;
            view.OnRefundClicked += HandleRefundClicked;
            runtime.OnNodeChanged += HandleNodeChanged;
            runtime.OnRefunded += HandleRefunded;
            currency.OnCurrencyChanged += HandleCurrencyChanged;
            Refresh();
        }

        /// <summary>런타임·재화·뷰 구독을 해제한다.</summary>
        public void Dispose()
        {
            view.OnNodeClicked -= HandleNodeClicked;
            view.OnRefundClicked -= HandleRefundClicked;
            runtime.OnNodeChanged -= HandleNodeChanged;
            runtime.OnRefunded -= HandleRefunded;
            currency.OnCurrencyChanged -= HandleCurrencyChanged;
        }

        /// <summary>모든 노드의 활성·활성 가능 상태를 뷰에 넣는다.</summary>
        private void Refresh()
        {
            foreach (SkillTreeNode node in runtime.Asset.nodes)
            {
                view.SetNodeState(node.id, runtime.IsAllocated(node.id), runtime.CanAllocate(node.id));
            }
        }

        /// <summary>클릭된 노드 활성화를 런타임에 요청한다.</summary>
        /// <param name="nodeId">클릭된 노드 id</param>
        private void HandleNodeClicked(int nodeId)
        {
            runtime.TryAllocate(nodeId);
        }

        /// <summary>전체 환불을 런타임에 요청한다.</summary>
        private void HandleRefundClicked()
        {
            runtime.RefundAll();
        }

        /// <summary>노드가 활성화되면 이웃 상태도 바뀌므로 전체를 다시 넣는다.</summary>
        /// <param name="nodeId">활성화된 노드 id</param>
        private void HandleNodeChanged(int nodeId)
        {
            Refresh();
        }

        /// <summary>전체 환불되면 모든 노드 상태를 다시 넣는다.</summary>
        /// <param name="nodeIds">환불된 노드 id 목록</param>
        private void HandleRefunded(IReadOnlyList<int> nodeIds)
        {
            Refresh();
        }

        /// <summary>정수가 바뀌면 활성 가능 상태가 바뀌므로 전체를 다시 넣는다.</summary>
        /// <param name="type">바뀐 재화 종류</param>
        /// <param name="oldValue">이전 보유량</param>
        /// <param name="newValue">새 보유량</param>
        private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
        {
            if (type == ECurrencyType.Essence)
            {
                Refresh();
            }
        }
    }
}
