using UnityEngine;

namespace Stats
{
    // 모든 엔티티가 공통으로 쓰는 스탯 기본값, 데이터에 빠진 스탯은 여기서 채운다
    [CreateAssetMenu(fileName = "DefaultStats", menuName = "Stats/Default Stats")]
    public class DefaultStats : ScriptableObject
    {
        [SerializeField] private StatBlock stats = new StatBlock();

        public StatBlock Stats => stats;
    }
}
