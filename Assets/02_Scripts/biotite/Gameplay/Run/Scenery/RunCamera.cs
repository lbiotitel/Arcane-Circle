using UnityEngine;
using UnityEngine.Serialization;

namespace RunSystem
{
    // 성을 내려다보는 직교 카메라, 준비 중에는 우리 성을 바로 위에서, 대결 중에는 비스듬히 우리 성을 왼쪽 아래·적 성을 오른쪽 위에 담고 시점 사이를 부드럽게 돌며 옮긴다
    public class RunCamera : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float distance = 45f;   // 보는 곳에서 물러나는 거리, 직교라 크기는 바뀌지 않는다 (m)
        [SerializeField, Min(0.1f)] private float followSpeed = 4f;   // 시점을 따라가는 빠르기

        [SerializeField, Range(1f, 90f)] private float prepPitch = 90f;   // 준비 중 내려다보는 각도 (도), 90이면 바로 위
        [SerializeField] private float prepYaw;   // 준비 중 도는 각도 (도)
        [SerializeField] private Vector3 prepCenter = new Vector3(1.76f, 0f, -0.49f);   // 준비 중 보는 곳 (월드)
        [SerializeField, Min(0.1f)] private float prepSize = 4.42f;   // 준비 중 화면 세로 절반 (m)

        [FormerlySerializedAs("pitch")]
        [SerializeField, Range(1f, 90f)] private float duelPitch = 30f;   // 대결 중 내려다보는 각도 (도)
        [SerializeField] private float duelYaw = 45f;   // 대결 중 도는 각도 (도)
        [SerializeField, Min(1f)] private float duelMargin = 1.25f;   // 대결 중 두 성 둘레에 남길 여유 배율

        private Camera view;
        private Vector3 targetCenter;   // 옮겨 갈 시점: 보는 곳 (월드)
        private float targetPitch;      // 내려다보는 각도 (도)
        private float targetYaw;        // 도는 각도 (도)
        private float targetSize;       // 화면 세로 절반 (m)
        private Vector3 center;         // 지금 시점
        private float pitch;
        private float yaw;

        /// <summary>카메라를 찾고 준비 시점에서 시작한다.</summary>
        private void Awake()
        {
            view = GetComponent<Camera>();
            SetPrepView();
            Move(1f);
        }

        /// <summary>우리 성을 바로 위에서 크게 보는 준비 시점으로 바꾼다.</summary>
        public void SetPrepView()
        {
            targetCenter = prepCenter;
            targetPitch = prepPitch;
            targetYaw = prepYaw;
            targetSize = prepSize;
        }

        /// <summary>두 성이 대각선으로 모두 들어오는 대결 시점으로 바꾼다.</summary>
        /// <param name="duelCenter">두 성 가운데 (월드)</param>
        /// <param name="width">두 성을 감싸는 폭 (m)</param>
        public void SetDuelView(Vector3 duelCenter, float width)
        {
            targetCenter = duelCenter;
            targetPitch = duelPitch;
            targetYaw = duelYaw;
            float shownWidth = width * Mathf.Cos(duelYaw * Mathf.Deg2Rad);   // 비스듬히 보아 화면에서 줄어든 폭
            targetSize = shownWidth * 0.5f / view.aspect * duelMargin;
        }

        /// <summary>고른 시점으로 부드럽게 옮긴다 (시간 배율과 무관).</summary>
        private void LateUpdate()
        {
            Move(1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime));
        }

        /// <summary>고른 시점 쪽으로 보는 곳·각도·크기를 옮기고, 보는 곳을 가운데 둔 채 돈다.</summary>
        /// <param name="step">옮길 비율 (0~1)</param>
        private void Move(float step)
        {
            center = Vector3.Lerp(center, targetCenter, step);
            pitch = Mathf.Lerp(pitch, targetPitch, step);
            yaw = Mathf.Lerp(yaw, targetYaw, step);
            view.orthographicSize = Mathf.Lerp(view.orthographicSize, targetSize, step);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(center - rotation * Vector3.forward * distance, rotation);
        }
    }
}
