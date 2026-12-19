using Combat;
using UnityEngine;

namespace WagonSystem
{
    // 병사의 이동: 나온 뒤 대상에게 X축으로만 다가가고 넉백에 밀린다 (Z는 나온 자리 그대로), 높이와 목적지는 지상·공중이 정한다
    public abstract class UnitMover
    {
        private const float CLIMB_SPEED = 4f;        // 오르내리는 속도 (m/초)
        protected readonly Transform body;
        protected float altitude;                    // 흔들림을 뺀 지금 높이

        private const float TOWER_DISTANCE = 0.6f;   // 기물을 때릴 때 다가가는 거리 (m)
        private const float HULL_DISTANCE = 0.1f;    // 차체를 때릴 때 벽 바깥 자리에 다가가는 거리 (m)
        private const float TOWER_REACH = 1f;        // 기물·차체를 때릴 수 있는 거리 (m)
        private const float RIVAL_STOP = 0.8f;       // 병사와 싸울 때 멈추는 거리 (사거리 비율)
        private const float STOP_MARGIN = 0.01f;     // 다 다가간 것으로 보는 오차 (m)

        private const float KNOCKBACK_DISTANCE = 1.2f;    // 한 번 밀려나는 거리 (m)
        private const float KNOCKBACK_DURATION = 0.15f;   // 밀려나는 시간 (초)
        private Vector3 knockbackVelocity;                // 지금 밀려나는 속도, 0으로 줄어든다
        private float knockbackSlowdown;                  // 초마다 줄어드는 속도

        public abstract bool Walks { get; }            // 땅을 걷는지
        public abstract bool IsAirborne { get; }       // 지금 떠 있는지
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

        /// <summary>막사나 문에서 나온다.</summary>
        /// <param name="step">이번 프레임에 걸을 거리 (m)</param>
        /// <returns>이미 다 나왔는지</returns>
        public abstract bool Emerge(float step);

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

        /// <summary>때릴 자리까지 X로만 다가가며 대상을 바라본다.</summary>
        /// <param name="target">때릴 대상</param>
        /// <param name="fort">상대 요새, 없으면 null</param>
        /// <param name="range">병사끼리 싸울 때의 사거리 (m)</param>
        /// <param name="step">이번 프레임에 움직일 거리 (m)</param>
        /// <returns>다 다가가 때릴 수 있는지</returns>
        public bool MoveTo(ITargetable target, Wagon fort, float range, float step)
        {
            bool isRival = target is Unit;
            Wagon hull = isRival ? null : HullOf(target, fort);
            Vector3 goal = hull != null ? HullPoint(hull) : target.Position;
            float stop = isRival ? range * RIVAL_STOP : hull != null ? HULL_DISTANCE : TOWER_DISTANCE;
            float reach = isRival ? range : TOWER_REACH;

            Vector3 offset = new Vector3(goal.x - body.position.x, 0f, 0f);
            float distance = offset.magnitude;
            AimHeight(target, goal, distance <= reach * 2f);

            Vector3 toCenter = target.Position - body.position;
            toCenter.y = 0f;
            Facing = hull != null ? toCenter : offset;   // 차체를 때리면 대상 가운데를 본다
            IsMoving = distance > stop + STOP_MARGIN;
            if (IsMoving) body.position += offset.normalized * Mathf.Min(step, distance - stop);
            if (Facing.sqrMagnitude > 0.001f) body.rotation = Quaternion.LookRotation(Facing);
            return !IsMoving && distance <= reach;
        }

        /// <summary>대상이 없어 제자리에 멈춘다.</summary>
        public virtual void Stop()
        {
            IsMoving = false;
        }

        /// <summary>밀려나기 시작한다 (밀리는 중이면 무시한다).</summary>
        /// <param name="direction">밀릴 방향 (길이 1)</param>
        /// <param name="resist">넉백 저항 (0~1), 그만큼 덜 밀린다</param>
        public void Knockback(Vector3 direction, float resist)
        {
            if (knockbackVelocity != Vector3.zero) return;
            float speed = 2f * KNOCKBACK_DISTANCE * (1f - Mathf.Clamp01(resist)) / KNOCKBACK_DURATION;
            knockbackVelocity = direction * speed;
            knockbackSlowdown = speed / KNOCKBACK_DURATION;   // 저항이 있어도 밀리는 시간은 같다
        }

        /// <summary>밀려나는 중이면 이번 프레임만큼 밀린다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <returns>밀려나는 중인지</returns>
        public bool TickKnockback(float deltaTime)
        {
            if (knockbackVelocity == Vector3.zero) return false;
            body.position += knockbackVelocity * deltaTime;
            knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, knockbackSlowdown * deltaTime);
            return true;
        }

        /// <summary>떠 있는 병사면 정해진 시간 동안 땅으로 끌어내린다.</summary>
        /// <param name="seconds">끌어내릴 시간 (초)</param>
        /// <param name="fort">땅 높이를 잴 상대 요새, 없으면 null</param>
        public virtual void PullDown(float seconds, Wagon fort)
        {
        }

        /// <summary>대상 대신 차체 벽으로 가야 하면 그 요새를 준다.</summary>
        /// <param name="target">때릴 기물이나 요새</param>
        /// <param name="fort">상대 요새, 없으면 null</param>
        /// <returns>벽으로 갈 요새, 대상에게 바로 가면 null</returns>
        protected abstract Wagon HullOf(ITargetable target, Wagon fort);

        /// <summary>요새를 때리러 갈 자리를 구한다.</summary>
        /// <param name="hull">때릴 요새</param>
        /// <returns>벽 바깥 자리</returns>
        protected abstract Vector3 HullPoint(Wagon hull);

        /// <summary>때릴 대상에 맞춰 높이를 정한다 (땅을 걸으면 그대로다).</summary>
        /// <param name="target">때릴 대상</param>
        /// <param name="goal">다가갈 자리</param>
        /// <param name="isNear">때릴 자리에 거의 다 왔는지</param>
        protected virtual void AimHeight(ITargetable target, Vector3 goal, bool isNear)
        {
        }
    }
}
