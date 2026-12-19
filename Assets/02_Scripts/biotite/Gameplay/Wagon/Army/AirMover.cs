using Combat;
using UnityEngine;

namespace WagonSystem
{
    // 공중군의 이동: 막사 위로 떠올라 흔들리며 날고 때릴 때 내려오며, 끌어내려지면 잠시 지상군이 된다
    public class AirMover : UnitMover
    {
        private const float FLY_HEIGHT = 1.4f;      // 막사 바닥에서 떠오르는 높이 (m)
        private const float FLY_SPREAD = 0.35f;     // 병사마다 다른 높이 폭 (m)
        private const float EMERGE_MARGIN = 0.3f;   // 뜰 높이에서 이만큼 남을 때까지는 위로만 오른다 (m)
        private readonly float flyHeight;           // 이 병사가 떠 있을 높이
        private bool emerged;

        private const float BOB_HEIGHT = 0.1f;   // 위아래로 흔들리는 폭 (m)
        private const float BOB_SPEED = 4f;      // 위아래로 흔들리는 빠르기
        private readonly float bobPhase;

        private const float GROUND_DIVE = 0.3f;     // 지상군과 싸우거나 끌어내려졌을 때 떠 있는 높이 (m)
        private const float TOWER_HEIGHT = 0.45f;   // 기물을 때릴 때 노리는 지점 위로 떠 있는 높이 (m)
        private float diveHeight;                   // 때리려 내려올 높이
        private bool diving;

        private float pulledLeft;   // 끌어내려진 남은 시간 (초)
        private float pullHeight;   // 끌어내려졌을 때 떠 있을 높이

        public override bool Walks => false;
        public override bool IsAirborne => pulledLeft <= 0f;

        /// <summary>떠 있을 높이와 흔들림을 병사마다 다르게 정해 만든다.</summary>
        /// <param name="body">움직일 몸</param>
        public AirMover(Transform body) : base(body)
        {
            flyHeight = altitude + FLY_HEIGHT + Random.Range(-FLY_SPREAD, FLY_SPREAD);
            bobPhase = Random.value * Mathf.PI * 2f;
        }

        /// <summary>정한 높이(때릴 때·끌어내려졌을 때는 낮게)까지 움직이며 위아래로 흔들린다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void TickHeight(float deltaTime)
        {
            pulledLeft = Mathf.Max(0f, pulledLeft - deltaTime);
            float height = pulledLeft > 0f ? pullHeight : diving ? diveHeight : flyHeight;
            Climb(height, Mathf.Sin(bobPhase + Time.time * BOB_SPEED) * BOB_HEIGHT, deltaTime);
            emerged |= altitude >= flyHeight - EMERGE_MARGIN;
        }

        /// <summary>다 떠올랐는지 확인한다 (오르기는 TickHeight가 한다).</summary>
        /// <param name="step">쓰지 않는다</param>
        /// <returns>다 떠올랐는지</returns>
        public override bool Emerge(float step)
        {
            return emerged;
        }

        /// <summary>제자리에 멈추고 원래 높이로 돌아간다.</summary>
        public override void Stop()
        {
            base.Stop();
            diving = false;
        }

        /// <summary>정해진 시간 동안 땅으로 끌어내려진다 (끝나면 다시 떠오른다).</summary>
        /// <param name="seconds">끌어내릴 시간 (초)</param>
        /// <param name="fort">땅 높이를 잴 상대 요새, 없으면 null</param>
        public override void PullDown(float seconds, Wagon fort)
        {
            pullHeight = fort != null ? fort.Position.y + GROUND_DIVE : altitude;
            pulledLeft = Mathf.Max(pulledLeft, seconds);
        }

        /// <summary>차체를 직접 때릴 때만 벽으로 간다.</summary>
        /// <param name="target">때릴 기물이나 요새</param>
        /// <param name="fort">상대 요새, 없으면 null</param>
        /// <returns>벽으로 갈 요새, 기물이면 null</returns>
        protected override Wagon HullOf(ITargetable target, Wagon fort)
        {
            return target as Wagon;
        }

        /// <summary>가까운 차체 벽 바깥 자리를 구한다.</summary>
        /// <param name="hull">때릴 요새</param>
        /// <returns>벽 바깥 자리</returns>
        protected override Vector3 HullPoint(Wagon hull)
        {
            return hull.GetHullPoint(body.position);
        }

        /// <summary>지상군이나 가까워진 기물·차체를 때릴 때 내려올 높이를 정한다.</summary>
        /// <param name="target">때릴 대상</param>
        /// <param name="goal">다가갈 자리</param>
        /// <param name="isNear">때릴 자리에 거의 다 왔는지</param>
        protected override void AimHeight(ITargetable target, Vector3 goal, bool isNear)
        {
            if (target is Unit rival)
            {
                diving = !rival.IsAirborne;
                diveHeight = rival.Position.y + GROUND_DIVE;
                return;
            }
            diving = isNear;
            diveHeight = (target is Wagon ? goal.y : target.TargetPoint.position.y) + TOWER_HEIGHT;
        }
    }
}
