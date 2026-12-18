using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 상태이상 종류마다의 데이터 표, 에디터 문구·테스트에서도 읽도록 Resources에 둔다
    [CreateAssetMenu(fileName = "StatusTable", menuName = "Arcane Circle/Status Table")]
    public class StatusTable : ScriptableObject
    {
        private const string RESOURCE_PATH = "Data/StatusTable";

        [SerializeField] private List<StatusData> statuses = new List<StatusData>();

        private static StatusTable loaded;

        public static StatusTable Default   // Resources에서 한 번 불러온 표
        {
            get
            {
                if (loaded == null) loaded = Resources.Load<StatusTable>(RESOURCE_PATH);
                return loaded;
            }
        }

        /// <summary>그 종류의 데이터를 찾는다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>데이터</returns>
        public StatusData Get(EStatus status)
        {
            foreach (StatusData data in statuses) if (data != null && data.Type == status) return data;
            throw new KeyNotFoundException($"[StatusTable] {status} 데이터가 없다.");
        }
    }
}
