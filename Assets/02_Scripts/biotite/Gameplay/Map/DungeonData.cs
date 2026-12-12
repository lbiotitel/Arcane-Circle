using UnityEngine;

namespace Maps
{
    // 던전 지도에서 고를 던전 하나: 이름·아이콘·지도 위 위치, 판에 쓸 지도 규칙, 열리는 조건(선행 던전 보스 처치)
    [CreateAssetMenu(fileName = "NewDungeonData", menuName = "Map/Dungeon Data")]
    public class DungeonData : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private Vector2 mapPosition;              // 던전 지도 위 아이콘 위치 (지도 가운데 기준 UI 좌표)

        [SerializeField] private MapGenerationData mapData;        // 이 던전 판의 지도 규칙
        [SerializeField] private DungeonData requiredDungeon;      // 이 던전 보스를 잡아야 열림, 비우면 처음부터 열림

        public string Id => id;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public Vector2 MapPosition => mapPosition;
        public MapGenerationData MapData => mapData;
        public DungeonData RequiredDungeon => requiredDungeon;
    }
}
