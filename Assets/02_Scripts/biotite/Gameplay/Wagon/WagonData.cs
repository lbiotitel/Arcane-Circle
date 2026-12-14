using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 마차 초기 스탯 (체력·공격력·이동 속도·짐칸 등), 빠진 스탯은 공용 기본값
    [CreateAssetMenu(fileName = "WagonData", menuName = "Wagon/Wagon Data")]
    public class WagonData : ScriptableObject
    {
        [SerializeField] private StatBlock statBlock = new StatBlock();

        public StatBlock Stats => statBlock;
    }
}
