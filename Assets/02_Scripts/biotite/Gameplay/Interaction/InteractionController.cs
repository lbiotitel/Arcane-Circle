using System;
using GameEvents;
using UnityEngine;

// 카메라 정면으로 레이캐스트해 IPickable·IInteractable을 찾고, F로 들기·내려놓기·상호작용하며, 든 물건이 IUsable이면 왼쪽 클릭으로 사용한다
[RequireComponent(typeof(Player), typeof(InputController))]
public class InteractionController : MonoBehaviour
{
    private const string HOLD_POINT_NAME = "HoldPoint";
    private const string PICK_UP_TEXT = "줍기";   // IPickable을 볼 때 안내 문구

    [SerializeField] private float interactDistance = 3f;   // 상호작용할 수 있는 최대 거리
    [SerializeField] private HeldItemLabel heldLabel;       // 들고 있는 물건 이름 표시

    private Player player;
    private InputController input;
    private EventManager events;

    private Transform cameraTransform;
    private Transform holdPoint;   // 카메라 자식, 들고 있는 물건이 붙는 위치
    private Component target;      // 지금 보고 있는 IPickable 또는 IInteractable
    private IPickable held;        // 들고 있는 물건

    public event Action<string> OnTargetChanged;   // 보고 있는 대상의 안내 문구, 대상이 없으면 null

    /// <summary>들고 있는 물건 이름을 보여줄 라벨을 받는다 (씬 UI라 생성 후 연결).</summary>
    /// <param name="label">씬의 HUD 라벨</param>
    public void SetHeldLabel(HeldItemLabel label)
    {
        heldLabel = label;
    }

    /// <summary>플레이어·입력을 찾고 상호작용·사용 입력을 구독한다.</summary>
    private void Awake()
    {
        player = GetComponent<Player>();
        input = GetComponent<InputController>();
        input.OnInteract += HandleInteract;
        input.OnUse += HandleUse;
    }

    /// <summary>손에 들려 달라는 요청 이벤트를 구독한다.</summary>
    private void OnEnable()
    {
        events = Managers.Event;
        events.Subscribe<HoldItemRequestedEvent>(HandleHoldRequested);
    }

    /// <summary>손에 들려 달라는 요청 이벤트 구독을 해제한다.</summary>
    private void OnDisable()
    {
        events?.Unsubscribe<HoldItemRequestedEvent>(HandleHoldRequested);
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

    /// <summary>카메라 정면으로 레이캐스트해 맞은 물체의 IPickable, 없으면 IInteractable을 찾는다.</summary>
    /// <returns>찾은 대상 컴포넌트, 없으면 null</returns>
    private Component FindTarget()
    {
        if (!Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, interactDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return null;
        }
        Component pickable = hit.collider.GetComponentInParent<IPickable>() as Component;
        return pickable != null ? pickable : hit.collider.GetComponentInParent<IInteractable>() as Component;
    }

    /// <summary>대상이 바뀌었으면 저장하고 새 대상의 안내 문구를 알린다.</summary>
    /// <param name="next">새 대상, 없으면 null</param>
    private void SetTarget(Component next)
    {
        if (next == target)
        {
            return;
        }
        target = next;
        OnTargetChanged?.Invoke(GetPromptText(target));
    }

    /// <summary>대상 종류에 맞는 안내 문구를 고른다.</summary>
    /// <param name="current">보고 있는 대상, 없으면 null</param>
    /// <returns>안내 문구, 대상이 없으면 null</returns>
    private static string GetPromptText(Component current)
    {
        if (current is IPickable) return PICK_UP_TEXT;
        if (current is IInteractable interactable) return interactable.PromptText;
        return null;
    }

    /// <summary>들고 있으면 내려놓고, 아니면 보고 있는 물건을 들거나 물체와 상호작용한다. 든 물건 이름 표시도 맞춘다. 잠겨 있으면 무시한다.</summary>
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
            if (heldLabel != null)
            {
                heldLabel.Hide();
            }
            return;
        }
        if (target is IPickable pickable)
        {
            Hold(pickable);
        }
        else if (target is IInteractable interactable)
        {
            interactable.Interact();
        }
    }

    /// <summary>손이 비어 있으면 요청받은 물건을 바로 든다.</summary>
    /// <param name="e">들 물건이 담긴 요청</param>
    private void HandleHoldRequested(HoldItemRequestedEvent e)
    {
        if (held != null || e.Item == null) return;
        Hold(e.Item);
    }

    /// <summary>물건을 들기 위치에 붙이고 안내를 숨기며 이름을 표시한다.</summary>
    /// <param name="pickable">들 물건</param>
    private void Hold(IPickable pickable)
    {
        held = pickable;
        SetTarget(null);
        held.PickUp(holdPoint);
        if (heldLabel != null)
        {
            heldLabel.Show(held.DisplayName);
        }
    }

    /// <summary>오두막(전투 모드 아님)에서 잠기지 않았고 든 물건이 IUsable이면 사용하고, 없어졌으면 손을 비운다. 파괴의 방의 좌클릭은 마나 공급용이다.</summary>
    private void HandleUse()
    {
        if (!player.IsLocked && !player.IsBattle && held is IUsable usable && usable.Use())
        {
            held = null;   // 사용해서 없어진 물건은 더 들고 있지 않는다
            if (heldLabel != null)
            {
                heldLabel.Hide();
            }
        }
    }
}
