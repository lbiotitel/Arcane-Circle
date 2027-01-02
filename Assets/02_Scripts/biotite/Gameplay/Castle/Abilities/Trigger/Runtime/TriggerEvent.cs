using UnityEngine;

namespace CastleSystem
{
    // 대결 중 일어난 사건 하나
    public readonly struct TriggerEvent
    {
        public readonly ETrigger Trigger;
        public readonly EDuelSide Side;     // 사건이 일어난 진영
        public readonly PlacedPart Part;    // 사건을 일으킨 기물, 대결 시작이면 null
        public readonly Vector3 Position;   // 일어난 자리 (쏠 때는 노린 자리)
        public readonly IStatusTarget Target;   // 맞거나 쓰러진 병사, 맞은 사건이면 공격자, 없으면 null
        public readonly double Amount;      // 사건의 크기 (준 피해·잃은 체력·폭발 배율·주사위 눈), 크기가 없으면 1
        public readonly EStatus Status;     // 건 상태이상 (상태이상 사건에만)
        public readonly Unit Unit;          // 때리거나 쓰러뜨리거나 나온 병사 (공격·등장 사건에만), 포탑이면 null
        public Unit Subject => Trigger == ETrigger.UnitDied ? Target as Unit : Unit;   // 사건의 주인공 병사, 사망이면 쓰러진 병사

        /// <summary>사건 정보를 담아 만든다.</summary>
        /// <param name="trigger">사건 종류</param>
        /// <param name="side">일어난 진영</param>
        /// <param name="part">일으킨 기물, 없으면 null</param>
        /// <param name="position">일어난 자리</param>
        /// <param name="target">맞은 병사</param>
        /// <param name="amount">사건의 크기</param>
        /// <param name="status">건 상태이상</param>
        /// <param name="unit">일으킨 병사, 포탑이면 null</param>
        public TriggerEvent(ETrigger trigger, EDuelSide side, PlacedPart part, Vector3 position, IStatusTarget target = null, double amount = 1d, EStatus status = default, Unit unit = null)
        {
            Trigger = trigger;
            Side = side;
            Part = part;
            Position = position;
            Target = target;
            Amount = amount;
            Status = status;
            Unit = unit;
        }
    }
}
