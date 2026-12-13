using UnityEngine;

// 1인칭 시점, 마우스 이동량으로 몸은 좌우로, 자식 카메라는 상하로 돌린다
[RequireComponent(typeof(InputController))]
public class PlayerCamera : MonoBehaviour
{
    [SerializeField] private float lookSensitivity = 0.1f;   // 마우스 1픽셀당 회전 각도
    [SerializeField] private float minPitch = -80f;          // 최대로 올려다보는 각도
    [SerializeField] private float maxPitch = 80f;           // 최대로 내려다보는 각도

    [SerializeField, Min(0.01f)] private float bobStepLength = 0.8f;   // 걸음 한 번에 걷는 거리 (m)
    [SerializeField] private float bobHeight = 0.04f;                  // 걸음마다 내려가는 깊이 (m)
    [SerializeField] private float levelSpeed = 60f;                   // 걸을 때 시선을 수평으로 되돌리는 속도 (도/초)
    private Vector3 headLocalPosition;   // 흔들림 없는 1인칭 기본 위치 (부모 기준)

    private InputController input;
    private float pitch;         // 카메라 상하 각도 (아래가 +)
    private Vector2 lookDelta;   // 이번 프레임에 쌓인 마우스 이동량

    public Transform CameraTransform { get; private set; }   // 상하로만 도는 자식 카메라
    public Camera Camera { get; private set; }               // 클릭 레이캐스트용 카메라

    /// <summary>자식 카메라를 기억하고 마우스 이동 입력을 구독한다.</summary>
    private void Awake()
    {
        Camera = GetComponentInChildren<Camera>();
        CameraTransform = Camera.transform;
        headLocalPosition = CameraTransform.localPosition;
        input = GetComponent<InputController>();
        input.OnLook += HandleLook;
    }

    /// <summary>이번 프레임에 쓰지 않은 회전 입력을 버린다.</summary>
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

    /// <summary>걸은 거리에 맞춰 걸음마다 카메라를 아래로 내렸다가 올린다.</summary>
    /// <param name="distance">지금까지 걸은 거리 (m)</param>
    public void SetBob(float distance)
    {
        float phase = distance / bobStepLength * Mathf.PI;
        CameraTransform.localPosition = headLocalPosition + Vector3.down * (Mathf.Abs(Mathf.Sin(phase)) * bobHeight);
        CameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    /// <summary>카메라를 출렁임 없는 기본 위치로 돌린다.</summary>
    public void ClearBob()
    {
        CameraTransform.localPosition = headLocalPosition;
        CameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    /// <summary>쌓인 마우스 이동량을 버리고 위아래 시선을 바로 수평으로 맞춘다.</summary>
    public void ResetPitch()
    {
        lookDelta = Vector2.zero;
        pitch = 0f;
        CameraTransform.localRotation = Quaternion.identity;
    }

    /// <summary>위아래 시선을 수평 쪽으로 조금씩 되돌린다.</summary>
    /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
    public void LevelPitch(float deltaTime)
    {
        pitch = Mathf.MoveTowards(pitch, 0f, levelSpeed * deltaTime);
    }

    /// <summary>마우스 이동량을 쌓는다.</summary>
    /// <param name="delta">마우스 이동량 (화면 픽셀)</param>
    private void HandleLook(Vector2 delta)
    {
        lookDelta += delta;
    }
}
