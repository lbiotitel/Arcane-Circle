using UnityEngine;

namespace CastleSystem
{
    // 모든 성이 함께 쓰는 겉모습 에셋 묶음: 설치 연출과 병사·성벽 파편·음파 프리팹
    [CreateAssetMenu(fileName = "NewCastleVisual", menuName = "Castle/Castle Visual Data")]
    public class CastleVisualData : ScriptableObject
    {
        [SerializeField] private Material buildMaterial;           // 기물을 놓을 때 튀는 조각의 나무 재질

        [SerializeField] private Unit unitPrefab;        // 빈 병사, 레이어와 노릴 상대는 내보내는 성이 정한다

        [SerializeField] private BlessingOrb blessingOrb;   // 대결 시작 효과가 대상에게 날아가는 구슬

        [SerializeField] private ParticleSystem wallSpark;   // 성벽이 맞은 자리에서 튀는 불꽃
        [SerializeField] private ParticleSystem wallDust;    // 성벽이 한 단계 무너질 때 이는 먼지

        [SerializeField] private GameObject shockwave;   // 성벽이 절반이 되어 적을 밀어낼 때 퍼지는 음파

        public Material BuildMaterial => buildMaterial;

        public Unit UnitPrefab => unitPrefab;

        public BlessingOrb BlessingOrb => blessingOrb;

        public ParticleSystem WallSpark => wallSpark;
        public ParticleSystem WallDust => wallDust;

        public GameObject Shockwave => shockwave;
    }
}
