using System.Collections.Generic;
using Items;
using UnityEngine;

namespace Prototype.Runner
{
    // 이번 판에서만 쓰는 전투 장비, 칸 하나에 끼워 스탯을 건다
    [CreateAssetMenu(fileName = "NewEquipmentData", menuName = "Prototype/Equipment Data")]
    public class EquipmentData : ItemData
    {
        [SerializeField] private Sprite icon;   // 비교 창·바닥에 보일 아이콘 (PixelIcons16)

        [SerializeField] private EEquipSlot slot;
        [SerializeField] private List<EquipmentStat> stats = new List<EquipmentStat>();

        public Sprite Icon => icon;
        public EEquipSlot Slot => slot;
        public IReadOnlyList<EquipmentStat> Stats => stats;
    }
}
