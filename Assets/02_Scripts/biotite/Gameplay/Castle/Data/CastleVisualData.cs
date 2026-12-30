using UnityEngine;

namespace CastleSystem
{
    // 모든 성이 함께 쓰는 겉모습 에셋 묶음: 설치 연출과 병사·불꽃 프리팹
    [CreateAssetMenu(fileName = "NewCastleVisual", menuName = "Castle/Castle Visual Data")]
    public class CastleVisualData : ScriptableObject
    {
        [SerializeField] private Material buildMaterial;           // 기물을 놓을 때 튀는 조각의 나무 재질

        [SerializeField] private Unit unitPrefab;        // 빈 병사, 레이어와 노릴 상대는 내보내는 성이 정한다

        [SerializeField] private BlessingOrb blessingOrb;   // 대결 시작 효과가 대상에게 날아가는 구슬

        [SerializeField] private RageFlames rageFlames;   // 대결이 길어지면 병사들이 뿜는 불꽃

        [SerializeField] private ParticleSystem wallSpark;   // 성벽이 맞은 자리에서 튀는 불꽃
        [SerializeField] private ParticleSystem wallDust;    // 성벽이 한 단계 무너질 때 이는 먼지

        public Material BuildMaterial => buildMaterial;

        public Unit UnitPrefab => unitPrefab;

        public BlessingOrb BlessingOrb => blessingOrb;

        public RageFlames RageFlames => rageFlames;

        public ParticleSystem WallSpark => wallSpark;
        public ParticleSystem WallDust => wallDust;
    }
}
