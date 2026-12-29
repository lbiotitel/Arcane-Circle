using Combat;
using UnityEngine;

namespace CastleSystem
{
    // 병사의 이동: 줄 자리로 뛰어가 서고, 돌격하면 대상에게 곧장 다가가며 넉백에 밀린다 (높이는 지상·공중이 정한다)
    public abstract class UnitMover
    {
        private const float CLIMB_SPEED = 4f;        // 오르내리는 속도 (m/초)
        protected readonly Transform body;
        protected float altitude;                    // 흔들림을 뺀 지금 높이

        private const float RIVAL_STOP = 0.8f;       // 한 걸음에 가장 가까이 다가갈 수 있는 거리 (사거리 비율)
        private const float STOP_MARGIN = 0.01f;     // 다 다가간 것으로 보는 오차 (m)
        private const float SEPARATE_RATE = 8f;          // 겹친 만큼을 1초에 몇 번 밀어낼지
        private const float MAX_SEPARATE_SHARE = 0.25f;  // 한 프레임에 밀어낼 수 있는 비율, 배속에서도 튕기지 않게 막는다

        private const float MIN_FACING = 0.001f;     // 이보다 가까우면 몸을 돌리지 않는다 (m²)

        private const float MARCH_SPEED = 14f;   // 줄 자리로 뛰어가는 속도 (m/초)
        private float marchRate;     // 줄 자리로 갈 때의 속도 배율, 덩치가 크면 느리다
        private Vector3 lineSlot;    // 줄 자리
        private Vector3 lineFront;   // 줄에서 바라볼 방향
        public bool IsHolding { get; private set; }   // 줄 자리로 가거나 서서 돌격을 기다리는 중인지
        public bool IsInLine { get; private set; }    // 줄 자리에 섰는지

        private const float PUSH_TIME = 0.125f;           // 1m 밀려나는 시간 (초)
        private Vector3 knockbackVelocity;                // 지금 밀려나는 속도, 0으로 줄어든다
        private float knockbackSlowdown;                  // 초마다 줄어드는 속도
        public bool IsPushed => knockbackVelocity != Vector3.zero;   // 밀려나는 중인지

        private const float THROW_SPEED = 14f;    // 던져져 날아가는 속도 (m/초)
        private const float THROW_HEIGHT = 3f;    // 던져져 떠오르는 높이 (m)
        private Vector3 throwStart;
        private Vector3 throwEnd;
        private float throwDuration;
        private float throwTime;
        public bool IsThrown => throwTime < throwDuration;   // 던져져 날아가는 중인지

        public abstract bool IsWalker { get; }            // 땅을 걷는지
        public abstract bool IsAirborne { get; }       // 지금 떠 있는지
        public virtual bool IsLow => true;             // 대지 공격이 닿는 높이인지
        public bool IsMoving { get; private set; }     // 대상에게 다가가는 중인지
        public Vector3 Facing { get; private set; }    // 바라볼 방향 (높이 없음)

        /// <summary>움직일 몸을 받아 지금 높이에서 시작한다.</summary>
        /// <param name="body">움직일 몸</param>
        protected UnitMover(Transform body)
        {
            this.body = body;
            altitude = body.position.y;
        }

        /// <summary>정해진 높이로 조금씩 오르내린다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public abstract void TickHeight(float deltaTime);

        /// <summary>싸울 준비가 될 때까지 나온다 (땅을 걸으면 바로 싸운다).</summary>
        /// <returns>이미 다 나왔는지</returns>
        public virtual bool Emerge()
        {
            return true;
        }

        /// <summary>그 높이 쪽으로 조금 오르내린 높이를 몸에 적용한다.</summary>
        /// <param name="height">갈 높이</param>
        /// <param name="sway">더할 흔들림 (m)</param>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        protected void Climb(float height, float sway, float deltaTime)
        {
            altitude = Mathf.MoveTowards(altitude, height, CLIMB_SPEED * deltaTime);
            Vector3 position = body.position;
            position.y = altitude + sway;
            body.position = position;
        }

        /// <summary>돌격할 때까지 줄 자리로 가서 상대 쪽을 보고 서게 한다.</summary>
        /// <param name="slot">줄 자리</param>
        /// <param name="front">줄에서 바라볼 방향</param>
        /// <param name="rate">뛰어가는 속도 배율</param>
        public void LineUp(Vector3 slot, Vector3 front, float rate = 1f)
        {
            marchRate = rate;
            lineSlot = slot;
            lineFront = front;
            IsHolding = true;
            IsInLine = false;
        }

        /// <summary>줄 자리까지 빠르게 뛰고, 닿으면 상대 쪽을 본다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <returns>아직 뛰는 중인지</returns>
        public bool March(float deltaTime)
        {
            Vector3 offset = lineSlot - body.position;
            offset.y = 0f;
            IsInLine = offset.magnitude <= STOP_MARGIN;
            Facing = IsInLine ? lineFront : offset;
            body.position += Vector3.ClampMagnitude(offset, MARCH_SPEED * marchRate * deltaTime);
            body.rotation = Quaternion.LookRotation(Facing);
            return !IsInLine;
        }

