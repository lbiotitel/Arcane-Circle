using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;

namespace SkillTree
{
    // 노드가 활성화되면 NodeData 수정치를 StatContainer에 걸고, 전체 환불되면 뗀다 (source = 노드)
    public class SkillTreeStatApplier : IDisposable
    {
        private const float PERCENT = 100f;   // NodeData의 % 값을 소수로 바꾸는 나눗수

        private readonly SkillTreeRuntime runtime;
        private readonly StatContainer stats;

        /// <summary>런타임의 활성화·전체 환불을 구독해 스탯에 반영한다.</summary>
        /// <param name="runtime">스킬 트리 런타임</param>
        /// <param name="stats">수정치를 걸 스탯 컨테이너</param>
        public SkillTreeStatApplier(SkillTreeRuntime runtime, StatContainer stats)
        {
            this.runtime = runtime;
            this.stats = stats;
            runtime.OnNodeChanged += HandleNodeChanged;
            runtime.OnRefunded += HandleRefunded;
        }

        /// <summary>런타임 구독을 해제한다.</summary>
        public void Dispose()
        {
            runtime.OnNodeChanged -= HandleNodeChanged;
            runtime.OnRefunded -= HandleRefunded;
        }

        /// <summary>활성화된 노드의 수정치를 건다.</summary>
        /// <param name="nodeId">활성화된 노드 id</param>
        private void HandleNodeChanged(int nodeId)
        {
            AddModifiers(runtime.GetNode(nodeId));
        }

        /// <summary>환불된 노드마다 그 노드가 건 수정치를 뗀다.</summary>
        /// <param name="nodeIds">환불된 노드 id 목록</param>
        private void HandleRefunded(IReadOnlyList<int> nodeIds)
        {
            foreach (int nodeId in nodeIds)
            {
                stats.RemoveModifier(runtime.GetNode(nodeId));
            }
        }

        /// <summary>노드 데이터의 수정치를 노드를 source로 걸어 둔다.</summary>
        /// <param name="node">활성화된 노드</param>
        private void AddModifiers(SkillTreeNode node)
        {
            if (node.data == null)
            {
                return;
            }
            foreach (StatModifier modifier in node.data.stats)
            {
                if (!Enum.TryParse(modifier.stat, out EStatType type))
                {
                    Debug.LogWarning($"[SkillTreeStatApplier] Unknown stat '{modifier.stat}' in {node.data.name}.");
                    continue;
                }
                stats.AddModifier(type, ToStatModifier(modifier, node));
            }
        }

        /// <summary>노드 수정치를 스탯 수정치로 바꾼다 (Increased·More는 % → 소수).</summary>
        /// <param name="modifier">노드 수정치</param>
        /// <param name="source">수정치를 건 노드</param>
        /// <returns>스탯 수정치</returns>
        private static Stats.StatModifier ToStatModifier(StatModifier modifier, object source)
        {
            return modifier.modType switch
            {
                StatModType.Increased => new Stats.StatModifier(modifier.value / PERCENT, EStatModType.PercentAdd, source),
                StatModType.More => new Stats.StatModifier(modifier.value / PERCENT, EStatModType.PercentMult, source),
                _ => new Stats.StatModifier(modifier.value, EStatModType.Flat, source),
            };
        }
    }
}
