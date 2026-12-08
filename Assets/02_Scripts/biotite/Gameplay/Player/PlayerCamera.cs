using UnityEngine;

// 1인칭 시점, 마우스 이동량으로 몸은 좌우로, 자식 카메라는 상하로 돌린다
[RequireComponent(typeof(InputController))]
public class PlayerCamera : MonoBehaviour
{
    [SerializeField] private float lookSensitivity = 0.1f;   // 마우스 1픽셀당 회전 각도
    [SerializeField] private float minPitch = -80f;          // 최대로 올려다보는 각도
    [SerializeField] private float maxPitch = 80f;           // 최대로 내려다보는 각도

    private InputController input;
    private float pitch;         // 카메라 상하 각도 (아래가 +)
    private Vector2 lookDelta;   // 이번 프레임에 쌓인 마우스 이동량

    public Transform CameraTransform { get; private set; }   // 상하로만 도는 자식 카메라

    /// <summary>자식 카메라를 찾고 마우스 이동 입력을 구독한다.</summary>
    private void Awake()
    {
        CameraTransform = GetComponentInChildren<Camera>().transform;
        input = GetComponent<InputController>();
        input.OnLook += HandleLook;
    }

    /// <summary>이번 프레임에 쓰지 않은 회전 입력을 버린다 (잠금 중 쌓인 입력 포함).</summary>
    private void LateUpdate()
    {
        lookDelta = Vector2.zero;
    }

    /// <summary>마우스 이동 입력 구독을 해제한다.</summary>
    private void OnDestroy()
    {
        if (input != null)
        {
            input.OnLook -= HandleLook;
        }
    }

    /// <summary>쌓인 마우스 이동량만큼 몸은 좌우로, 카메라는 각도 제한 안에서 상하로 돈다.</summary>
    public void ApplyLook()
    {
        transform.Rotate(0f, lookDelta.x * lookSensitivity, 0f);
        pitch = Mathf.Clamp(pitch - lookDelta.y * lookSensitivity, minPitch, maxPitch);
        CameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    /// <summary>마우스 이동량을 쌓는다.</summary>
    /// <param name="delta">마우스 이동량 (화면 픽셀)</param>
    private void HandleLook(Vector2 delta)
    {
        lookDelta += delta;
    }
}
