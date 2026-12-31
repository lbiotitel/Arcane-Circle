using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace RunSystem
{
    // 성을 보는 직교 카메라, 준비 중에는 우리 성을 바로 위에서 보고, 대결 중에는 두 성을 옆에서 담다가 돌격하면 확대해 싸우는 곳을 따라간다 (휠로 확대·축소, 끌어서 좌우 이동)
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
        [SerializeField, Min(1f)] private float fightZoom = 2.2f;      // 돌격하면 확대하는 배율
        [SerializeField, Range(0f, 1f)] private float zoomLift = 0.2f; // 확대할수록 시점을 올려 물을 덜 보이는 정도
        private float zoom;           // 지금 고른 배율, 1이면 전체 시점

        [SerializeField, Min(0f)] private float followDelay = 3f;      // 손을 뗀 뒤 다시 싸우는 곳을 따라갈 때까지 (초)
        [SerializeField, Min(0.1f)] private float dragSpeed = 20f;     // 끄는 동안 손을 따라가는 빠르기
        private float manualLeft;     // 손으로 고른 자리에 더 머물 시간 (초)
        private bool isDragging;      // 화면을 끌고 있는지

        private DuelController duel;  // 보고 있는 대결, 준비 시점이면 null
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
            duel = null;
            targetCenter = prepCenter + offset;
            targetPitch = prepPitch;
            targetYaw = prepYaw;
            targetSize = prepSize;
        }

        /// <summary>두 성이 좌우로 모두 들어오는 대결 시점으로 바꾼다, 돌격하면 싸우는 곳을 따라간다.</summary>
        /// <param name="target">볼 대결</param>
        public void SetDuelView(DuelController target)
        {
            duel = target;
            duelCenter = target.Center;
            targetPitch = duelPitch;
            targetYaw = duelYaw;
            float shownWidth = target.Width * Mathf.Cos(duelYaw * Mathf.Deg2Rad);   // 비스듬히 보아 화면에서 줄어든 폭
            duelSize = shownWidth * 0.5f / view.aspect * duelMargin;
            ShowAll();
        }

        /// <summary>대결 중이면 볼 곳을 정하고, 고른 시점으로 부드럽게 옮긴다 (시간 배율과 무관).</summary>
        private void LateUpdate()
        {
            if (duel != null && duel.IsFighting) Follow();
            else if (duel != null) ShowAll();
            Move(1f - Mathf.Exp(-(isDragging ? dragSpeed : followSpeed) * Time.unscaledDeltaTime));
        }

        #region 대결 시점

        /// <summary>줄 서는 동안과 끝난 뒤에는 두 성을 모두 담고, 배율과 조작을 처음으로 되돌린다.</summary>
        private void ShowAll()
        {
            zoom = fightZoom;
            manualLeft = 0f;
            isDragging = false;
            targetCenter = duelCenter;
            targetSize = duelSize;
        }

        /// <summary>싸우는 곳을 확대해 따라가고, 손으로 옮겼으면 잠시 그 자리에 머문다 (창이 열려 있으면 조작을 받지 않는다).</summary>
        private void Follow()
        {
            manualLeft -= Time.unscaledDeltaTime;
            if (!Managers.UI.IsOpen)
            {
                Zoom();
                Drag();
            }
            else isDragging = false;
            targetSize = duelSize / zoom;
            if (manualLeft <= 0f) targetCenter.x = duel.FrontX;
            float sideLimit = (duelSize - targetSize) * view.aspect;   // 확대한 만큼만 옮길 수 있다
            targetCenter.x = Mathf.Clamp(targetCenter.x, duelCenter.x - sideLimit, duelCenter.x + sideLimit);
            targetCenter.y = duelCenter.y + (duelSize - targetSize) * zoomLift;
        }

        /// <summary>휠을 올리면 커서가 가리키는 곳을 확대하고 내리면 전체 시점까지 축소한다 (커서가 UI 위면 무시).</summary>
        private void Zoom()
        {
            Mouse mouse = Mouse.current;
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (wheel == 0f || IsOverUI()) return;
            float before = zoom;
            zoom = Mathf.Clamp(wheel > 0f ? zoom * zoomStep : zoom / zoomStep, 1f, maxZoom);
            float offset = (mouse.position.ReadValue().x / view.pixelWidth - 0.5f) * 2f * view.aspect;   // 화면 가운데에서 커서까지 (세로 절반의 배수)
            targetCenter.x += offset * duelSize * (1f / before - 1f / zoom);
            manualLeft = followDelay;
        }

        /// <summary>화면을 누른 채 끌면 그만큼 좌우로 옮긴다 (UI 위에서 누르기 시작했으면 무시).</summary>
        private void Drag()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.isPressed)
            {
                isDragging = false;
                return;
            }
            if (pointer.press.wasPressedThisFrame)
            {
                isDragging = !IsOverUI();
                if (isDragging) targetCenter.x = center.x;   // 옮겨 가던 중이면 지금 보이는 자리에서 잡는다
            }
            if (!isDragging) return;
            targetCenter.x -= pointer.delta.ReadValue().x * 2f * view.orthographicSize / view.pixelHeight;
            manualLeft = followDelay;
        }

        /// <summary>커서나 손가락이 UI 위에 있는지 확인한다.</summary>
        /// <returns>UI 위인지</returns>
        private static bool IsOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        #endregion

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
