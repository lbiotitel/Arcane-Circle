using UnityEngine;

namespace Items
{
    // 몬스터가 떨어뜨리는 부산물, 장착하지 않고 손님에게 파는 거래 전용 아이템
    [CreateAssetMenu(fileName = "NewLootData", menuName = "Items/Loot Data")]
    public class LootData : ItemData
    {
        [SerializeField] private Sprite icon;   // 드롭 빌보드와 UI에 쓰는 아이콘 (PixelIcons16)

        public Sprite Icon => icon;
    }
}
