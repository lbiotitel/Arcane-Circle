using System.Collections.Generic;

namespace CastleSystem
{
    // 대결 한 판의 사건 줄, 일이 일어난 곳이 직접 넣고 TriggerRunner가 때가 된 것부터 꺼낸다
    public class TriggerEventQueue
    {
        private const int MAX_DEPTH = 8;              // 효과가 일으킨 사건이 이어질 수 있는 단계 수
        public const float CHAIN_DELAY = 0.05f;      // 사건이 일어나고 능력이 발동할 때까지 시간 (초)

        private readonly Queue<(TriggerEvent triggerEvent, int depth, float due)> pending = new Queue<(TriggerEvent triggerEvent, int depth, float due)>();
        private bool isOpen;     // 대결 중이라 사건을 받는지
        private float elapsed;   // 사건을 받기 시작하고 지난 시간, 줄 서는 동안도 흐른다 (초)

        public float Clock { get; private set; }        // 돌격하고 지난 시간 (초)
        public int ApplyingDepth { get; set; } = -1;    // 지금 적용 중인 효과의 단계, 적용 중이 아니면 -1

        /// <summary>시간을 처음으로 돌리고 사건을 받기 시작한다.</summary>
        public void Open()
        {
            pending.Clear();
            Clock = 0f;
            elapsed = 0f;
            isOpen = true;
        }

        /// <summary>남은 사건을 버리고 더 받지 않는다.</summary>
        public void Close()
        {
            pending.Clear();
            isOpen = false;
        }

        /// <summary>사건을 기다리는 시간을 흘리고, 싸우는 중이면 대결 시간도 흘린다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        /// <param name="isFighting">돌격한 뒤인지</param>
        public void Advance(float deltaTime, bool isFighting)
        {
            elapsed += deltaTime;
            if (isFighting) Clock += deltaTime;
        }

        /// <summary>사건을 줄에 넣는다 (대결 중이 아니거나 연쇄가 너무 깊으면 버린다).</summary>
        /// <param name="triggerEvent">일어난 사건</param>
        public void Enqueue(TriggerEvent triggerEvent)
        {
            if (!isOpen || ApplyingDepth + 1 > MAX_DEPTH) return;
            pending.Enqueue((triggerEvent, ApplyingDepth + 1, elapsed + CHAIN_DELAY));
        }

        /// <summary>때가 된 사건을 하나 꺼낸다.</summary>
        /// <param name="triggerEvent">꺼낸 사건</param>
        /// <param name="depth">사건의 연쇄 단계</param>
        /// <returns>꺼냈는지</returns>
        public bool TryDequeue(out TriggerEvent triggerEvent, out int depth)
        {
            triggerEvent = default;
            depth = 0;
            if (pending.Count == 0 || pending.Peek().due > elapsed) return false;
            (triggerEvent, depth, _) = pending.Dequeue();
            return true;
        }
    }
}
