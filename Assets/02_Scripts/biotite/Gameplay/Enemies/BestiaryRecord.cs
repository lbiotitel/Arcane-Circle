using System.Collections.Generic;
using GameEvents;

namespace Enemies
{
    // 스폰되어 본 몬스터 id 기록, 적을 세웠다는 이벤트를 구독해 처음 본 몬스터를 더한다
    public class BestiaryRecord
    {
        private readonly HashSet<string> seen = new HashSet<string>();

        /// <summary>적을 세웠다는 이벤트를 구독한다 (앱이 끝날 때까지 산다).</summary>
        /// <param name="events">구독할 이벤트 매니저, null이면 구독하지 않는다 (테스트)</param>
        public BestiaryRecord(EventManager events)
        {
            events?.Subscribe<EnemySpawnedEvent>(HandleEnemySpawned);
        }

        /// <summary>본 적이 있는 몬스터인지 반환한다.</summary>
        /// <param name="id">EnemyData.Id</param>
        /// <returns>본 적이 있는지</returns>
        public bool IsSeen(string id)
        {
            return !string.IsNullOrEmpty(id) && seen.Contains(id);
        }

        /// <summary>처음 본 몬스터면 기록한다.</summary>
        /// <param name="evt">적을 세웠다는 이벤트</param>
        private void HandleEnemySpawned(EnemySpawnedEvent evt)
        {
            if (!string.IsNullOrEmpty(evt.Id)) seen.Add(evt.Id);
        }
    }
}
