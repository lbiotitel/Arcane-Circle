using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;

namespace SkillTree
{
    // 노드 랭크가 바뀐 만큼 NodeData 수정치를 StatContainer에 걸거나 뗀다
    public class SkillTreeStatApplier : IDisposable
    {
        private const float PERCENT = 100f;   // NodeData의 % 값을 소수로 바꾸는 나눗수

        private readonly SkillTreeRuntime runtime;
        private readonly StatContainer stats;
        // 노드 id → 랭크마다 건 수정치의 source (인덱스 = 랭크 - 1)
        private readonly Dictionary<int, List<object>> rankSources = new Dictionary<int, List<object>>();

        /// <summary>런타임의 노드 변경을 구독해 스탯에 반영한다.</summary>
        /// <param name="runtime">스킬 트리 런타임</param>
        /// <param name="stats">수정치를 걸 스탯 컨테이너</param>
        public SkillTreeStatApplier(SkillTreeRuntime runtime, StatContainer stats)
        {
            this.runtime = runtime;
            this.stats = stats;
            runtime.OnNodeChanged += HandleNodeChanged;
        }

        /// <summary>런타임 구독을 해제한다.</summary>
        public void Dispose()
        {
            runtime.OnNodeChanged -= HandleNodeChanged;
        }

        /// <summary>노드의 현재 랭크와 건 랭크 수가 같아지도록 랭크 단위로 수정치를 걸거나 뗀다.</summary>
        /// <param name="nodeId">바뀐 노드 id</param>
        private void HandleNodeChanged(int nodeId)
        {
            if (!rankSources.TryGetValue(nodeId, out List<object> sources))
            {
                sources = new List<object>();
                rankSources.Add(nodeId, sources);
            }
            int rank = runtime.GetRank(nodeId);
            while (sources.Count < rank)
            {
                sources.Add(AddRank(runtime.GetData(nodeId)));
            }
            while (sources.Count > rank)
            {
                stats.RemoveModifier(sources[sources.Count - 1]);
                sources.RemoveAt(sources.Count - 1);
            }
        }

        /// <summary>노드 데이터의 수정치를 한 랭크만큼 건다.</summary>
        /// <param name="data">노드 데이터 (없으면 아무것도 걸지 않음)</param>
        /// <returns>이번 랭크 수정치에 쓴 source</returns>
        private object AddRank(NodeData data)
        {
            object source = new object();
            if (data == null)
            {
                return source;
            }
            foreach (StatModifier modifier in data.stats)
            {
                if (!Enum.TryParse(modifier.stat, out EStatType type))
                {
                    Debug.LogWarning($"[SkillTreeStatApplier] Unknown stat '{modifier.stat}' in {data.name}.");
                    continue;
                }
                stats.AddModifier(type, ToStatModifier(modifier, source));
            }
            return source;
        }

        /// <summary>노드 수정치를 스탯 수정치로 바꾼다 (Increased·More는 % → 소수).</summary>
        /// <param name="modifier">노드 수정치</param>
        /// <param name="source">수정치를 건 주체</param>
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
