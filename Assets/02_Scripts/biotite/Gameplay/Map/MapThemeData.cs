using UnityEngine;
using UnityEngine.Serialization;

namespace Maps
{
    // 일직선 방 테마: 방 크기, 벽·아치·천장, 바닥·길, 갈라지는 블록 벽, 떠다니는 입자, 방 조명
    [CreateAssetMenu(fileName = "NewMapThemeData", menuName = "Map/Map Theme Data")]
    public class MapThemeData : ScriptableObject
    {
        [SerializeField, Min(2f)] private float roomWidth = 8f;        // 좌우 벽 사이 폭 (m)
        [SerializeField, Min(1f)] private float wallHeight = 4.5f;
        [SerializeField, Min(0f)] private float archSize = 1.5f;       // 벽과 천장이 만나는 모서리를 깎는 크기 (m)
        [SerializeField, FormerlySerializedAs("hedgeMaterial")] private Material wallMaterial;        // 벽·아치 재질 (반복 무늬)
        [SerializeField, FormerlySerializedAs("canopyMaterial")] private Material ceilingMaterial;    // 천장 재질 (반복 무늬)
        [SerializeField, Min(0.1f)] private float tileSize = 1f;       // 벽·천장 무늬 한 장의 크기 (m)

        [SerializeField] private Material groundMaterial;              // 방 바닥 전체 재질 (반복 무늬)
        [SerializeField] private Material pathMaterial;
        [SerializeField, Min(0.1f)] private float pathWidth = 2.5f;

        [SerializeField] private Material gateMaterial;                // 방 끝 블록 벽 재질
        [SerializeField, Min(0.1f)] private float gateBlockSize = 0.8f;

        [SerializeField, FormerlySerializedAs("fireflyMaterial")] private Material particleMaterial;                           // 방에 떠다니는 입자 (반딧불·영혼불·불티 등)
        [SerializeField, FormerlySerializedAs("fireflyColor")] private Color particleColor = new Color(1.6f, 2f, 0.6f);       // HDR, 블룸으로 빛남
        [SerializeField, FormerlySerializedAs("firefliesPerRoom"), Min(0)] private int particlesPerRoom = 40;

        [SerializeField] private Color roomLightColor = new Color(0.6f, 1f, 0.6f);
        [SerializeField, Min(0f)] private float roomLightIntensity = 2f;
        [SerializeField, Min(0f)] private float roomLightRange = 10f;

        public float RoomWidth => roomWidth;
        public float WallHeight => wallHeight;
        public float ArchSize => archSize;
        public Material WallMaterial => wallMaterial;
        public Material CeilingMaterial => ceilingMaterial;
        public float TileSize => tileSize;

        public Material GroundMaterial => groundMaterial;
        public Material PathMaterial => pathMaterial;
        public float PathWidth => pathWidth;

        public Material GateMaterial => gateMaterial;
        public float GateBlockSize => gateBlockSize;

        public Material ParticleMaterial => particleMaterial;
        public Color ParticleColor => particleColor;
        public int ParticlesPerRoom => particlesPerRoom;

        public Color RoomLightColor => roomLightColor;
        public float RoomLightIntensity => roomLightIntensity;
        public float RoomLightRange => roomLightRange;
    }
}
