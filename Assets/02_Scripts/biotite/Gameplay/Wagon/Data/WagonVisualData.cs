using UnityEngine;
using UnityEngine.Serialization;

namespace WagonSystem
{
    // 모든 요새가 함께 쓰는 겉모습 에셋 묶음: 설치·파손·피격 연출과 병사 프리팹
    [CreateAssetMenu(fileName = "NewWagonVisual", menuName = "Run/Wagon Visual Data")]
    public class WagonVisualData : ScriptableObject
    {
        [SerializeField] private Material buildMaterial;           // 기물을 놓을 때 튀는 조각의 나무 재질
        [SerializeField] private GameObject smokePrefab;           // 부서진 기물에서 피어오를 연기
        [SerializeField] private GameObject explosionPrefab;       // 기물이 부서지는 순간 터질 폭발
        [SerializeField] private ParticleSystem hitSparkPrefab;    // 맞은 기물의 겉면에서 튀는 불꽃

        [SerializeField, FormerlySerializedAs("escortPrefab")] private Unit unitPrefab;        // 빈 병사, 레이어와 노릴 상대는 내보내는 마차가 정한다

        public Material BuildMaterial => buildMaterial;
        public GameObject SmokePrefab => smokePrefab;
        public GameObject ExplosionPrefab => explosionPrefab;
        public ParticleSystem HitSparkPrefab => hitSparkPrefab;

        public Unit UnitPrefab => unitPrefab;
    }
}
