using System;
using System.Collections.Generic;
using GameEvents;

namespace Breakables
{
    // 대상 id별로 부순 횟수와 처치한 보스를 기록한다, 파괴·보스 처치 이벤트를 구독해 스스로 센다
    public class BreakRecord
    {
        private readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        public event Action<string, int> OnChanged;   // (대상 id, 새 횟수)

        private readonly HashSet<string> defeatedBosses = new HashSet<string>();
        public event Action<string> OnBossDefeated;    // 처치한 보스의 대상 id

        /// <summary>파괴·보스 처치 이벤트를 구독한다.</summary>
        /// <param name="events">이벤트를 받을 이벤트 매니저</param>
        public BreakRecord(EventManager events)
        {
            events.Subscribe<BreakableBrokenEvent>(HandleBroken);
            events.Subscribe<BossDefeatedEvent>(HandleBossDefeated);
        }

        /// <summary>대상 id의 부순 횟수를 반환한다.</summary>
        /// <param name="id">대상 id</param>
        /// <returns>부순 횟수, 기록이 없으면 0</returns>
        public int Get(string id)
        {
            return counts.TryGetValue(id, out int count) ? count : 0;
        }

        /// <summary>대상 id의 보스를 처치했는지 반환한다.</summary>
        /// <param name="id">대상 id</param>
        /// <returns>처치했는지</returns>
        public bool IsBossDefeated(string id)
        {
            return defeatedBosses.Contains(id);
        }

        /// <summary>보스를 아직 처치하지 않았고 requiredKills번 이상 부쉈으면 도전할 수 있다.</summary>
        /// <param name="id">대상 id</param>
        /// <param name="requiredKills">도전에 필요한 파괴 횟수</param>
        /// <returns>도전할 수 있는지</returns>
        public bool CanChallengeBoss(string id, int requiredKills)
        {
            return !IsBossDefeated(id) && Get(id) >= requiredKills;
        }

        /// <summary>부서진 대상의 횟수를 1 늘리고 알린다.</summary>
        /// <param name="e">파괴 이벤트</param>
        private void HandleBroken(BreakableBrokenEvent e)
        {
            int count = Get(e.Id) + 1;
            counts[e.Id] = count;
            OnChanged?.Invoke(e.Id, count);
        }

        /// <summary>처치한 보스를 기록하고 알린다.</summary>
        /// <param name="e">보스 처치 이벤트</param>
        private void HandleBossDefeated(BossDefeatedEvent e)
        {
            if (defeatedBosses.Add(e.Id)) OnBossDefeated?.Invoke(e.Id);
        }
    }
}
