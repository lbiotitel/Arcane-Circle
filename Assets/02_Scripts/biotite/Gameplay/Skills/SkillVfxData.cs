using UnityEngine;

namespace Skills
{
    // 스킬 VFX의 프리팹과 생성 위치, 움직임 데이터
    [CreateAssetMenu(fileName = "NewSkillVfxData", menuName = "Skills/Skill Vfx Data")]
    public class SkillVfxData : ScriptableObject
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private ESpawnOrigin spawnOrigin;
        [SerializeField] private ESkillMotionType motionType;
        [SerializeField, Min(0.01f)] private float duration = 0.5f;   // 이동 또는 유지 시간 (초)
        [SerializeField, Min(0.01f)] private float lifetime = 1.5f;   // 생성부터 풀 반납까지 총 시간 (초), 도착 뒤 꼬리가 사라질 여유
        [SerializeField] private Vector3 spawnOffset;                  // 적을 바라보는 방향 기준 오프셋 (x 오른쪽, y 위, z 앞)
        [SerializeField] private float curveHeight = 2f;              // Bezier 곡선 높이

        [SerializeField] private GameObject impactPrefab;             // 도착할 때 그 자리에 낼 VFX, 비우면 없음
        [SerializeField, Min(0.01f)] private float impactLifetime = 2f;   // 도착 VFX를 풀에 돌려줄 때까지의 시간 (초)

        public GameObject Prefab => prefab;
        public ESpawnOrigin SpawnOrigin => spawnOrigin;
        public ESkillMotionType MotionType => motionType;
        public float Duration => duration;
        public float Lifetime => Mathf.Max(lifetime, duration);
        public Vector3 SpawnOffset => spawnOffset;
        public float CurveHeight => curveHeight;

        public GameObject ImpactPrefab => impactPrefab;
        public float ImpactLifetime => impactLifetime;
    }
}
