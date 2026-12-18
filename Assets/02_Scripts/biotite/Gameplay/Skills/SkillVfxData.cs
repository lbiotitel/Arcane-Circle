using UnityEngine;

namespace Skills
{
    // 스킬 VFX의 프리팹과 생성 위치, 움직임 데이터
    [CreateAssetMenu(fileName = "NewSkillVfxData", menuName = "Skills/Skill Vfx Data")]
    public class SkillVfxData : ScriptableObject
    {
        [SerializeField] private GameObject prefab;
        [SerializeField, Range(0.05f, 2f)] private float scale = 1f;   // 날아가는 VFX 크기 배율
        [SerializeField] private ESpawnOrigin spawnOrigin;
        [SerializeField] private ESkillMotionType motionType;
        [SerializeField, Min(0.01f)] private float duration = 0.5f;   // 이동 또는 유지 시간 (초)
        [SerializeField, Min(0.01f)] private float lifetime = 1.5f;   // 생성부터 풀 반납까지 총 시간 (초), 도착 뒤 꼬리가 사라질 여유
        [SerializeField] private Vector3 spawnOffset;                  // 적을 바라보는 방향 기준 오프셋 (x 오른쪽, y 위, z 앞)
        [SerializeField] private float curveHeight = 2f;              // Bezier 곡선 높이
        [SerializeField, Min(0f)] private float spawnSpread;          // 발마다 시작 위치를 흔드는 반경
        [SerializeField, Min(1)] private int hitCount = 1;            // Beam이 지속 시간 동안 때리는 횟수, 피해는 횟수로 나눈다

        [SerializeField, Min(1)] private int shotCount = 1;             // 한 번 쏠 때 이어 나가는 발 수, 피해·명중은 첫 발에만 있고 뒷발은 연출
        [SerializeField, Min(0.01f)] private float shotInterval = 0.08f;   // 연발 사이 간격 (초)

        [SerializeField, Min(0.1f)] private float range = 15f;          // 최대 사거리 (m), 조준점을 이 안으로 제한
        [SerializeField, Min(0.05f)] private float radius = 1.5f;       // 원 범위 반경 (m)
        [SerializeField, Min(0.05f)] private float lineHalfWidth = 0.5f;   // 직선 범위 판정 반폭 (m)

        [SerializeField] private GameObject impactPrefab;             // 도착할 때 그 자리에 낼 VFX, 비우면 없음
        [SerializeField, Range(0.05f, 2f)] private float impactScale = 1f;   // 도착 VFX 크기 배율
        [SerializeField, Min(0.01f)] private float impactLifetime = 2f;   // 도착 VFX를 풀에 돌려줄 때까지의 시간 (초)

        public GameObject Prefab => prefab;
        public float Scale => scale;
        public ESpawnOrigin SpawnOrigin => spawnOrigin;
        public ESkillMotionType MotionType => motionType;
        public float Duration => duration;
        public float Lifetime => Mathf.Max(lifetime, duration);
        public Vector3 SpawnOffset => spawnOffset;
        public float CurveHeight => curveHeight;
        public float SpawnSpread => spawnSpread;
        public int HitsPerCast => motionType == ESkillMotionType.Beam ? hitCount : 1;
        public int ShotsPerCast => shotCount;
        public float ShotInterval => shotInterval;

        public float Range => range;
        public float Radius => radius;
        public float LineHalfWidth => lineHalfWidth;
        public bool IsLine => spawnOrigin == ESpawnOrigin.Self && (motionType == ESkillMotionType.Straight || motionType == ESkillMotionType.Beam);   // 시전자에서 뻗는 직선 범위인지, 아니면 조준점의 원

        public GameObject ImpactPrefab => impactPrefab;
        public float ImpactScale => impactScale;
        public float ImpactLifetime => impactLifetime;
    }
}
