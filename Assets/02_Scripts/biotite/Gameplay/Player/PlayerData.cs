using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;

// 플레이어 프리팹과 초기 스탯 값, PlayerFactory가 이걸로 플레이어를 만든다
[CreateAssetMenu(fileName = "PlayerData", menuName = "Player/Player Data")]
public class PlayerData : ScriptableObject
{
    // 모디파이어로 오르내리는 스탯 하나의 초기값
    [Serializable]
    public struct StatEntry
    {
        public EStatType type;
        public double baseValue;
        public double min;
        public double max;
        public EStatType parent;   // 모디파이어를 합산할 부모 스탯, 없으면 None
    }

    // 최대치 스탯에 묶인 자원 (예: 마나 → 최대 마나)
    [Serializable]
    public struct ResourceEntry
    {
        public EStatType type;
        public EStatType maxType;
    }

    [SerializeField] private Player prefab;
    [SerializeField] private List<StatEntry> stats = new List<StatEntry>();
    [SerializeField] private List<ResourceEntry> resources = new List<ResourceEntry>();

    public Player Prefab => prefab;

    /// <summary>초기값으로 스탯 컨테이너를 만든다. 부모·최대치 스탯은 목록에서 먼저 나와야 한다.</summary>
    /// <returns>초기 스탯이 등록된 컨테이너</returns>
    public StatContainer CreateStats()
    {
        StatContainer container = new StatContainer();
        Dictionary<EStatType, ModifierStat> created = new Dictionary<EStatType, ModifierStat>();
        foreach (StatEntry entry in stats)
        {
            ModifierStat parent = null;
            if (entry.parent != EStatType.None && !created.TryGetValue(entry.parent, out parent))
            {
                Logger.LogWarning($"[PlayerData] {entry.type}'s parent {entry.parent} is not listed before it.");
            }
            ModifierStat stat = new ModifierStat(entry.type, entry.baseValue, entry.min, entry.max, parent);
            container.AddStat(stat);
            created[entry.type] = stat;
        }
        foreach (ResourceEntry entry in resources)
        {
            if (created.TryGetValue(entry.maxType, out ModifierStat max))
            {
                container.AddStat(new ResourceStat(entry.type, max));
            }
            else
            {
                Logger.LogWarning($"[PlayerData] {entry.type}'s max stat {entry.maxType} is missing.");
            }
        }
        return container;
    }
}
