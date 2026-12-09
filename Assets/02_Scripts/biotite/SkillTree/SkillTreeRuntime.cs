using System;
using System.Collections.Generic;
using Currencies;

namespace SkillTree
{
    // 정수를 내고 노드를 활성화하거나 전체를 환불한다 (에셋은 수정하지 않음)
    public class SkillTreeRuntime
    {
        private const double DEFAULT_COST = 1d;   // NodeData가 없는 노드의 비용
        private const double REFUND_RATE = 0.8;   // 전체 초기화 때 돌려주는 비율

        private readonly CurrencyContainer currency;
        private readonly Dictionary<int, SkillTreeNode> nodes = new Dictionary<int, SkillTreeNode>();
        private readonly Dictionary<int, List<int>> adjacency = new Dictionary<int, List<int>>();
        private readonly HashSet<int> allocated = new HashSet<int>();

        public SkillTreeAsset Asset { get; }

        public event Action<int> OnNodeChanged;                 // 활성화된 노드 id
        public event Action<IReadOnlyList<int>> OnRefunded;     // 전체 환불된 노드 id 목록

        /// <summary>에셋의 노드와 연결로 런타임 트리를 만든다.</summary>
        /// <param name="asset">트리 레이아웃 에셋</param>
        /// <param name="currency">비용을 낼 재화 컨테이너</param>
        public SkillTreeRuntime(SkillTreeAsset asset, CurrencyContainer currency)
        {
            Asset = asset;
            this.currency = currency;
            foreach (SkillTreeNode node in asset.nodes)
            {
                nodes[node.id] = node;
                adjacency[node.id] = new List<int>();
            }
            foreach (SkillConnection connection in asset.connections)
            {
                if (!adjacency.ContainsKey(connection.a) || !adjacency.ContainsKey(connection.b))
                {
                    continue;
                }
                adjacency[connection.a].Add(connection.b);
                adjacency[connection.b].Add(connection.a);
            }
        }

        /// <summary>id로 노드를 찾는다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>노드, 없으면 null</returns>
        public SkillTreeNode GetNode(int id)
        {
            return nodes.TryGetValue(id, out SkillTreeNode node) ? node : null;
        }

        /// <summary>노드가 활성화돼 있는지 검사한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>활성화됐는지</returns>
        public bool IsAllocated(int id)
        {
            return allocated.Contains(id);
        }

        /// <summary>비활성이고, 시작 노드이거나 활성 노드와 연결돼 있고, 정수가 충분한지 검사한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>활성화 가능한지</returns>
        public bool CanAllocate(int id)
        {
            if (!nodes.TryGetValue(id, out SkillTreeNode node) || allocated.Contains(id))
            {
                return false;
            }
            if (currency.Get(ECurrencyType.Essence) < GetCost(node))
            {
                return false;
            }
            return IsReachable(id);
        }

        /// <summary>시작 노드이거나 활성 노드와 연결돼 있는지 검사한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>할당할 수 있는 위치인지</returns>
        public bool IsReachable(int id)
        {
            if (!nodes.TryGetValue(id, out SkillTreeNode node)) return false;
            if (node.type == SkillNodeType.Start) return true;
            foreach (int neighbor in adjacency[id])
            {
                if (allocated.Contains(neighbor)) return true;
            }
            return false;
        }

        /// <summary>노드 비용을 반환한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>비용, 없는 노드면 0</returns>
        public double GetCost(int id)
        {
            return nodes.TryGetValue(id, out SkillTreeNode node) ? GetCost(node) : 0d;
        }

        /// <summary>활성화 가능하면 정수를 내고 노드를 활성화한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>활성화했는지</returns>
        public bool TryAllocate(int id)
        {
            if (!CanAllocate(id) || !currency.TrySpend(ECurrencyType.Essence, GetCost(nodes[id])))
            {
                return false;
            }
            allocated.Add(id);
            OnNodeChanged?.Invoke(id);
            return true;
        }

        /// <summary>활성 노드를 모두 비활성으로 돌리고 낸 정수를 전부 돌려준다.</summary>
        public void RefundAll()
        {
            if (allocated.Count == 0)
            {
                return;
            }
            List<int> refunded = new List<int>(allocated);
            double total = 0d;
            foreach (int id in refunded)
            {
                total += GetCost(nodes[id]);
            }
            allocated.Clear();
            currency.Add(ECurrencyType.Essence, total * REFUND_RATE);
            OnRefunded?.Invoke(refunded);
        }

        /// <summary>노드 비용을 반환한다.</summary>
        /// <param name="node">노드</param>
        /// <returns>NodeData의 비용, 데이터가 없으면 기본 비용</returns>
        private static double GetCost(SkillTreeNode node)
        {
            return node.data != null ? node.data.cost : DEFAULT_COST;
        }
    }
}
