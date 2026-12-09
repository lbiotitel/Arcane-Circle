using System;
using Combat;
using GameEvents;
using PlayerStates;
using Skills;
using StateMachineSystem;
using Stats;
using UnityEngine;

// 1인칭 플레이어, 스탯은 StatContainer를 합성으로 소유하고 입력·이동·시점은 붙은 컴포넌트를 가져와 HFSM으로 처리한다
[RequireComponent(typeof(InputController), typeof(CharacterController), typeof(PlayerCamera))]
public class Player : MonoBehaviour
{
    [SerializeField] private float radarRadius = 20f;     // 전투 중 대상을 찾는 반경 (m)
    [SerializeField] private float radarInterval = 0.25f;  // 대상 탐색 간격 (초)
    [SerializeField] private LayerMask radarMask;          // 레이더가 찾을 대상 레이어 (BreakableObject)

    private CharacterController controller;
    private StateMachine stateMachine;
    private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)

    public StatContainer Stats { get; private set; }
    public InputController Input { get; private set; }
    public PlayerCamera PlayerCamera { get; private set; }
    public TargetRadar Radar { get; private set; }
    public SkillCaster Caster { get; private set; }
    public Vector2 MoveDirection { get; private set; }   // 마지막 WASD 입력 방향 (정규화)
    public bool IsBattle { get; private set; }            // 잠금이 풀리면 돌아갈 모드
    public bool IsLocked => stateMachine.Current is PlayerLockState;

    public event Action<bool> OnBattleChanged;   // 전투 모드가 켜지거나 꺼짐

    /// <summary>입력·캐릭터 컨트롤러·시점 컴포넌트를 가져오고 입력을 구독한다. 스탯은 Init에서 만든다.</summary>
    private void Awake()
    {
        Input = GetComponent<InputController>();
        controller = GetComponent<CharacterController>();
        PlayerCamera = GetComponent<PlayerCamera>();
        Input.OnMove += HandleMove;
    }

    /// <summary>데이터의 초기 스탯으로 스탯을 만들고 레이더·스킬 시전기와 프리·전투·잠금 상태를 등록한다.</summary>
    /// <param name="data">초기 스탯을 가진 플레이어 데이터</param>
    public void Init(PlayerData data)
    {
        Stats = data.CreateStats();
        Stats.OnStatChanged += HandleStatChanged;
        ApplySlotCount();
        Radar = new TargetRadar(radarRadius, radarInterval, radarMask);
        Caster = new SkillCaster(this, Managers.Player.Skills);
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

    /// <summary>매 프레임 상태 머신을 돌린다 (Init 전에는 아무것도 하지 않는다).</summary>
    private void Update()
    {
        stateMachine?.UpdateState(Time.deltaTime);
    }

    /// <summary>스킬 슬롯 수 스탯이 바뀌면 슬롯 수에 반영한다.</summary>
    /// <param name="type">바뀐 스탯</param>
    /// <param name="oldValue">변경 전 값</param>
    /// <param name="newValue">변경 후 값</param>
    private void HandleStatChanged(EStatType type, double oldValue, double newValue)
    {
        if (type == EStatType.SkillSlotCount) ApplySlotCount();
    }

    /// <summary>스킬 슬롯 수 스탯을 반올림해 스킬 컨테이너에 적용한다. 스탯이 없으면 그대로 둔다.</summary>
    private void ApplySlotCount()
    {
        double value = Stats.GetValue(EStatType.SkillSlotCount);
        if (value > 0d) Managers.Player.Skills.SetSlotCount((int)Math.Round(value));
    }

    /// <summary>입력 구독, 스킬 시전기, 스탯 구독을 해제한다.</summary>
    private void OnDestroy()
    {
        if (Input != null)
        {
            Input.OnMove -= HandleMove;
        }
        Caster?.Dispose();
        Caster = null;
        if (Stats != null) Stats.OnStatChanged -= HandleStatChanged;
        Stats?.Dispose();
        Stats = null;
    }

    /// <summary>전투 모드를 켜거나 끄고 바뀌었으면 알린다. 잠겨 있으면 상태 전환은 잠금이 풀릴 때 반영된다.</summary>
    /// <param name="battle">전투 모드인지</param>
    public void SetBattle(bool battle)
    {
        bool changed = IsBattle != battle;
        IsBattle = battle;
        if (changed)
        {
            OnBattleChanged?.Invoke(battle);
            Managers.Event.Publish(new BattleModeChangedEvent { IsBattle = battle });
        }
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
        controller.SimpleMove(world * (float)Stats.GetValue(EStatType.MoveSpeed));
    }

    /// <summary>캐릭터 컨트롤러를 잠시 끄고 위치를 옮긴다.</summary>
    /// <param name="position">옮길 월드 위치 (발 기준)</param>
    public void Teleport(Vector3 position)
    {
        controller.enabled = false;   // 켜진 상태에서는 컨트롤러가 위치를 되돌린다
        transform.position = position;
        controller.enabled = true;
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
}
