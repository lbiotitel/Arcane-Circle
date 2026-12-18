using UnityEngine;

namespace WagonSystem
{
    // 대결 중 일어난 사건 하나
    public readonly struct DuelEvent
    {
        public readonly ETrigger Trigger;
        public readonly EDuelSide Side;     // 사건이 일어난 진영
        public readonly PlacedPart Part;    // 사건을 일으킨 기물, 대결 시작이면 null
        public readonly Vector3 Position;   // 일어난 자리 (쏠 때는 노린 자리)
        public readonly IStatusTarget Target;   // 맞거나 쓰러진 병사나 기물, 맞은 사건이면 공격자, 없으면 null
        public readonly double Amount;      // 쓴 행동력·얻은 보호막처럼 양으로 세는 값, 횟수면 1
        public readonly EStatus Status;     // 건 상태이상 (상태이상 사건에만)
        public readonly double Power;       // 폭발의 피해 배율 (폭발 사건에만)
        public readonly double Damage;      // 준 피해 (명중·가시 사건에만)

        /// <summary>사건 정보를 담아 만든다.</summary>
        /// <param name="trigger">사건 종류</param>
        /// <param name="side">일어난 진영</param>
        /// <param name="part">일으킨 기물, 없으면 null</param>
        /// <param name="position">일어난 자리</param>
        /// <param name="target">맞은 병사나 기물</param>
        /// <param name="amount">양으로 세는 값</param>
        /// <param name="status">건 상태이상</param>
        /// <param name="power">폭발의 피해 배율</param>
        /// <param name="damage">준 피해</param>
        public DuelEvent(ETrigger trigger, EDuelSide side, PlacedPart part, Vector3 position, IStatusTarget target = null, double amount = 1d, EStatus status = default, double power = 0d, double damage = 0d)
        {
            Trigger = trigger;
            Side = side;
            Part = part;
            Position = position;
            Target = target;
            Amount = amount;
            Status = status;
            Power = power;
            Damage = damage;
        }

        /// <summary>진영만 바꾼 사건을 만든다.</summary>
        /// <param name="side">일어난 진영</param>
        /// <returns>바꾼 사건</returns>
        public DuelEvent On(EDuelSide side)
        {
            return new DuelEvent(Trigger, side, Part, Position, Target, Amount, Status, Power, Damage);
        }
    }
}
