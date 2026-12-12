using System;
using System.Collections.Generic;
using Currencies;

namespace SkillTree
{
    // 정수를 내고 노드 랭크를 올리거나 전체를 환불한다 (에셋은 수정하지 않음)
    public class SkillTreeRuntime
    {
        private const double DEFAULT_COST = 1d;   // NodeData가 없는 노드의 비용
        private const double REFUND_RATE = 0.8;   // 전체 초기화 때 돌려주는 비율

        private readonly CurrencyContainer currency;
        private readonly Dictionary<int, SkillTreeNode> nodes = new Dictionary<int, SkillTreeNode>();
        private readonly Dictionary<int, List<int>> adjacency = new Dictionary<int, List<int>>();

        private readonly Dictionary<int, int> ranks = new Dictionary<int, int>();   // 1랭크 이상인 노드의 랭크
        private double spent;   // 환불 대상으로 쌓인 정수

        public SkillTreeAsset Asset { get; }

        public event Action<int> OnNodeChanged;                 // 랭크가 오른 노드 id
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

        /// <summary>노드의 현재 랭크를 반환한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>랭크, 찍지 않았으면 0</returns>
        public int GetRank(int id)
        {
            return ranks.TryGetValue(id, out int rank) ? rank : 0;
        }

        /// <summary>노드의 최대 랭크를 반환한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>최대 랭크, 없는 노드면 0</returns>
        public int GetMaxRank(int id)
        {
            return nodes.TryGetValue(id, out SkillTreeNode node) ? GetMaxRank(node) : 0;
        }

        /// <summary>노드를 1랭크 이상 찍었는지 검사한다 (이웃 개방 기준).</summary>
        /// <param name="id">노드 id</param>
        /// <returns>할당됐는지</returns>
        public bool IsAllocated(int id)
        {
            return ranks.ContainsKey(id);
        }

        /// <summary>최대 랭크까지 찍었는지 검사한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>최대 랭크인지</returns>
        public bool IsMaxed(int id)
        {
            return nodes.ContainsKey(id) && GetRank(id) >= GetMaxRank(id);
        }

        /// <summary>최대 랭크가 아니고, 연결돼 있고, 다음 랭크 비용만큼 정수가 있는지 검사한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>랭크를 올릴 수 있는지</returns>
        public bool CanAllocate(int id)
        {
            if (!nodes.ContainsKey(id) || IsMaxed(id))
            {
                return false;
            }
            if (currency.Get(ECurrencyType.Essence) < GetCost(id))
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
            if (node.type == SkillNodeType.Start || IsAllocated(id)) return true;
            foreach (int neighbor in adjacency[id])
            {
                if (IsAllocated(neighbor)) return true;
            }
            return false;
        }

        /// <summary>다음 랭크 비용을 반환한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>비용, 없는 노드이거나 최대 랭크면 0</returns>
        public double GetCost(int id)
        {
            if (!nodes.TryGetValue(id, out SkillTreeNode node) || IsMaxed(id)) return 0d;
            return GetCost(node, GetRank(id) + 1);
        }

        /// <summary>지금 랭크에서 최대 랭크까지 남은 비용 합을 반환한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>남은 비용 합</returns>
        public double GetCostToMax(int id)
        {
            if (!nodes.TryGetValue(id, out SkillTreeNode node)) return 0d;
            double total = 0d;
            for (int rank = GetRank(id) + 1; rank <= GetMaxRank(node); rank++) total += GetCost(node, rank);
            return total;
        }

        /// <summary>올릴 수 있으면 정수를 내고 노드 랭크를 1 올린다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>랭크를 올렸는지</returns>
        public bool TryAllocate(int id)
        {
            if (!CanAllocate(id))
            {
                return false;
            }
            double cost = GetCost(id);
            if (!currency.TrySpend(ECurrencyType.Essence, cost))
            {
                return false;
            }
            ranks[id] = GetRank(id) + 1;
            spent += cost;
            OnNodeChanged?.Invoke(id);
            return true;
        }

        /// <summary>모든 노드 랭크를 0으로 돌리고 낸 정수의 일부를 돌려준다.</summary>
        public void RefundAll()
        {
            if (ranks.Count == 0)
            {
                return;
            }
            List<int> refunded = new List<int>(ranks.Keys);
            double total = spent;
            ranks.Clear();
            spent = 0d;
            currency.Add(ECurrencyType.Essence, total * REFUND_RATE);
            OnRefunded?.Invoke(refunded);
        }

        /// <summary>노드의 최대 랭크를 반환한다.</summary>
        /// <param name="node">노드</param>
        /// <returns>NodeData의 최대 랭크, 데이터가 없으면 1</returns>
        private static int GetMaxRank(SkillTreeNode node)
        {
            return node.data != null ? node.data.maxRank : 1;
        }

        /// <summary>노드를 해당 랭크로 올리는 비용을 반환한다.</summary>
        /// <param name="node">노드</param>
        /// <param name="rank">올릴 랭크</param>
        /// <returns>NodeData의 랭크 비용, 데이터가 없으면 기본 비용</returns>
        private static double GetCost(SkillTreeNode node, int rank)
        {
            return node.data != null ? node.data.GetCost(rank) : DEFAULT_COST;
        }
    }
}
