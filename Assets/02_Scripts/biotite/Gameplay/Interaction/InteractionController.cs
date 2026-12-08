using System;
using UnityEngine;

// 카메라 정면으로 레이캐스트해 IPickable을 찾고, F로 들고 다시 F로 내려놓으며, 든 물건이 IUsable이면 왼쪽 클릭으로 사용한다
[RequireComponent(typeof(Player), typeof(InputController))]
public class InteractionController : MonoBehaviour
{
    private const string HOLD_POINT_NAME = "HoldPoint";

    [SerializeField] private float interactDistance = 3f;   // 상호작용할 수 있는 최대 거리

    private Player player;
    private InputController input;
    private Transform cameraTransform;
    private Transform holdPoint;   // 카메라 자식, 들고 있는 물건이 붙는 위치
    private IPickable target;      // 지금 보고 있는 물건
    private IPickable held;        // 들고 있는 물건

    public event Action<bool> OnTargetChanged;   // 들 수 있는 물건을 보고 있는지

    /// <summary>플레이어·입력을 찾고 상호작용·사용 입력을 구독한다.</summary>
    private void Awake()
    {
        player = GetComponent<Player>();
        input = GetComponent<InputController>();
        input.OnInteract += HandleInteract;
        input.OnUse += HandleUse;
    }

    /// <summary>PlayerCamera가 찾아 둔 카메라와 그 자식 들기 위치를 가져온다.</summary>
    private void Start()
    {
        cameraTransform = GetComponent<PlayerCamera>().CameraTransform;
        holdPoint = cameraTransform.Find(HOLD_POINT_NAME);
    }

    /// <summary>상호작용·사용 입력 구독을 해제한다.</summary>
    private void OnDestroy()
    {
        if (input != null)
        {
            input.OnInteract -= HandleInteract;
            input.OnUse -= HandleUse;
        }
    }

    /// <summary>들고 있지 않고 잠기지 않았으면 보고 있는 물건을 찾아 대상을 갱신한다.</summary>
    private void Update()
    {
        SetTarget(held == null && !player.IsLocked ? FindTarget() : null);
    }

    /// <summary>카메라 정면으로 레이캐스트해 맞은 물건의 IPickable을 찾는다.</summary>
    /// <returns>찾은 IPickable, 없으면 null</returns>
    private IPickable FindTarget()
    {
        if (!Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, interactDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return null;
        }
        return hit.collider.GetComponentInParent<IPickable>();
    }

    /// <summary>대상이 바뀌었으면 저장하고 보고 있는지 여부를 알린다.</summary>
    /// <param name="next">새 대상, 없으면 null</param>
    private void SetTarget(IPickable next)
    {
        if (next == target)
        {
            return;
        }
        bool wasVisible = target != null;
        target = next;
        if (wasVisible != (target != null))
        {
            OnTargetChanged?.Invoke(target != null);
        }
    }

    /// <summary>들고 있으면 내려놓고, 아니면 보고 있는 물건을 든다. 잠겨 있으면 무시한다.</summary>
    private void HandleInteract()
    {
        if (player.IsLocked)
        {
            return;
        }
        if (held != null)
        {
            held.Drop();
            held = null;
            return;
        }
        if (target == null)
        {
            return;
        }
        held = target;
        SetTarget(null);
        held.PickUp(holdPoint);
    }

    /// <summary>오두막(전투 모드 아님)에서 잠기지 않았고 든 물건이 IUsable이면 사용한다. 파괴의 방의 좌클릭은 마나 공급용이다.</summary>
    private void HandleUse()
    {
        if (!player.IsLocked && !player.IsBattle && held is IUsable usable)
        {
            usable.Use();
        }
    }
}
