using System.Collections.Generic;
using UnityEngine;

namespace Relics
{
    // 전체 유물 목록, 순서가 진열장 받침대 순서다
    [CreateAssetMenu(fileName = "RelicDatabase", menuName = "Items/Relic Database")]
    public class RelicDatabase : ScriptableObject
    {
        [SerializeField] private List<RelicData> relics = new List<RelicData>();

        public IReadOnlyList<RelicData> Relics => relics;
    }
}
