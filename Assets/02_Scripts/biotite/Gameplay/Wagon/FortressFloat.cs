using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 떠다니는 이동 요새: 차체를 천천히 오르내리게 하고, 양옆에 마력 수정을 띄우며 땅에 도는 마법진을 비춘다
    public class FortressFloat : FortressDrive
    {
        private const float HOVER_HEIGHT = 0.1f;    // 차체가 오르내리는 폭 (m)
        private const float HOVER_SPEED = 1.4f;     // 차체가 오르내리는 빠르기 (라디안/초)

        private const float CRYSTAL_OUT = 0.4f;     // 어깨 바깥 면에서 수정까지 거리 (m)
        private const float CRYSTAL_BOB = 0.12f;    // 수정이 오르내리는 폭 (m)
        private const float CRYSTAL_SPIN = 40f;     // 수정이 도는 속도 (도/초)
        private const float CRYSTAL_DELAY = 1.3f;   // 쌍마다 오르내림이 늦는 정도 (라디안)
        private readonly List<(Transform crystal, Vector3 home, float delay)> crystals = new List<(Transform crystal, Vector3 home, float delay)>();   // 수정과 제자리, 오르내림 시작점

        private const float CIRCLE_SCALE = 1.6f;    // 바닥 긴 변에 곱하는 마법진 지름 배율
        private const float CIRCLE_SPIN = 12f;      // 마법진이 도는 속도 (도/초)
        private const float CIRCLE_HEIGHT = 0.02f;  // 마법진을 땅에서 띄우는 높이 (m)
        private Transform circle;

        public override float Lift => Mathf.Sin(Time.time * HOVER_SPEED) * HOVER_HEIGHT;

        /// <summary>어깨 바깥에 수정을 띄우고, 처음 부를 때 땅에 마법진을 깐다.</summary>
        /// <param name="shoulder">어깨 가운데</param>
        /// <param name="side">왼쪽 -1, 오른쪽 1</param>
        /// <param name="along">앞뒤 자리 (맨 앞 1, 맨 뒤 -1)</param>
        /// <param name="pair">앞에서부터 쌍 번호</param>
        protected override void AddLimb(Transform shoulder, float side, float along, int pair)
        {
            Vector3 home = shoulder.localPosition + Vector3.right * (side * (FortressData.BoundsOf(Data.ShoulderModel).extents.x + CRYSTAL_OUT));
            home.y -= FortressData.BoundsOf(Data.CrystalModel).center.y;
            crystals.Add((Instantiate(Data.CrystalModel, transform).transform, home, pair * CRYSTAL_DELAY + side));
            if (circle != null) return;
            circle = Instantiate(Data.CircleModel, transform).transform;
            float size = Mathf.Max(Deck.width, Deck.height) * CIRCLE_SCALE / FortressData.BoundsOf(Data.CircleModel).size.x;
            circle.localScale = new Vector3(size, 1f, size);
        }

        /// <summary>수정을 띄워 돌리고 마법진을 땅에 붙인 채 돌린다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        protected override void Pose(float deltaTime)
        {
            float time = Time.time;
            foreach ((Transform crystal, Vector3 home, float delay) in crystals)
            {
                crystal.localPosition = home + Vector3.up * (Mathf.Sin(time * HOVER_SPEED + delay) * CRYSTAL_BOB);
                crystal.localRotation = Quaternion.Euler(0f, time * CRYSTAL_SPIN + delay * Mathf.Rad2Deg, 0f);
            }
            circle.SetPositionAndRotation(Wagon.TransformPoint(new Vector3(Deck.center.x, CIRCLE_HEIGHT, Deck.center.y)), Wagon.rotation * Quaternion.Euler(0f, time * CIRCLE_SPIN, 0f));
        }
    }
}
