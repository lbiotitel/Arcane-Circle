using UnityEngine;

namespace Maps
{
    // 지도의 방을 정면으로 일직선 배치한다: 0번은 출발 구간, 층 n은 n+1번 방
    public class MapWorldLayout : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float roomLength = 14f;   // 방 하나의 앞뒤 길이 (m)
        [SerializeField, Min(0f)] private float standInset = 3.4f;  // 방 시작에서 플레이어가 설 자리까지 (m)
        [SerializeField, Min(0f)] private float signGap = 3f;       // 방 끝 벽에서 표지판까지 (m)

        public float RoomLength => roomLength;
        public Quaternion Facing => transform.rotation;

        /// <summary>방이 시작하는 가운데 바닥 위치를 구한다.</summary>
        /// <param name="room">방 번호 (0 = 출발 구간)</param>
        /// <returns>발 기준 월드 위치</returns>
        public Vector3 GetRoomStart(int room)
        {
            return transform.position + transform.forward * (room * roomLength);
        }

        /// <summary>플레이어가 설 방 입구 위치를 구한다.</summary>
        /// <param name="room">방 번호 (0 = 출발 구간)</param>
        /// <returns>발 기준 월드 위치</returns>
        public Vector3 GetStandPosition(int room)
        {
            return GetRoomStart(room) + transform.forward * standInset;
        }

        /// <summary>다음 방을 고를 표지판 줄의 가운데 위치를 구한다 (방 끝 벽 앞).</summary>
        /// <param name="room">표지판을 세울 방 번호</param>
        /// <returns>발 기준 월드 위치</returns>
        public Vector3 GetSignPosition(int room)
        {
            return GetRoomStart(room + 1) - transform.forward * signGap;
        }
    }
}
