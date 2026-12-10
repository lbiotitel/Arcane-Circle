using System;

namespace Relics
{
    // 게임 이벤트가 조건에 맞으면 지급되는 획득처
    [Serializable]
    public abstract class EventSource : RelicSource
    {
        /// <summary>이벤트가 이 획득처 조건에 맞는지 확인한다.</summary>
        /// <param name="evt">발행된 이벤트</param>
        /// <returns>맞으면 true</returns>
        public abstract bool Matches(object evt);
    }
}
