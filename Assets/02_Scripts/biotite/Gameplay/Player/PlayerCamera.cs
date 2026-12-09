using UnityEngine;

// 1인칭 시점, 마우스 이동량으로 몸은 좌우로, 자식 카메라는 상하로 돌린다
[RequireComponent(typeof(InputController))]
public class PlayerCamera : MonoBehaviour
{
    [SerializeField] private float lookSensitivity = 0.1f;   // 마우스 1픽셀당 회전 각도
    [SerializeField] private float minPitch = -80f;          // 최대로 올려다보는 각도
    [SerializeField] private float maxPitch = 80f;           // 최대로 내려다보는 각도

    [SerializeField, Min(0.01f)] private float battleMoveDuration = 0.6f;   // 배틀 카메라 위치로 옮겨 가는 시간 (초)
    private Vector3 headLocalPosition;   // 1인칭 기본 위치 (부모 기준)
    private Transform battlePoint;       // 옮겨 갈 배틀 카메라 위치, 없으면 1인칭
    private Vector3 moveFromPosition;
    private Quaternion moveFromRotation;
    private float moveElapsed;

    private InputController input;
    private float pitch;         // 카메라 상하 각도 (아래가 +)
    private Vector2 lookDelta;   // 이번 프레임에 쌓인 마우스 이동량

    public Transform CameraTransform { get; private set; }   // 상하로만 도는 자식 카메라
    public Camera Camera { get; private set; }               // 클릭 레이캐스트용 카메라

    /// <summary>자식 카메라와 1인칭 기본 위치를 기억하고 마우스 이동 입력을 구독한다.</summary>
    private void Awake()
    {
        Camera = GetComponentInChildren<Camera>();
        CameraTransform = Camera.transform;
        headLocalPosition = CameraTransform.localPosition;
        input = GetComponent<InputController>();
        input.OnLook += HandleLook;
    }

    /// <summary>이번 프레임에 쓰지 않은 회전 입력을 버리고, 배틀 카메라 위치로 옮기는 중이면 한 걸음 옮긴다.</summary>
    private void LateUpdate()
    {
        lookDelta = Vector2.zero;
        if (battlePoint == null || moveElapsed >= battleMoveDuration) return;
        moveElapsed += Time.deltaTime;
        float t = Mathf.SmoothStep(0f, 1f, moveElapsed / battleMoveDuration);
        CameraTransform.SetPositionAndRotation(Vector3.Lerp(moveFromPosition, battlePoint.position, t),
            Quaternion.Slerp(moveFromRotation, battlePoint.rotation, t));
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

    /// <summary>카메라를 배틀존의 고정 시점으로 부드럽게 옮긴다 (그동안 플레이어는 움직이지 않는다).</summary>
    /// <param name="point">옮겨 갈 카메라 위치·방향</param>
    public void MoveTo(Transform point)
    {
        battlePoint = point;
        moveFromPosition = CameraTransform.position;
        moveFromRotation = CameraTransform.rotation;
        moveElapsed = 0f;
    }

    /// <summary>카메라를 1인칭 머리 위치로 바로 되돌린다.</summary>
    public void ResetToHead()
    {
        battlePoint = null;
        CameraTransform.localPosition = headLocalPosition;
        CameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    /// <summary>마우스 이동량을 쌓는다.</summary>
    /// <param name="delta">마우스 이동량 (화면 픽셀)</param>
    private void HandleLook(Vector2 delta)
    {
        lookDelta += delta;
    }
}
