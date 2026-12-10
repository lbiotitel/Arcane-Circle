using System;
using System.Collections.Generic;
using GameEvents;
using PlayerStates;
using Skills;
using StateMachineSystem;
using Stats;
using UnityEngine;
using UnityEngine.Serialization;

// 1인칭 플레이어, 스탯은 StatContainer를 합성으로 소유하고 입력·이동·시점은 붙은 컴포넌트를 가져와 HFSM으로 처리한다
[RequireComponent(typeof(InputController), typeof(CharacterController), typeof(PlayerCamera))]
public class Player : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("targetMask"), FormerlySerializedAs("radarMask")] private LayerMask enemyMask;   // 스킬이 판정할 적 레이어 (Enemy)
    [SerializeField] private SkillIndicator skillIndicator;   // 전투 중 고른 스킬의 범위 표시

    private CharacterController controller;
    private StateMachine stateMachine;
    private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)

    private readonly List<Renderer> hiddenRenderers = new List<Renderer>();   // 전투 중 꺼 둔 캐릭터 렌더러

    public StatContainer Stats { get; private set; }
    public InputController Input { get; private set; }
    public PlayerCamera PlayerCamera { get; private set; }
    public SkillCaster Caster { get; private set; }
    public Vector2 MoveDirection { get; private set; }   // 마지막 WASD 입력 방향 (정규화)
    public bool IsBattle { get; private set; }            // 잠금이 풀리면 돌아갈 모드
    public bool IsLocked => stateMachine.Current is PlayerLockState;
    public BattleSafeArea BattleArea { get; private set; }   // 들어와 있는 배틀존, 전투가 아니면 null
    public LayerMask EnemyMask => enemyMask;
    public SkillIndicator SkillIndicator => skillIndicator;

    public event Action<bool> OnBattleChanged;   // 전투 모드가 켜지거나 꺼짐

    /// <summary>입력·캐릭터 컨트롤러·시점 컴포넌트를 가져오고 입력을 구독한다. 스탯은 Init에서 만든다.</summary>
    private void Awake()
    {
        Input = GetComponent<InputController>();
        controller = GetComponent<CharacterController>();
        PlayerCamera = GetComponent<PlayerCamera>();
        Input.OnMove += HandleMove;
    }

    /// <summary>데이터의 초기 스탯으로 스탯을 만들고 스킬 시전기와 프리·전투·잠금 상태를 등록한다.</summary>
    /// <param name="data">초기 스탯을 가진 플레이어 데이터</param>
    public void Init(PlayerData data)
    {
        Stats = data.CreateStats();
        Stats.OnStatChanged += HandleStatChanged;
        ApplySlotCount();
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

    /// <summary>배틀존에 들어가 전투 모드로 바꾼다.</summary>
    /// <param name="area">들어간 배틀존 (카메라 위치·복귀 위치를 가짐)</param>
    public void EnterBattle(BattleSafeArea area)
    {
        BattleArea = area;
        SetBattle(true);
    }

    /// <summary>전투를 끝내고 배틀존의 복귀 위치로 돌아간다.</summary>
    public void ExitBattle()
    {
        if (!IsBattle) return;
        Transform point = BattleArea.ReturnPoint;
        SetBattle(false);
        Teleport(point.position);
        transform.rotation = point.rotation;
        BattleArea = null;
    }

    /// <summary>전투 모드를 바꾸고, 바뀌었으면 캐릭터 표시·카메라·커서를 맞춘 뒤 알린다. 잠겨 있으면 상태 전환은 잠금이 풀릴 때 반영된다.</summary>
    /// <param name="battle">전투 모드인지</param>
    private void SetBattle(bool battle)
    {
        bool changed = IsBattle != battle;
        IsBattle = battle;
        if (changed)
        {
            SetRenderersVisible(!battle);
            if (battle) PlayerCamera.MoveTo(BattleArea.CameraPoint);
            else PlayerCamera.ResetToHead();
            if (!IsLocked) SetCursorLocked(!battle);
            OnBattleChanged?.Invoke(battle);
            Managers.Event.Publish(new BattleModeChangedEvent { IsBattle = battle });
        }
        if (!IsLocked)
        {
            ChangeToMode();
        }
    }

    /// <summary>잠그면 아무것도 하지 않는 잠금 상태로, 풀면 원래 모드로 돌아간다. 커서는 잠금 중이거나 전투 중이면 보인다.</summary>
    /// <param name="locked">잠글지</param>
    public void SetLocked(bool locked)
    {
        SetCursorLocked(!locked && !IsBattle);   // 전투 중에는 UI를 닫아도 커서를 보이게 둔다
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

    /// <summary>화면 좌표의 카메라 레이가 발 높이 바닥 평면과 만나는 지점을 구한다.</summary>
    /// <param name="screenPosition">마우스 화면 좌표</param>
    /// <param name="point">바닥 지점</param>
    /// <returns>바닥과 만났는지</returns>
    public bool TryGetAimPoint(Vector2 screenPosition, out Vector3 point)
    {
        Ray ray = PlayerCamera.Camera.ScreenPointToRay(screenPosition);
        Plane ground = new Plane(Vector3.up, transform.position);
        bool hit = ground.Raycast(ray, out float distance);
        point = hit ? ray.GetPoint(distance) : Vector3.zero;
        return hit;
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

    /// <summary>캐릭터에 붙은 렌더러를 끄거나, 꺼 두었던 것만 다시 켠다.</summary>
    /// <param name="visible">보일지</param>
    private void SetRenderersVisible(bool visible)
    {
        if (visible)
        {
            foreach (Renderer hidden in hiddenRenderers)
                if (hidden != null) hidden.enabled = true;
            hiddenRenderers.Clear();
            return;
        }
        foreach (Renderer shown in GetComponentsInChildren<Renderer>())
        {
            if (!shown.enabled) continue;
            shown.enabled = false;
            hiddenRenderers.Add(shown);
        }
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
