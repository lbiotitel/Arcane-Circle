using System;
using UnityEngine;

namespace Prototype.Runner
{
    // 이웃 보너스 한 줄, 범위 안의 targetKind 부품마다 stat을 준다 (포탑이면 그 포탑에, 아니면 마차에), 성장형이면 쌓인 횟수만큼 곱한다
    [Serializable]
    public struct NeighborBonus
    {
        [SerializeField] private EWagonPartKind targetKind;
        [SerializeField] private ENeighborArea area;
        [SerializeField] private bool growing;   // 카드 구간(100m)을 지날 때마다 한 번씩 더 쌓인다
        [SerializeField] private EquipmentStat stat;

        public EWagonPartKind TargetKind => targetKind;
        public ENeighborArea Area => area;
        public bool Growing => growing;
        public EquipmentStat Stat => stat;
    }
}
