using UnityEngine;

namespace CastleSystem
{
    // 두 성 사이의 좁은 길: 병사는 이 폭 안에 서고 좌우로만 싸운다
    public static class BattleLane
    {
        public const float HALF_WIDTH = 1.5f;   // 길 가운데에서 끝까지 (m)

        /// <summary>길 밖의 자리를 길 안으로 옮긴다.</summary>
        /// <param name="position">확인할 자리</param>
        /// <param name="center">길 가운데의 z</param>
        /// <returns>길 안의 자리</returns>
        public static Vector3 Clamp(Vector3 position, float center)
        {
            position.z = Mathf.Clamp(position.z, center - HALF_WIDTH, center + HALF_WIDTH);
            return position;
        }
    }
}
