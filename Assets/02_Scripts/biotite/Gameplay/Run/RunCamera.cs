using UnityEngine;

namespace RunSystem
{
    // 마차를 보는 고정 카메라, 달릴 때는 뒤 위에서, 준비 중에는 조립 격자 가운데를 거의 위에서 내려다보며, 대결 중에는 두 마차를 함께 담고, 시점 사이를 부드럽게 옮긴다
    public class RunCamera : MonoBehaviour
    {
        [SerializeField] private float runPitch = 32f;   // 달릴 때 내려다보는 각도 (도)

        [SerializeField, Range(30f, 90f)] private float prepPitch = 75f;   // 준비 중 내려다보는 각도 (도, 90이면 바로 위)
        [SerializeField, Min(1f)] private float prepMargin = 1.15f;   // 준비 중 격자 위아래에 남길 여유 배율
        private Vector3 prepCenter;   // 조립 격자 가운데 (월드)
        private Vector2 prepSize;     // 담을 격자 가로·세로 (m)
        private float prepShift;      // 준비 시점을 옆으로 옮긴 거리 (m), 적 마차를 볼 때 쓴다
        private Camera view;

        [SerializeField, Range(20f, 90f)] private float duelPitch = 42f;   // 대결 중 내려다보는 각도 (도)
        [SerializeField, Min(1f)] private float duelMargin = 1.2f;         // 두 마차 둘레에 남길 여유 배율
        private Vector3 duelCenter;   // 두 마차 가운데 (월드)
        private float duelWidth;      // 두 마차를 감싸는 폭 (m)
        private bool duelView;

        [SerializeField, Min(0.1f)] private float followSpeed = 4f;   // 시점을 따라가는 빠르기
        private float reach;
        private float deckTop;
        private bool prepView;

        /// <summary>카메라를 찾아 둔다.</summary>
        private void Awake()
        {
            view = GetComponent<Camera>();
        }

        /// <summary>준비 중 내려다볼 조립 격자의 가운데와 크기를 정한다.</summary>
        /// <param name="center">격자 가운데 (월드)</param>
        /// <param name="size">담을 격자 가로·세로 (m)</param>
        public void FramePrep(Vector3 center, Vector2 size)
        {
            prepCenter = center;
            prepSize = size;
        }

        /// <summary>마차 크기를 받아 달릴 때 시점이 물러날 거리를 정한다.</summary>
        /// <param name="wagonReach">마부 자리에서 바닥 끝까지 가장 먼 거리 (m)</param>
        /// <param name="wagonDeckTop">바닥 윗면 높이 (m)</param>
        public void Frame(float wagonReach, float wagonDeckTop)
        {
            reach = wagonReach;
            deckTop = wagonDeckTop;
        }

        /// <summary>준비 시점과 달리기 시점을 바꾼다.</summary>
        /// <param name="on">준비 시점인지</param>
        public void SetPrepView(bool on)
        {
            prepView = on;
        }

        /// <summary>준비 시점을 옆으로 옮긴다.</summary>
        /// <param name="shift">오른쪽으로 옮길 거리 (m), 음수면 왼쪽</param>
        public void SetPrepShift(float shift)
        {
            prepShift = shift;
        }

        /// <summary>두 마차가 모두 들어오는 대결 시점으로 바꾼다.</summary>
        /// <param name="center">두 마차 가운데 (월드)</param>
        /// <param name="width">두 마차를 감싸는 폭 (m)</param>
        public void SetDuelView(Vector3 center, float width)
        {
            duelCenter = center;
            duelWidth = width;
            duelView = true;
        }

        /// <summary>대결 시점을 끝내고 달리기 시점으로 돌린다.</summary>
        public void SetRunView()
        {
            duelView = false;
        }

        /// <summary>고른 시점으로 위치·각도를 부드럽게 옮긴다 (시간 배율과 무관).</summary>
        private void LateUpdate()
        {
            Vector3 position;
            Quaternion rotation;
            if (prepView)
            {
                rotation = Quaternion.Euler(prepPitch, 0f, 0f);
                position = prepCenter + Vector3.right * prepShift - rotation * Vector3.forward * FitDistance(prepSize * prepMargin);
            }
            else if (duelView)
            {
                rotation = Quaternion.Euler(duelPitch, 0f, 0f);
                position = duelCenter - rotation * Vector3.forward * FitDistance(new Vector2(duelWidth, 0f)) * duelMargin;
            }
            else
            {
                rotation = Quaternion.Euler(runPitch, 0f, 0f);
                position = new Vector3(0f, 2.2f + deckTop + reach, -(2.6f + deckTop + reach * 1.3f));
            }
            float step = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, position, step), Quaternion.Slerp(transform.rotation, rotation, step));
        }

        /// <summary>지금 화면 비율에서 그 크기가 모두 들어오는 거리를 구한다.</summary>
        /// <param name="size">가로·세로 (m)</param>
        /// <returns>가운데에서 카메라까지 거리 (m)</returns>
        private float FitDistance(Vector2 size)
        {
            float halfVertical = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfHorizontal = halfVertical * view.aspect;
            return Mathf.Max(size.y * 0.5f / halfVertical, size.x * 0.5f / halfHorizontal);
        }
    }
}
