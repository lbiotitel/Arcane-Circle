using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkillTree
{
    /// <summary>
    /// 게임 안에서 SkillTreeAsset을 받아 포인트 할당/해제와 스탯 합산을 처리한다. (에셋은 수정하지 않음)
    /// 사용 예:
    ///   [SerializeField] private SkillTreeAsset treeAsset;
    ///   var tree = new SkillTreeRuntime(treeAsset) { AvailablePoints = 20 };
    ///   if (tree.CanAllocate(id)) tree.Allocate(id);
    ///   float str = tree.GetStat("Strength", baseValue: 10);
    ///   var skill = tree.GetData&lt;ActiveSkillNodeData&gt;(id);   // 확장 데이터 접근
    ///
    ///   // 선택: 구매할수록 비싸지는 비용 + 클릭한 노드까지 최단 경로 일괄 할당
    ///   tree.CostFormula = SkillTreeRuntime.Exponential(10, 1.25f);
    ///   tree.FreeStartNodes = true;
    ///   tree.AllocatePath(clickedId);
    /// </summary>
    public class SkillTreeRuntime
    {
        public SkillTreeAsset Asset { get; }
        public int AvailablePoints { get; set; }

        private readonly Dictionary<int, SkillTreeNode> nodes = new Dictionary<int, SkillTreeNode>();
        private readonly Dictionary<int, List<int>> adjacency = new Dictionary<int, List<int>>();
        private readonly Dictionary<int, int> ranks = new Dictionary<int, int>(); // 할당된 노드 -> 랭크

        public event Action<int> OnNodeChanged;

        /// <summary>에셋의 노드와 연결로 런타임 트리를 만든다 (에셋은 수정하지 않음).</summary>
        /// <param name="asset">트리 레이아웃 에셋</param>
        public SkillTreeRuntime(SkillTreeAsset asset)
        {
            Asset = asset;
            foreach (var n in asset.nodes)
            {
                nodes[n.id] = n;
                adjacency[n.id] = new List<int>();
            }
            foreach (var c in asset.connections)
            {
                if (!adjacency.ContainsKey(c.a) || !adjacency.ContainsKey(c.b)) continue;
                adjacency[c.a].Add(c.b);
                adjacency[c.b].Add(c.a);
            }
        }

        /// <summary>id로 노드를 찾는다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>노드, 없으면 null</returns>
        public SkillTreeNode GetNode(int id) => nodes.TryGetValue(id, out var n) ? n : null;
        /// <summary>노드의 게임 데이터를 반환한다.</summary>
        /// <param name="nodeId">노드 id</param>
        /// <returns>NodeData, 없으면 null</returns>
        public NodeData GetData(int nodeId) => GetNode(nodeId)?.data;
        /// <summary>노드의 게임 데이터를 지정 타입으로 반환한다.</summary>
        /// <param name="nodeId">노드 id</param>
        /// <returns>지정 타입 데이터, 아니면 null</returns>
        public T GetData<T>(int nodeId) where T : NodeData => GetData(nodeId) as T;

        /// <summary>인접 노드 id 목록을 반환한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>인접 노드 id 목록</returns>
        public IReadOnlyList<int> GetNeighbors(int id) => adjacency.TryGetValue(id, out var l) ? l : (IReadOnlyList<int>)Array.Empty<int>();
        public IEnumerable<int> AllocatedNodes => ranks.Keys;
        /// <summary>노드의 현재 랭크를 반환한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>랭크, 할당 안 됐으면 0</returns>
        public int GetRank(int id) => ranks.TryGetValue(id, out var r) ? r : 0;
        /// <summary>노드가 할당돼 있는지 검사한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>할당됐는지</returns>
        public bool IsAllocated(int id) => ranks.ContainsKey(id);

        // ───── 비용 규칙 ─────

        /// <summary>
        /// 설정하면 노드별 NodeData.cost 대신 "지금까지 구매한 횟수 n → 다음 비용" 공식을 쓴다.
        /// 예: tree.CostFormula = SkillTreeRuntime.Exponential(10, 1.25f);  // 10 × 1.25^n
        /// </summary>
        public Func<int, int> CostFormula { get; set; }

        /// <summary>true면 Start 노드는 비용 0이고 구매 횟수에도 포함되지 않는다.</summary>
        public bool FreeStartNodes { get; set; }

        /// <summary>지금까지 구매한 횟수 (무료 Start 노드 제외, 랭크마다 1회).</summary>
        public int Purchases { get; private set; }

        /// <summary>baseCost × growth^n 비용 공식을 만든다.</summary>
        /// <param name="baseCost">첫 구매 비용</param>
        /// <param name="growth">구매마다 곱해지는 배율</param>
        /// <returns>구매 횟수 → 비용 함수</returns>
        public static Func<int, int> Exponential(float baseCost, float growth) =>
            n => Mathf.RoundToInt(baseCost * Mathf.Pow(growth, n));

        /// <summary>이 노드 할당이 구매 횟수에 포함되는지 검사한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>포함되는지</returns>
        private bool CountsAsPurchase(int id) => !(FreeStartNodes && IsStart(id));

        /// <summary>구매 횟수가 purchases일 때 이 노드의 비용을 계산한다.</summary>
        /// <param name="id">노드 id</param>
        /// <param name="purchases">지금까지 구매 횟수</param>
        /// <returns>비용</returns>
        private int CostAt(int id, int purchases)
        {
            if (!CountsAsPurchase(id)) return 0;
            if (CostFormula != null) return CostFormula(purchases);
            return GetData(id) is NodeData d ? d.cost : 1; // NodeData가 없으면 비용 1
        }

        /// <summary>지금 이 노드를 할당할 때 드는 비용을 반환한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>비용</returns>
        public int GetCost(int id) => CostAt(id, Purchases);
        /// <summary>노드의 최대 랭크를 반환한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>최대 랭크 (최소 1)</returns>
        public int GetMaxRank(int id) => GetData(id) is NodeData d ? Mathf.Max(1, d.maxRank) : 1;

        /// <summary>시작 노드인지 검사한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>시작 노드인지</returns>
        private bool IsStart(int id) => nodes.TryGetValue(id, out var n) && n.type == SkillNodeType.Start;

        // ───── 최단 경로 ─────

        /// <summary>할당된 노드(없으면 시작 노드)에서 target까지 최단 경로의 미할당 노드를 순서대로 반환한다.</summary>
        /// <param name="target">목표 노드 id</param>
        /// <returns>경로, 도달 불가거나 이미 할당됐으면 빈 리스트</returns>
        public List<int> FindPathTo(int target)
        {
            var path = new List<int>();
            if (!nodes.ContainsKey(target) || IsAllocated(target)) return path;

            var prev = new Dictionary<int, int>();
            var queue = new Queue<int>();
            if (ranks.Count > 0)
                foreach (var a in ranks.Keys) { prev[a] = -1; queue.Enqueue(a); }
            else
                foreach (var n in nodes.Values)
                    if (n.type == SkillNodeType.Start) { prev[n.id] = -1; queue.Enqueue(n.id); }

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                if (cur == target) break;
                foreach (var nb in adjacency[cur])
                    if (!prev.ContainsKey(nb) && !IsAllocated(nb)) { prev[nb] = cur; queue.Enqueue(nb); }
            }
            if (!prev.ContainsKey(target)) return path;

            for (int c = target; c >= 0; c = prev[c])
                if (!IsAllocated(c)) path.Add(c);
            path.Reverse();
            return path;
        }

        /// <summary>경로를 앞에서부터 살 때의 총 비용을 계산한다 (비용 상승 반영).</summary>
        /// <param name="path">할당할 노드 id 순서</param>
        /// <returns>총 비용</returns>
        public int GetPathCost(IList<int> path)
        {
            int total = 0, purchases = Purchases;
            foreach (var id in path)
            {
                total += CostAt(id, purchases);
                if (CountsAsPurchase(id)) purchases++;
            }
            return total;
        }

        /// <summary>target까지 최단 경로를 한 번에 할당한다. 전체 비용을 낼 수 없으면 아무것도 하지 않는다.</summary>
        /// <param name="target">목표 노드 id</param>
        /// <returns>할당했는지</returns>
        public bool AllocatePath(int target)
        {
            var path = FindPathTo(target);
            if (path.Count == 0) return Allocate(target); // 이미 할당된 노드의 랭크업 등
            if (GetPathCost(path) > AvailablePoints) return false;
            foreach (var id in path)
                if (!Allocate(id)) return false;
            return true;
        }

        /// <summary>시작 노드이거나 할당된 노드와 인접하고, 포인트와 랭크 여유가 있으면 할당 가능하다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>할당 가능한지</returns>
        public bool CanAllocate(int id)
        {
            if (!nodes.ContainsKey(id)) return false;
            if (GetRank(id) >= GetMaxRank(id)) return false;
            if (AvailablePoints < GetCost(id)) return false;
            if (IsAllocated(id) || IsStart(id)) return true;
            foreach (var nb in adjacency[id])
                if (IsAllocated(nb)) return true;
            return false;
        }

        /// <summary>포인트를 내고 노드 랭크를 1 올린다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>할당했는지</returns>
        public bool Allocate(int id)
        {
            if (!CanAllocate(id)) return false;
            AvailablePoints -= GetCost(id);
            if (CountsAsPurchase(id)) Purchases++;
            ranks[id] = GetRank(id) + 1;
            OnNodeChanged?.Invoke(id);
            return true;
        }

        /// <summary>해제해도 나머지 할당 노드가 모두 시작 노드와 연결돼 있을 때만 해제 가능하다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>해제 가능한지</returns>
        public bool CanRefund(int id)
        {
            if (!IsAllocated(id)) return false;
            if (GetRank(id) > 1) return true;

            var visited = new HashSet<int>();
            var queue = new Queue<int>();
            foreach (var a in ranks.Keys)
                if (a != id && IsStart(a)) { visited.Add(a); queue.Enqueue(a); }
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                foreach (var nb in adjacency[cur])
                    if (nb != id && IsAllocated(nb) && visited.Add(nb)) queue.Enqueue(nb);
            }
            return visited.Count == ranks.Count - 1;
        }

        /// <summary>노드 랭크를 1 내리고 마지막으로 낸 비용을 돌려준다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>해제했는지</returns>
        public bool Refund(int id)
        {
            if (!CanRefund(id)) return false;
            if (CountsAsPurchase(id)) Purchases--;
            AvailablePoints += GetCost(id); // 마지막으로 낸 가격을 돌려준다
            int r = GetRank(id) - 1;
            if (r <= 0) ranks.Remove(id); else ranks[id] = r;
            OnNodeChanged?.Invoke(id);
            return true;
        }

        /// <summary>할당된 노드로 최종 스탯을 계산한다: (base + Flat합) × (1 + Increased합/100) × Π(1 + More/100)</summary>
        /// <param name="stat">스탯 이름</param>
        /// <param name="baseValue">기본값</param>
        /// <returns>최종 스탯</returns>
        public float GetStat(string stat, float baseValue = 0f)
        {
            float flat = 0f, inc = 0f, more = 1f;
            foreach (var kv in ranks)
            {
                var data = GetData(kv.Key);
                if (data == null) continue;
                foreach (var m in data.stats)
                {
                    if (m.stat != stat) continue;
                    for (int i = 0; i < kv.Value; i++)
                    {
                        switch (m.modType)
                        {
                            case StatModType.Increased: inc += m.value; break;
                            case StatModType.More: more *= 1f + m.value / 100f; break;
                            default: flat += m.value; break;
                        }
                    }
                }
            }
            return (baseValue + flat) * (1f + inc / 100f) * more;
        }

        /// <summary>세이브용으로 할당 상태를 노드 id 목록으로 만든다 (랭크 수만큼 반복).</summary>
        /// <returns>노드 id 목록</returns>
        public List<int> SaveAllocation()
        {
            var list = new List<int>();
            foreach (var kv in ranks) for (int i = 0; i < kv.Value; i++) list.Add(kv.Key);
            return list;
        }

        /// <summary>세이브된 노드 id 목록으로 할당 상태를 복원한다. 없는 id는 무시한다.</summary>
        /// <param name="ids">SaveAllocation으로 만든 노드 id 목록</param>
        public void LoadAllocation(IEnumerable<int> ids)
        {
            ranks.Clear();
            Purchases = 0;
            foreach (var id in ids)
            {
                if (!nodes.ContainsKey(id)) continue;
                ranks[id] = GetRank(id) + 1;
                if (CountsAsPurchase(id)) Purchases++;
            }
        }
    }
}
