using UnityEngine;

namespace WagonSystem
{
    // 모든 성이 함께 쓰는 겉모습 에셋 묶음: 설치·피격 연출과 병사 프리팹
    [CreateAssetMenu(fileName = "NewWagonVisual", menuName = "Wagon/Wagon Visual Data")]
    public class CastleVisualData : ScriptableObject
    {
        [SerializeField] private Material buildMaterial;           // 기물을 놓을 때 튀는 조각의 나무 재질

        [SerializeField] private Unit unitPrefab;        // 빈 병사, 레이어와 노릴 상대는 내보내는 성이 정한다

        public Material BuildMaterial => buildMaterial;

        public Unit UnitPrefab => unitPrefab;
    }
}
