using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 모든 마차가 같이 쓰는 초기 스탯(빠진 스탯은 공용 기본값)과 조립 격자 규격
    [CreateAssetMenu(fileName = "WagonData", menuName = "Wagon/Wagon Data")]
    public class WagonData : ScriptableObject
    {
        [SerializeField] private StatBlock statBlock = new StatBlock();

        [SerializeField] private Vector2Int gridSize = new Vector2Int(9, 11);   // 조립 격자 칸 수
        [SerializeField] private RectInt chassis = new RectInt(3, 4, 3, 3);     // 뗄 수 없는 기본 차대
        [SerializeField] private Vector2Int driverCell = new Vector2Int(4, 5);  // 차대의 가운데 칸 (모형 위치의 기준)

        public StatBlock Stats => statBlock;

        /// <summary>기본 차대만 있는 빈 조립 모델을 만든다.</summary>
        /// <param name="effectBank">두 마차가 함께 쓰는 효과 은행</param>
        /// <returns>빈 조립 모델</returns>
        public WagonLayout CreateLayout(EffectBank effectBank)
        {
            return new WagonLayout(gridSize, chassis, driverCell, effectBank);
        }
    }
}
