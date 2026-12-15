using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 이동 요새의 큰 바퀴: 어깨 바깥에 바퀴를 달고 땅에 붙인 채 간 거리만큼 굴린다
    public class FortressWheels : FortressDrive
    {
        private readonly List<(Transform wheel, float side, Vector3 home)> wheels = new List<(Transform wheel, float side, Vector3 home)>();   // 바퀴와 좌우, 축 자리 (마차 로컬)

        /// <summary>어깨 바깥 면에 바퀴를 달고 땅에 닿는 높이를 잡는다.</summary>
        /// <param name="shoulder">어깨 가운데</param>
        /// <param name="side">왼쪽 -1, 오른쪽 1</param>
        /// <param name="along">앞뒤 자리 (맨 앞 1, 맨 뒤 -1)</param>
        /// <param name="pair">앞에서부터 쌍 번호</param>
        protected override void AddLimb(Transform shoulder, float side, float along, int pair)
        {
            Vector3 home = shoulder.localPosition + Vector3.right * (side * FortressData.BoundsOf(Data.ShoulderModel).extents.x);
            home.y = FortressData.BoundsOf(Data.WheelModel).extents.x;
            wheels.Add((Instantiate(Data.WheelModel, transform).transform, side, home));
        }

        /// <summary>차체가 튀어도 바퀴는 땅에 두고, 간 거리만큼 돌린다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        protected override void Pose(float deltaTime)
        {
            foreach ((Transform wheel, float side, Vector3 home) in wheels)
            {
                float angle = Mathf.Repeat(Traveled / home.y * Mathf.Rad2Deg, 360f);
                wheel.SetPositionAndRotation(Wagon.TransformPoint(home), Wagon.rotation * Quaternion.Euler(angle, 0f, 0f) * Quaternion.Euler(0f, 0f, -90f * side));
            }
        }
    }
}
