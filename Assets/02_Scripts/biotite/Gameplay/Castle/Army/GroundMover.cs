using UnityEngine;

namespace CastleSystem
{
    // 지상군의 이동: 땅 높이를 지키며 걷는다
    public class GroundMover : UnitMover
    {
        private readonly float groundHeight;

        public override bool IsWalker => true;
        public override bool IsAirborne => false;

        /// <summary>땅 높이를 받아 만든다.</summary>
        /// <param name="body">움직일 몸</param>
        /// <param name="groundHeight">땅 높이</param>
        public GroundMover(Transform body, float groundHeight) : base(body)
        {
            this.groundHeight = groundHeight;
        }

        /// <summary>땅으로 내려온다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void TickHeight(float deltaTime)
        {
            Climb(groundHeight, 0f, deltaTime);
        }
    }
}
