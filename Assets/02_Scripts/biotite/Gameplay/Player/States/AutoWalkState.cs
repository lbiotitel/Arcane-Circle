using StateMachineSystem;
using UnityEngine;

namespace PlayerStates
{
    // 입력 없이 목표 지점까지 천천히 출발해 천천히 멈추며 걷고(머리 흔들림), 도착하면 정해진 정면으로 돌아선 뒤 플레이어에 알리는 상태
    public class AutoWalkState : State
    {
        private const float ARRIVE_DISTANCE = 0.2f;   // 이 거리 안이면 도착 (m)
        private const float TURN_SPEED = 360f;        // 몸을 돌리는 속도 (도/초)
        private const float FACE_ANGLE = 1f;          // 정면과 이 각도 안이면 다 돌았다고 본다 (도)

        private const float EASE_PORTION = 0.3f;      // 출발·도착 쪽에서 속도를 줄이는 구간 (전체 거리 비율)
        private const float MIN_SPEED_SCALE = 0.25f;  // 가속·감속 구간의 최저 속도 배율

        private readonly Player player;

        private Vector3 target;
        private Quaternion facing;   // 도착 후 바라볼 방향
        private float totalDistance; // 출발할 때 목표까지 거리 (m)

        /// <summary>걸어갈 플레이어를 받아 만든다.</summary>
        /// <param name="player">걸어갈 플레이어</param>
        public AutoWalkState(Player player)
        {
            this.player = player;
        }

        /// <summary>걸어갈 지점과 도착 후 바라볼 방향을 정하고 지금 위치에서 거리를 잰다.</summary>
        /// <param name="target">목표 월드 위치 (발 기준)</param>
        /// <param name="facing">도착 후 바라볼 방향</param>
        public void SetTarget(Vector3 target, Quaternion facing)
        {
            this.target = target;
            this.facing = facing;
            totalDistance = Mathf.Max(FlatOffset().magnitude, ARRIVE_DISTANCE);
        }

        /// <summary>나갈 때 머리 흔들림을 원래대로 되돌린다.</summary>
        public override void Exit()
        {
            player.PlayerCamera.SetBob(0f, 0f);
        }

        /// <summary>목표까지 가속·감속하며 걷고 머리를 흔든다. 도착하면 흔들림을 멈추고 정면으로 돌아선 뒤 걷기를 끝낸다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            Transform body = player.transform;
            Vector3 offset = FlatOffset();
            float remaining = offset.magnitude;
            player.PlayerCamera.LevelPitch(deltaTime);
            if (remaining > ARRIVE_DISTANCE)
            {
                float walked = totalDistance - remaining;
                float ease = Mathf.SmoothStep(0f, 1f, Mathf.Min(walked, remaining) / (totalDistance * EASE_PORTION));
                Vector3 direction = offset / remaining;
                body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(direction), TURN_SPEED * deltaTime);
                player.MoveWorld(direction, Mathf.Max(MIN_SPEED_SCALE, ease));
                player.PlayerCamera.SetBob(ease, walked);
                return;
            }
            player.PlayerCamera.SetBob(0f, 0f);
            body.rotation = Quaternion.RotateTowards(body.rotation, facing, TURN_SPEED * deltaTime);
            if (Quaternion.Angle(body.rotation, facing) <= FACE_ANGLE) player.FinishWalk();
        }

        /// <summary>플레이어에서 목표까지의 수평 거리 벡터를 구한다.</summary>
        /// <returns>높이를 뺀 목표 방향 벡터</returns>
        private Vector3 FlatOffset()
        {
            Vector3 offset = target - player.transform.position;
            offset.y = 0f;
            return offset;
        }
    }
}
