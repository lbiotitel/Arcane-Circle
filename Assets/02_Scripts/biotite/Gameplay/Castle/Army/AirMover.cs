using Combat;
using UnityEngine;

namespace CastleSystem
{
    // 공중군의 이동: 땅 위로 떠올라 흔들리며 날고 근접 병사만 때릴 때 내려오며, 끌어내려지면 잠시 지상군이 된다
    public class AirMover : UnitMover
    {
        private const float FLY_HEIGHT = 1.4f;      // 땅에서 떠오르는 높이 (m)
        private const float FLY_SPREAD = 0.35f;     // 병사마다 다른 높이 폭 (m)
        private const float EMERGE_MARGIN = 0.3f;   // 뜰 높이에서 이만큼 남을 때까지는 위로만 오른다 (m)
        private readonly float flyHeight;           // 이 병사가 떠 있을 높이
        private bool isEmerged;

        private const float BOB_HEIGHT = 0.1f;   // 위아래로 흔들리는 폭 (m)
        private const float BOB_SPEED = 4f;      // 위아래로 흔들리는 빠르기
        private readonly float bobPhase;

        private const float GROUND_DIVE = 0.3f;     // 지상군과 싸우거나 끌어내려졌을 때 떠 있는 높이 (m)
        private const float DIVE_DISTANCE = 3f;     // 대상에 이만큼 다가가면 내려오기 시작한다 (m)
        private const float LOW_HEIGHT = 0.6f;      // 땅에서 이 높이까지는 대지 공격이 닿는다 (m)
        private float diveHeight;                   // 때리려 내려올 높이
        private bool isDiving;

        private float pulledLeft;   // 끌어내려진 남은 시간 (초)
        private readonly float pullHeight;   // 끌어내려졌을 때 떠 있을 높이

        public override bool IsWalker => false;
        public override bool IsAirborne => pulledLeft <= 0f;
        public override bool IsLow => pulledLeft > 0f || altitude <= pullHeight - GROUND_DIVE + LOW_HEIGHT;

        /// <summary>떠 있을 높이와 흔들림을 병사마다 다르게 정해 만든다.</summary>
        /// <param name="body">움직일 몸</param>
        /// <param name="groundHeight">땅 높이</param>
        public AirMover(Transform body, float groundHeight) : base(body)
        {
            pullHeight = groundHeight + GROUND_DIVE;
            flyHeight = groundHeight + FLY_HEIGHT + Random.Range(-FLY_SPREAD, FLY_SPREAD);
            bobPhase = Random.value * Mathf.PI * 2f;
        }

        /// <summary>정한 높이(때릴 때·끌어내려졌을 때는 낮게)까지 움직이며 위아래로 흔들린다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void TickHeight(float deltaTime)
        {
            pulledLeft = Mathf.Max(0f, pulledLeft - deltaTime);
            float height = pulledLeft > 0f ? pullHeight : isDiving ? diveHeight : flyHeight;
            Climb(height, Mathf.Sin(bobPhase + Time.time * BOB_SPEED) * BOB_HEIGHT, deltaTime);
            isEmerged |= altitude >= flyHeight - EMERGE_MARGIN;
        }

        /// <summary>다 떠올랐는지 확인한다 (오르기는 TickHeight가 한다).</summary>
        /// <returns>다 떠올랐는지</returns>
        public override bool Emerge()
        {
            return isEmerged;
        }

        /// <summary>제자리에 멈추고 원래 높이로 돌아간다.</summary>
        public override void Stop()
        {
            base.Stop();
            isDiving = false;
        }

        /// <summary>정해진 시간 동안 땅으로 끌어내려진다 (끝나면 다시 떠오른다).</summary>
        /// <param name="seconds">끌어내릴 시간 (초)</param>
        public override void PullDown(float seconds)
        {
            pulledLeft = Mathf.Max(pulledLeft, seconds);
        }

        /// <summary>근접 병사가 지상군 가까이 가면 내려올 높이를 정한다, 멀리서 쏘는 병사는 내려오지 않는다.</summary>
        /// <param name="target">때릴 대상</param>
        /// <param name="range">공격 거리 (m)</param>
        /// <param name="distance">대상까지 거리 (m)</param>
        protected override void AimHeight(ITargetable target, float range, float distance)
        {
            isDiving = !target.IsAirborne && range <= Unit.MELEE_RANGE && distance <= DIVE_DISTANCE;
            diveHeight = target.Position.y + GROUND_DIVE;
        }
    }
}
