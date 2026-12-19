using Combat;
using UnityEngine;

namespace WagonSystem
{
    // 지상군의 이동: 문을 나와 땅을 걸어 요새 옆면으로 간다
    public class GroundMover : UnitMover
    {
        private readonly float groundHeight;
        private readonly Vector3 exit;   // 문을 나와 처음 설 자리
        private bool emerged;

        public override bool Walks => true;
        public override bool IsAirborne => false;

        /// <summary>땅 높이와 문을 나와 설 자리를 받아 만든다.</summary>
        /// <param name="body">움직일 몸</param>
        /// <param name="groundHeight">땅 높이</param>
        /// <param name="exit">문을 나와 처음 설 자리</param>
        public GroundMover(Transform body, float groundHeight, Vector3 exit) : base(body)
        {
            this.groundHeight = groundHeight;
            this.exit = exit;
        }

        /// <summary>땅으로 내려온다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void TickHeight(float deltaTime)
        {
            Climb(groundHeight, 0f, deltaTime);
        }

        /// <summary>문을 나와 처음 설 자리까지 걷는다.</summary>
        /// <param name="step">이번 프레임에 걸을 거리 (m)</param>
        /// <returns>이미 다 나왔는지</returns>
        public override bool Emerge(float step)
        {
            if (emerged) return true;
            Vector3 offset = exit - body.position;
            offset.y = 0f;
            emerged = offset.magnitude <= step;
            body.position += Vector3.ClampMagnitude(offset, step);
            return false;
        }

        /// <summary>기물을 노려도 요새 옆면으로 간다.</summary>
        /// <param name="target">때릴 기물이나 요새</param>
        /// <param name="fort">상대 요새, 없으면 null</param>
        /// <returns>벽으로 갈 요새, 없으면 null</returns>
        protected override Wagon HullOf(ITargetable target, Wagon fort)
        {
            return target is Wagon hull ? hull : fort;
        }

        /// <summary>땅에서 가까운 요새 옆면을 구한다.</summary>
        /// <param name="hull">때릴 요새</param>
        /// <returns>땅 위의 자리</returns>
        protected override Vector3 HullPoint(Wagon hull)
        {
            return hull.GetGroundPoint(body.position);
        }
    }
}
