using UnityEngine;

namespace Items
{
    // 몬스터가 떨어뜨리는 부산물, 장착하지 않고 손님에게 파는 거래 전용 아이템
    [CreateAssetMenu(fileName = "NewLootData", menuName = "Items/Loot Data")]
    public class LootData : ItemData
    {
        [SerializeField] private Sprite icon;   // 정리 화면과 UI에 쓰는 아이콘 (PixelIcons16)

        [SerializeField] private Vector2Int size = Vector2Int.one;   // 가방에서 차지하는 칸 (가로×세로, 회전하면 맞바뀜)
        [SerializeField, Min(1)] private int maxStack = 1;           // 가방 한 자리에 쌓을 수 있는 최대 개수

        public Sprite Icon => icon;
        public Vector2Int Size => size;
        public int MaxStack => maxStack;
    }
}
