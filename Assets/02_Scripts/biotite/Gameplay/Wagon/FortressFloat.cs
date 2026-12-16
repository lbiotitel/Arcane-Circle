using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 떠다니는 이동 요새: 차체를 천천히 오르내리게 하고, 양옆에 마력 수정을 띄운다
    public class FortressFloat : FortressDrive
    {
        private const float HOVER_HEIGHT = 0.1f;    // 차체가 오르내리는 폭 (m)
        private const float HOVER_SPEED = 1.4f;     // 차체가 오르내리는 빠르기 (라디안/초)

        private const float CRYSTAL_OUT = 0.4f;     // 어깨 바깥 면에서 수정까지 거리 (m)
        private const float CRYSTAL_BOB = 0.12f;    // 수정이 오르내리는 폭 (m)
        private const float CRYSTAL_SPIN = 40f;     // 수정이 도는 속도 (도/초)
        private const float CRYSTAL_DELAY = 1.3f;   // 쌍마다 오르내림이 늦는 정도 (라디안)
        private readonly List<(Transform crystal, Vector3 home, float delay)> crystals = new List<(Transform crystal, Vector3 home, float delay)>();   // 수정과 제자리, 오르내림 시작점

        public override float Lift => Mathf.Sin(Time.time * HOVER_SPEED) * HOVER_HEIGHT;

        /// <summary>어깨 바깥에 수정을 띄운다.</summary>
        /// <param name="shoulder">어깨 가운데</param>
        /// <param name="side">왼쪽 -1, 오른쪽 1</param>
        /// <param name="along">앞뒤 자리 (맨 앞 1, 맨 뒤 -1)</param>
        /// <param name="pair">앞에서부터 쌍 번호</param>
        protected override void AddLimb(Transform shoulder, float side, float along, int pair)
        {
            Vector3 home = shoulder.localPosition + Vector3.right * (side * (FortressData.BoundsOf(Data.ShoulderModel).extents.x + CRYSTAL_OUT));
            home.y -= FortressData.BoundsOf(Data.CrystalModel).center.y;
            crystals.Add((Instantiate(Data.CrystalModel, transform).transform, home, pair * CRYSTAL_DELAY + side));
        }

        /// <summary>수정을 띄워 돌린다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        protected override void Pose(float deltaTime)
        {
            float time = Time.time;
            foreach ((Transform crystal, Vector3 home, float delay) in crystals)
            {
                crystal.localPosition = home + Vector3.up * (Mathf.Sin(time * HOVER_SPEED + delay) * CRYSTAL_BOB);
                crystal.localRotation = Quaternion.Euler(0f, time * CRYSTAL_SPIN + delay * Mathf.Rad2Deg, 0f);
            }
        }
    }
}
