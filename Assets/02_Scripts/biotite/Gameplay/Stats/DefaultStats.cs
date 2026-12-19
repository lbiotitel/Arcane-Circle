using UnityEngine;

namespace Stats
{
    // 모든 엔티티가 공통으로 쓰는 스탯 기본값, 데이터에 빠진 스탯은 여기서 채운다
    [CreateAssetMenu(fileName = "DefaultStats", menuName = "Stats/Default Stats")]
    public class DefaultStats : ScriptableObject
    {
        [SerializeField] private StatBlock stats = new StatBlock();

        public StatBlock Stats => stats;

        /// <summary>빠진 스탯을 공용 기본값으로 채운 컨테이너를 만든다.</summary>
        /// <param name="block">자기 스탯 초기값</param>
        /// <returns>스탯 컨테이너</returns>
        public static StatContainer CreateContainer(StatBlock block)
        {
            DefaultStats defaults = Managers.Resource.Get<DefaultStats>(Defines.Resource.Data.DEFAULT_STATS);
            return block.CreateStats(defaults != null ? defaults.stats : null);
        }
    }
}
