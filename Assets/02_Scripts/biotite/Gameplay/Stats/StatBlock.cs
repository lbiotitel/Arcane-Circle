using System;
using System.Collections.Generic;
using UnityEngine;

namespace Stats
{
    // 데이터 에셋 안에 필드로 넣는 스탯 초기값 묶음, 빠진 스탯은 기본값 묶음에서 채워 StatContainer를 만든다
    [Serializable]
    public class StatBlock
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

        // 최대치 스탯에 묶인 자원 (예: 체력 → 최대 체력)
        [Serializable]
        public struct ResourceEntry
        {
            public EStatType type;
            public EStatType maxType;
        }

        [SerializeField] private List<StatEntry> stats = new List<StatEntry>();
        [SerializeField] private List<ResourceEntry> resources = new List<ResourceEntry>();

        /// <summary>이 묶음에 적힌 스탯의 초기값을 반환한다.</summary>
        /// <param name="type">찾을 스탯 종류</param>
        /// <returns>초기값, 적혀 있지 않으면 0</returns>
        public double GetBaseValue(EStatType type)
        {
            foreach (StatEntry entry in stats)
                if (entry.type == type) return entry.baseValue;
            return 0d;
        }

        /// <summary>이 묶음의 값으로 스탯 컨테이너를 만든다. 여기 없는 스탯·자원은 기본값 묶음에서 채운다.</summary>
        /// <param name="fallback">빠진 스탯을 채울 기본값 묶음, 없으면 null</param>
        /// <returns>초기 스탯이 등록된 컨테이너</returns>
        public StatContainer CreateStats(StatBlock fallback)
        {
            StatContainer container = new StatContainer();
            Dictionary<EStatType, ModifierStat> created = new Dictionary<EStatType, ModifierStat>();
            foreach (StatEntry entry in Merge(fallback?.stats, stats, e => e.type))
            {
                ModifierStat parent = null;
                if (entry.parent != EStatType.None && !created.TryGetValue(entry.parent, out parent))
                    Logger.LogWarning($"[StatBlock] {entry.type}'s parent {entry.parent} is not listed before it.");
                ModifierStat stat = new ModifierStat(entry.type, entry.baseValue, entry.min, entry.max, parent);
                container.AddStat(stat);
                created[entry.type] = stat;
            }
            foreach (ResourceEntry entry in Merge(fallback?.resources, resources, e => e.type))
            {
                if (created.TryGetValue(entry.maxType, out ModifierStat max)) container.AddStat(new ResourceStat(entry.type, max));
                else Logger.LogWarning($"[StatBlock] {entry.type}'s max stat {entry.maxType} is missing.");
            }
            return container;
        }

        /// <summary>기본값 순서대로 두되 같은 종류는 자기 값으로 바꾸고, 기본값에 없는 자기 항목은 뒤에 붙인다.</summary>
        /// <param name="fallback">기본값 항목, 없으면 null</param>
        /// <param name="own">자기 항목</param>
        /// <param name="keyOf">항목의 스탯 종류를 꺼내는 함수</param>
        /// <returns>합친 항목 목록</returns>
        private static List<T> Merge<T>(List<T> fallback, List<T> own, Func<T, EStatType> keyOf)
        {
            Dictionary<EStatType, T> ownByType = new Dictionary<EStatType, T>();
            foreach (T entry in own) ownByType[keyOf(entry)] = entry;
            List<T> result = new List<T>();
            if (fallback != null)
            {
                foreach (T entry in fallback)
                {
                    EStatType type = keyOf(entry);
                    result.Add(ownByType.Remove(type, out T mine) ? mine : entry);
                }
            }
            foreach (T entry in own)
                if (ownByType.ContainsKey(keyOf(entry))) result.Add(entry);
            return result;
        }
    }
}
