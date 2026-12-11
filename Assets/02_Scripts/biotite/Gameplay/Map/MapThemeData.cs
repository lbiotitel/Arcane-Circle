using UnityEngine;

namespace Maps
{
    // 일직선 방 테마: 방 크기, 벽·아치·천장, 흙길, 빛나는 늪물 띠, 소품, 갈라지는 블록 벽, 반딧불, 방 조명
    [CreateAssetMenu(fileName = "NewMapThemeData", menuName = "Map/Map Theme Data")]
    public class MapThemeData : ScriptableObject
    {
        [SerializeField, Min(2f)] private float roomWidth = 8f;        // 좌우 벽 사이 폭 (m)
        [SerializeField, Min(1f)] private float wallHeight = 4.5f;
        [SerializeField, Min(0f)] private float archSize = 1.5f;       // 벽과 천장이 만나는 모서리를 깎는 크기 (m)
        [SerializeField] private Material hedgeMaterial;               // 벽·아치 재질 (반복 무늬)
        [SerializeField] private Material canopyMaterial;              // 천장 재질 (반복 무늬)
        [SerializeField, Min(0.1f)] private float tileSize = 1f;       // 벽·천장 무늬 한 장의 크기 (m)

        [SerializeField] private Material pathMaterial;
        [SerializeField, Min(0.1f)] private float pathWidth = 2.5f;

        [SerializeField] private Material waterMaterial;               // 길 양옆 늪물 띠 재질 (발광)
        [SerializeField] private Vector2 waterWidth = new Vector2(0.6f, 1.5f);   // 늪물 띠 한 칸 폭 최소·최대 (m)
        [SerializeField, Min(0.1f)] private float waterStep = 0.6f;    // 늪물 띠 한 칸 길이, 가장자리 계단 크기 (m)

        [SerializeField] private Material spriteMaterial;              // 소품 빌보드 재질
        [SerializeField] private Sprite[] wallSprites;                 // 벽 밑에 세울 나무·덤불
        [SerializeField] private Vector2 wallScale = new Vector2(1.2f, 2f);   // 벽 소품 크기 배율 최소·최대
        [SerializeField, Min(0.3f)] private float wallSpriteStep = 1.4f;      // 벽 소품 간격 (m)
        [SerializeField] private Sprite[] floorSprites;                // 늪물과 벽 사이에 흩을 꽃·고사리
        [SerializeField] private Vector2 floorScale = new Vector2(0.5f, 0.8f);
        [SerializeField, Min(0)] private int floorDecorPerRoom = 8;

        [SerializeField] private Material gateMaterial;                // 방 끝 블록 벽 재질
        [SerializeField, Min(0.1f)] private float gateBlockSize = 0.8f;

        [SerializeField] private Material fireflyMaterial;
        [SerializeField] private Color fireflyColor = new Color(1.6f, 2f, 0.6f);   // HDR, 블룸으로 빛남
        [SerializeField, Min(0)] private int firefliesPerRoom = 40;

        [SerializeField] private Color roomLightColor = new Color(0.6f, 1f, 0.6f);
        [SerializeField, Min(0f)] private float roomLightIntensity = 2f;
        [SerializeField, Min(0f)] private float roomLightRange = 10f;

        public float RoomWidth => roomWidth;
        public float WallHeight => wallHeight;
        public float ArchSize => archSize;
        public Material HedgeMaterial => hedgeMaterial;
        public Material CanopyMaterial => canopyMaterial;
        public float TileSize => tileSize;

        public Material PathMaterial => pathMaterial;
        public float PathWidth => pathWidth;

        public Material WaterMaterial => waterMaterial;
        public Vector2 WaterWidth => waterWidth;
        public float WaterStep => waterStep;

        public Material SpriteMaterial => spriteMaterial;
        public Sprite[] WallSprites => wallSprites;
        public Vector2 WallScale => wallScale;
        public float WallSpriteStep => wallSpriteStep;
        public Sprite[] FloorSprites => floorSprites;
        public Vector2 FloorScale => floorScale;
        public int FloorDecorPerRoom => floorDecorPerRoom;

        public Material GateMaterial => gateMaterial;
        public float GateBlockSize => gateBlockSize;

        public Material FireflyMaterial => fireflyMaterial;
        public Color FireflyColor => fireflyColor;
        public int FirefliesPerRoom => firefliesPerRoom;

        public Color RoomLightColor => roomLightColor;
        public float RoomLightIntensity => roomLightIntensity;
        public float RoomLightRange => roomLightRange;
    }
}
