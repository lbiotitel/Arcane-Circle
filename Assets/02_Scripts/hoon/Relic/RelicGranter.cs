using System;
using GameEvents;

namespace Relics
{
    // 게임 이벤트를 구독해 조건이 맞는 이벤트형 획득처의 유물을 지급한다
    public class RelicGranter : IDisposable
    {
        private readonly RelicCollection relics;
        private readonly EventManager events;

        /// <summary>이벤트형 획득처가 쓰는 이벤트를 구독한다.</summary>
        /// <param name="relics">지급할 유물 컬렉션</param>
        /// <param name="events">전역 이벤트 매니저</param>
        public RelicGranter(RelicCollection relics, EventManager events)
        {
            this.relics = relics;
            this.events = events;
            events.Subscribe<BossDefeatedEvent>(HandleBossDefeated);
        }

        /// <summary>이벤트 구독을 해제한다.</summary>
        public void Dispose()
        {
            events.Unsubscribe<BossDefeatedEvent>(HandleBossDefeated);
        }

        /// <summary>보스 처치를 획득처들에 넘긴다.</summary>
        /// <param name="evt">보스 처치 이벤트</param>
        private void HandleBossDefeated(BossDefeatedEvent evt)
        {
            Grant(evt);
        }

        /// <summary>이벤트에 맞는 획득처를 가진 유물을 모두 지급한다.</summary>
        /// <param name="evt">발행된 이벤트</param>
        private void Grant(object evt)
        {
            foreach (RelicData relic in relics.All)
            {
                foreach (RelicSource source in relic.Sources)
                {
                    if (source is EventSource eventSource && eventSource.Matches(evt))
                    {
                        relics.Acquire(relic);
                        break;
                    }
                }
            }
        }
    }
}
