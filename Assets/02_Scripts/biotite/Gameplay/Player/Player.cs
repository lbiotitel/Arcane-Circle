using GameEvents;
using PlayerStates;
using StateMachineSystem;
using Stats;
using UnityEngine;

// 1인칭 플레이어, 스탯은 StatContainer를 합성으로 소유하고 입력·이동·회전은 붙은 컴포넌트를 가져와 HFSM으로 처리한다
[RequireComponent(typeof(InputController), typeof(CharacterController))]
public class Player : MonoBehaviour
{
    [SerializeField] private float lookSensitivity = 0.1f;   // 마우스 1픽셀당 회전 각도
    [SerializeField] private float minPitch = -80f;          // 최대로 올려다보는 각도
    [SerializeField] private float maxPitch = 80f;           // 최대로 내려다보는 각도

    private CharacterController controller;
    private StateMachine stateMachine;
    private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)
    private Transform cameraTransform;   // 상하로만 도는 자식 카메라
    private float pitch;                 // 카메라 상하 각도 (아래가 +)
    private Vector2 lookDelta;           // 이번 프레임에 쌓인 마우스 이동량

    public StatContainer Stats { get; private set; }
    public InputController Input { get; private set; }
    public Vector2 MoveDirection { get; private set; }   // 마지막 WASD 입력 방향 (정규화)
    public bool IsBattle { get; private set; }            // 잠금이 풀리면 돌아갈 모드
    public bool IsLocked => stateMachine.Current is PlayerLockState;

    /// <summary>스탯을 만들고 입력·캐릭터 컨트롤러를 가져와 프리·전투·잠금 상태를 등록한다.</summary>
    private void Awake()
    {
        Stats = new StatContainer();
        InitializeStats();
        Input = GetComponent<InputController>();
        controller = GetComponent<CharacterController>();
        cameraTransform = GetComponentInChildren<Camera>().transform;
        Input.OnMove += HandleMove;
        Input.OnLook += HandleLook;
        stateMachine = new StateMachine(new FreeModeState(this));
        stateMachine.AddState(new BattleModeState(this));
        stateMachine.AddState(new PlayerLockState());
    }

    /// <summary>UI 열림·모두 닫힘 이벤트를 구독하고 마우스 커서를 잠근다.</summary>
    private void OnEnable()
    {
        SetCursorLocked(true);
        events = Managers.Event;
        events.Subscribe<UIOpenedEvent>(HandleUIOpened);
        events.Subscribe<UIAllClosedEvent>(HandleUIAllClosed);
    }

    /// <summary>UI 이벤트 구독을 해제하고 마우스 커서를 푼다.</summary>
    private void OnDisable()
    {
        SetCursorLocked(false);
        events?.Unsubscribe<UIOpenedEvent>(HandleUIOpened);
        events?.Unsubscribe<UIAllClosedEvent>(HandleUIAllClosed);
        events = null;
    }

    /// <summary>매 프레임 상태 머신을 돌리고, 쓰지 않은 회전 입력은 버린다.</summary>
    private void Update()
    {
        stateMachine.UpdateState(Time.deltaTime);
        lookDelta = Vector2.zero;
    }

    /// <summary>입력 구독과 스탯 구독을 해제한다.</summary>
    private void OnDestroy()
    {
        if (Input != null)
        {
            Input.OnMove -= HandleMove;
            Input.OnLook -= HandleLook;
        }
        Stats?.Dispose();
        Stats = null;
    }

    /// <summary>전투 모드를 켜거나 끈다. 잠겨 있으면 잠금이 풀릴 때 반영된다.</summary>
    /// <param name="battle">전투 모드인지</param>
    public void SetBattle(bool battle)
    {
        IsBattle = battle;
        if (!IsLocked)
        {
            ChangeToMode();
        }
    }

    /// <summary>잠그면 아무것도 하지 않는 잠금 상태로, 풀면 원래 모드로 돌아간다. 커서는 반대로 풀거나 잠근다.</summary>
    /// <param name="locked">잠글지</param>
    public void SetLocked(bool locked)
    {
        SetCursorLocked(!locked);
        if (locked)
        {
            stateMachine.ChangeState<PlayerLockState>();
        }
        else
        {
            ChangeToMode();
        }
    }

    /// <summary>바라보는 방향 기준으로 이동 속도 스탯만큼 움직인다 (중력은 SimpleMove가 처리).</summary>
    /// <param name="direction">입력 방향 (x → 오른쪽, y → 앞)</param>
    public void Move(Vector2 direction)
    {
        Vector3 world = transform.right * direction.x + transform.forward * direction.y;
        controller.SimpleMove(world * Stats.GetValue(EStatType.MoveSpeed));
    }

    /// <summary>캐릭터 컨트롤러를 잠시 끄고 위치를 옮긴다.</summary>
    /// <param name="position">옮길 월드 위치 (발 기준)</param>
    public void Teleport(Vector3 position)
    {
        controller.enabled = false;   // 켜진 상태에서는 컨트롤러가 위치를 되돌린다
        transform.position = position;
        controller.enabled = true;
    }

    /// <summary>쌓인 마우스 이동량만큼 몸은 좌우로, 카메라는 각도 제한 안에서 상하로 돈다.</summary>
    public void ApplyLook()
    {
        transform.Rotate(0f, lookDelta.x * lookSensitivity, 0f);
        pitch = Mathf.Clamp(pitch - lookDelta.y * lookSensitivity, minPitch, maxPitch);
        cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    /// <summary>마우스 커서를 화면 중앙에 잠그고 숨기거나, 풀고 보이게 한다.</summary>
    /// <param name="locked">잠글지</param>
    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    /// <summary>전투 여부에 맞는 모드 상태로 바꾼다.</summary>
    private void ChangeToMode()
    {
        if (IsBattle)
        {
            stateMachine.ChangeState<BattleModeState>();
        }
        else
        {
            stateMachine.ChangeState<FreeModeState>();
        }
    }

    /// <summary>UI가 열리면 잠근다.</summary>
    /// <param name="evt">UI 열림 이벤트</param>
    private void HandleUIOpened(UIOpenedEvent evt)
    {
        SetLocked(true);
    }

    /// <summary>UI가 모두 닫히면 잠금을 푼다.</summary>
    /// <param name="evt">UI 모두 닫힘 이벤트</param>
    private void HandleUIAllClosed(UIAllClosedEvent evt)
    {
        SetLocked(false);
    }

    /// <summary>입력 방향을 저장한다.</summary>
    /// <param name="direction">WASD 입력 방향</param>
    private void HandleMove(Vector2 direction)
    {
        MoveDirection = direction;
    }

    /// <summary>마우스 이동량을 쌓는다.</summary>
    /// <param name="delta">마우스 이동량 (화면 픽셀)</param>
    private void HandleLook(Vector2 delta)
    {
        lookDelta += delta;
    }

    /// <summary>기본 스탯을 등록한다 (배율 스탯은 기본값 1.0).</summary>
    private void InitializeStats()
    {
        // 마나
        ModifierStat maxMana = new ModifierStat(EStatType.MaxMana, 50f, 0f);
        Stats.AddStat(maxMana);
        Stats.AddStat(new ResourceStat(EStatType.Mana, maxMana));
        Stats.AddStat(new ModifierStat(EStatType.ManaPerClick, 4f, 0f));
        Stats.AddStat(new ModifierStat(EStatType.ManaRegen, 1.5f, 0f));
        Stats.AddStat(new ModifierStat(EStatType.ManaCostMultiplier, 1f, 0.2f));

        // 공격
        Stats.AddStat(new ModifierStat(EStatType.SpellPower, 2f, 0f));
        Stats.AddStat(new ModifierStat(EStatType.Damage, 1f, 0f));
        Stats.AddStat(new ModifierStat(EStatType.CritChance, 0f, 0f, 1f));
        Stats.AddStat(new ModifierStat(EStatType.CritDamage, 2.5f, 0f));
        Stats.AddStat(new ModifierStat(EStatType.CooldownAcceleration, 1f, 0f));

        // 속성 (각 속성은 전 속성 모디파이어를 합산)
        ModifierStat allElement = new ModifierStat(EStatType.AllElementDamage, 1f, 0f);
        Stats.AddStat(allElement);
        Stats.AddStat(new ModifierStat(EStatType.FireDamage, 1f, 0f, parent: allElement));
        Stats.AddStat(new ModifierStat(EStatType.WaterDamage, 1f, 0f, parent: allElement));
        Stats.AddStat(new ModifierStat(EStatType.EarthDamage, 1f, 0f, parent: allElement));
        Stats.AddStat(new ModifierStat(EStatType.LightDamage, 1f, 0f, parent: allElement));
        Stats.AddStat(new ModifierStat(EStatType.DarkDamage, 1f, 0f, parent: allElement));

        // 보상
        Stats.AddStat(new ModifierStat(EStatType.GoldGain, 1f, 0f));
        Stats.AddStat(new ModifierStat(EStatType.EssenceGain, 1f, 0f));

        // 이동
        Stats.AddStat(new ModifierStat(EStatType.MoveSpeed, 5f, 0f));
    }
}
