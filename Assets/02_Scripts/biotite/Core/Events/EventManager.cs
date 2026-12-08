using System;
using System.Collections.Generic;

namespace GameEvents
{
    // 이벤트 타입(struct)으로 구독·발행하는 전역 이벤트 허브, Managers가 합성한다
    public class EventManager
    {
        private readonly Dictionary<Type, Delegate> handlers = new Dictionary<Type, Delegate>();

        /// <summary>T 이벤트를 받을 핸들러를 등록한다.</summary>
        /// <param name="handler">이벤트를 받을 핸들러</param>
        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            handlers.TryGetValue(typeof(T), out Delegate current);
            handlers[typeof(T)] = Delegate.Combine(current, handler);
        }

        /// <summary>등록한 핸들러를 뺀다.</summary>
        /// <param name="handler">뺄 핸들러</param>
        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (!handlers.TryGetValue(typeof(T), out Delegate current))
            {
                return;
            }
            Delegate next = Delegate.Remove(current, handler);
            if (next == null)
            {
                handlers.Remove(typeof(T));
            }
            else
            {
                handlers[typeof(T)] = next;
            }
        }

        /// <summary>T 이벤트를 구독자 모두에게 보낸다.</summary>
        /// <param name="evt">보낼 이벤트</param>
        public void Publish<T>(T evt) where T : struct
        {
            if (handlers.TryGetValue(typeof(T), out Delegate current))
            {
                ((Action<T>)current).Invoke(evt);
            }
        }
    }
}
