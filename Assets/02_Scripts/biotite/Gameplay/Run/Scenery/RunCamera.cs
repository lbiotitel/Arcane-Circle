using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace RunSystem
{
    // 성을 내려다보는 직교 카메라, 준비 중에는 우리 성을 바로 위에서, 대결 중에는 정면 조금 위에서 우리 성을 왼쪽·적 성을 오른쪽에 담고 휠로 커서가 가리키는 곳을 확대·축소, A/D로 좌우 이동한다
    public class RunCamera : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float distance = 45f;   // 보는 곳에서 물러나는 거리, 직교라 크기는 바뀌지 않는다 (m)
        [SerializeField, Min(0.1f)] private float followSpeed = 4f;   // 시점을 따라가는 빠르기

        [SerializeField, Range(1f, 90f)] private float prepPitch = 90f;   // 준비 중 내려다보는 각도 (도), 90이면 바로 위
        [SerializeField] private float prepYaw;   // 준비 중 도는 각도 (도)
        [SerializeField] private Vector3 prepCenter = new Vector3(1.76f, 0f, -0.49f);   // 준비 중 보는 곳 (월드)
        [SerializeField, Min(0.1f)] private float prepSize = 4.42f;   // 준비 중 화면 세로 절반 (m)

        [FormerlySerializedAs("pitch")]
        [SerializeField, Range(1f, 90f)] private float duelPitch = 40f;   // 대결 중 내려다보는 각도 (도)
        [SerializeField] private float duelYaw;   // 대결 중 도는 각도 (도), 0이면 정면
        [SerializeField, Min(1f)] private float duelMargin = 1.25f;   // 대결 중 두 성 둘레에 남길 여유 배율

        [SerializeField, Min(1.01f)] private float zoomStep = 1.15f;   // 휠 한 칸에 확대·축소하는 배율
        [SerializeField, Min(1f)] private float maxZoom = 3f;          // 전체 시점에서 가장 크게 확대하는 배율
        [SerializeField, Min(0.1f)] private float panSpeed = 1.5f;     // 1초에 옮기는 거리 (화면 세로 절반의 배수)
        private bool isDuel;          // 대결 시점이라 조작을 받는지
        private Vector3 duelCenter;   // 전체 시점에서 보는 곳 (월드)
        private float duelSize;       // 전체 시점의 화면 세로 절반 (m), 가장 축소한 크기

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

        /// <summary>성을 바로 위에서 크게 보는 준비 시점으로 바꾼다.</summary>
        /// <param name="offset">우리 성에서 볼 성까지의 거리, 비우면 우리 성을 본다</param>
        public void SetPrepView(Vector3 offset = default)
        {
            isDuel = false;
            targetCenter = prepCenter + offset;
            targetPitch = prepPitch;
            targetYaw = prepYaw;
            targetSize = prepSize;
        }

        /// <summary>두 성이 좌우로 모두 들어오는 대결 시점으로 바꾸고 조작을 받는다.</summary>
        /// <param name="middle">두 성 가운데 (월드)</param>
        /// <param name="width">두 성을 감싸는 폭 (m)</param>
        public void SetDuelView(Vector3 middle, float width)
        {
            isDuel = true;
            duelCenter = middle;
            targetCenter = middle;
            targetPitch = duelPitch;
            targetYaw = duelYaw;
            float shownWidth = width * Mathf.Cos(duelYaw * Mathf.Deg2Rad);   // 비스듬히 보아 화면에서 줄어든 폭
            duelSize = shownWidth * 0.5f / view.aspect * duelMargin;
            targetSize = duelSize;
        }

        /// <summary>대결 중 창이 닫혀 있으면 조작을 받고, 고른 시점으로 부드럽게 옮긴다 (시간 배율과 무관).</summary>
        private void LateUpdate()
        {
            if (isDuel && !Managers.UI.IsOpen)
            {
                Zoom();
                Pan();
            }
            Move(1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime));
        }

        /// <summary>휠을 올리면 커서가 가리키는 곳을 확대하고 내리면 전체 시점까지 축소한다 (커서가 UI 위면 무시).</summary>
        private void Zoom()
        {
            Mouse mouse = Mouse.current;
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (wheel == 0f || EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            ZoomAt(FindGround(mouse.position.ReadValue()), wheel > 0f ? 1f / zoomStep : zoomStep);
        }

        /// <summary>그 땅이 화면에서 같은 자리에 머물게 크기와 보는 곳을 함께 바꾼다.</summary>
        /// <param name="ground">머물 땅 (월드)</param>
        /// <param name="factor">화면 크기에 곱할 배율</param>
        private void ZoomAt(Vector3 ground, float factor)
        {
            targetSize = Mathf.Clamp(targetSize * factor, duelSize / maxZoom, duelSize);
            targetCenter = ground - (ground - center) * (targetSize / view.orthographicSize);
            ClampCenter();
        }

        /// <summary>화면의 한 점이 가리키는 땅을 찾는다.</summary>
        /// <param name="screenPoint">화면 자리 (픽셀)</param>
        /// <returns>땅의 자리 (월드), 땅과 만나지 않으면 지금 보는 곳</returns>
        private Vector3 FindGround(Vector2 screenPoint)
        {
            Ray ray = view.ScreenPointToRay(screenPoint);
            return new Plane(Vector3.up, center).Raycast(ray, out float hitDistance) ? ray.GetPoint(hitDistance) : center;
        }

        /// <summary>A·D로 좌우로 옮기되 전체 시점의 끝을 넘지 않는다.</summary>
        private void Pan()
        {
            Keyboard keyboard = Keyboard.current;
            float input = 0f;
            if (keyboard != null && keyboard.aKey.isPressed) input -= 1f;
            if (keyboard != null && keyboard.dKey.isPressed) input += 1f;
            if (input == 0f) return;
            targetCenter.x += input * panSpeed * targetSize * Time.unscaledDeltaTime;
            ClampCenter();
        }

        /// <summary>보는 곳을 전체 시점 안으로 제한한다, 확대한 만큼만 옮길 수 있다.</summary>
        private void ClampCenter()
        {
            float room = duelSize - targetSize;
            float sideLimit = room * view.aspect;
            float depthLimit = room / Mathf.Sin(targetPitch * Mathf.Deg2Rad);   // 비스듬히 보아 땅에서는 더 길다
            targetCenter.x = Mathf.Clamp(targetCenter.x, duelCenter.x - sideLimit, duelCenter.x + sideLimit);
            targetCenter.y = duelCenter.y;
            targetCenter.z = Mathf.Clamp(targetCenter.z, duelCenter.z - depthLimit, duelCenter.z + depthLimit);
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
