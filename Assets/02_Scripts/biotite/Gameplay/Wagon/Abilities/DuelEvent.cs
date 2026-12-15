using UnityEngine;

namespace WagonSystem
{
    // 대결 중 일어난 사건 하나
    public readonly struct DuelEvent
    {
        public readonly ETrigger Trigger;
        public readonly EDuelSide Side;     // 사건이 일어난 진영
        public readonly PlacedPart Part;    // 사건을 일으킨 부품, 대결 시작이면 null
        public readonly Vector3 Position;   // 일어난 자리 (쏠 때는 노린 자리)
        public readonly IStatusTarget Target;   // 맞은 병사나 부품, 명중이 아니면 null

        /// <summary>사건 정보를 담아 만든다.</summary>
        /// <param name="trigger">사건 종류</param>
        /// <param name="side">일어난 진영</param>
        /// <param name="part">일으킨 부품, 없으면 null</param>
        /// <param name="position">일어난 자리</param>
        /// <param name="target">맞은 병사나 부품</param>
        public DuelEvent(ETrigger trigger, EDuelSide side, PlacedPart part, Vector3 position, IStatusTarget target = null)
        {
            Trigger = trigger;
            Side = side;
            Part = part;
            Position = position;
            Target = target;
        }
    }
}
