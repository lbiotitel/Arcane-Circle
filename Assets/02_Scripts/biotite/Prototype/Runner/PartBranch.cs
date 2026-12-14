using System;
using UnityEngine;

namespace Prototype.Runner
{
    // 부품 강화 갈래 하나, 단계마다 statPerLevel을 한 번 더 준다 (포탑이면 그 포탑에, 아니면 마차에)
    [Serializable]
    public struct PartBranch
    {
        [SerializeField] private string displayName;
        [SerializeField] private EquipmentStat statPerLevel;
        [SerializeField, Min(1)] private int maxLevel;

        public string DisplayName => displayName;
        public EquipmentStat StatPerLevel => statPerLevel;
        public int MaxLevel => Mathf.Max(1, maxLevel);
    }
}
