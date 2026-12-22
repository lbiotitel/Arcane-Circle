using Combat;
using UnityEngine;

namespace WagonSystem
{
    // 지상군의 이동: 문을 나와 땅을 걸어 요새 옆면으로 간다
    public class GroundMover : UnitMover
    {
        private readonly float groundHeight;
        private readonly Vector3 exit;   // 문을 나와 처음 설 자리
        private bool isEmerged;
        private float sideX;             // 때릴 때 다가갈 상대 요새 옆면의 X

        public override bool IsWalker => true;
        public override bool IsAirborne => false;

        /// <summary>땅 높이와 문을 나와 설 자리, 상대 요새 옆면을 받아 만든다.</summary>
        /// <param name="body">움직일 몸</param>
        /// <param name="groundHeight">땅 높이</param>
        /// <param name="exit">문을 나와 처음 설 자리</param>
        /// <param name="sideX">상대 요새 옆면의 X</param>
        public GroundMover(Transform body, float groundHeight, Vector3 exit, float sideX) : base(body)
        {
            this.groundHeight = groundHeight;
            this.exit = exit;
            this.sideX = sideX;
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
            if (isEmerged) return true;
            Vector3 offset = exit - body.position;
            offset.y = 0f;
            isEmerged = offset.magnitude <= step;
            body.position += Vector3.ClampMagnitude(offset, step);
            return false;
        }

        /// <summary>걸어갈 상대 요새 옆면을 바꾼다.</summary>
        /// <param name="x">상대 요새 옆면의 X</param>
        public override void SetSide(float x)
        {
            sideX = x;
        }

        /// <summary>병사가 아니면 기물을 노려도 요새 옆면으로 간다.</summary>
        /// <param name="target">때릴 대상</param>
        /// <returns>다가갈 X</returns>
        protected override float GoalX(ITargetable target)
        {
            return target is Unit ? base.GoalX(target) : sideX;
        }
    }
}