        /// <summary>줄 서기를 끝내고 싸우러 가게 한다.</summary>
        public void Charge()
        {
            IsHolding = false;
        }

        /// <summary>대상이 공격이 닿는 거리에 있는지 본다 (높이 차이는 세지 않는다).</summary>
        /// <param name="target">때릴 대상</param>
        /// <param name="range">병사의 사거리 (m)</param>
        /// <returns>닿는 거리인지</returns>
        public bool IsInReach(ITargetable target, float range)
        {
            Vector3 offset = target.Position - body.position;
            offset.y = 0f;
            return offset.magnitude <= range;
        }

        /// <summary>때릴 자리까지 곧장 다가가며 대상을 바라본다 (사거리에 들면 바로 멈추고, 벗어날 때만 다시 다가간다).</summary>
        /// <param name="target">때릴 대상</param>
        /// <param name="range">병사의 사거리 (m)</param>
        /// <param name="step">이번 프레임에 움직일 거리 (m)</param>
        /// <returns>다 다가가 때릴 수 있는지</returns>
        public bool MoveTo(ITargetable target, float range, float step)
        {
            Vector3 offset = target.Position - body.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            AimHeight(target, range, distance);
            Facing = offset;
            float stop = range * RIVAL_STOP;
            IsMoving = distance > range;
            if (IsMoving) body.position += offset.normalized * Mathf.Min(step, distance - stop);
            if (Facing.sqrMagnitude > MIN_FACING) body.rotation = Quaternion.LookRotation(Facing);
            return !IsMoving;
        }

        /// <summary>겹친 이웃에게서 조금씩 밀려난다, 서서 때리는 중이면 대상과의 거리는 두고 옆으로만 비킨다.</summary>
        /// <param name="separation">겹치지 않으려면 밀려날 양 (m)</param>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public void Separate(Vector3 separation, float deltaTime)
        {
            if (!IsMoving) separation = Vector3.ProjectOnPlane(separation, Facing.normalized);
            body.position += separation * Mathf.Min(SEPARATE_RATE * deltaTime, MAX_SEPARATE_SHARE);
        }

        /// <summary>대상이 없어 제자리에 멈춘다.</summary>
        public virtual void Stop()
        {
            IsMoving = false;
        }

        /// <summary>정해진 거리만큼 밀려나게 한다, 이미 밀리는 중이면 두지 않는다.</summary>
        /// <param name="offset">밀려날 방향과 거리 (m)</param>
        public void Push(Vector3 offset)
        {
            float distance = offset.magnitude;
            if (IsPushed || distance <= 0f) return;
            float duration = distance * PUSH_TIME;
            knockbackVelocity = offset * (2f / duration);
            knockbackSlowdown = 2f * distance / (duration * duration);   // 빠르게 밀리다가 멈춘다
        }

        /// <summary>밀려나는 중이면 이번 프레임만큼 밀린다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <returns>밀려나는 중인지</returns>
        public bool TickKnockback(float deltaTime)
        {
            if (!IsPushed) return false;
            body.position += knockbackVelocity * deltaTime;
            knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, knockbackSlowdown * deltaTime);
            return true;
        }

        /// <summary>포물선을 그리며 그 자리로 날아가게 한다.</summary>
        /// <param name="landing">내려앉을 자리</param>
        public void Throw(Vector3 landing)
        {
            throwStart = body.position;
            throwEnd = landing;
            throwEnd.y = throwStart.y;
            throwDuration = Vector3.Distance(throwStart, throwEnd) / THROW_SPEED;
            throwTime = 0f;
        }

        /// <summary>날아가는 만큼 옮긴다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        public void TickThrow(float deltaTime)
        {
            throwTime = Mathf.Min(throwDuration, throwTime + deltaTime);
            float progress = throwTime / throwDuration;
            body.position = Vector3.Lerp(throwStart, throwEnd, progress) + Vector3.up * (THROW_HEIGHT * Mathf.Sin(progress * Mathf.PI));
        }

        /// <summary>대상 없이 한쪽으로 걷는다 (도망·홀림).</summary>
        /// <param name="offset">이번에 옮길 만큼</param>
        public void Wander(Vector3 offset)
        {
            IsMoving = true;
            Facing = offset;
            body.position += offset;
        }

        /// <summary>떠 있는 병사면 정해진 시간 동안 땅으로 끌어내린다.</summary>
        /// <param name="seconds">끌어내릴 시간 (초)</param>
        public virtual void PullDown(float seconds)
        {
        }

        /// <summary>때릴 대상에 맞춰 높이를 정한다 (땅을 걸으면 그대로다).</summary>
        /// <param name="target">때릴 대상</param>
        /// <param name="range">공격 거리 (m)</param>
        /// <param name="distance">대상까지 거리 (m)</param>
        protected virtual void AimHeight(ITargetable target, float range, float distance)
        {
        }
    }
}
