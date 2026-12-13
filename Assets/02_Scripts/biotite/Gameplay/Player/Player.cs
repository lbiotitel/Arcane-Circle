using System;
using System.Collections.Generic;
using Combat;
using GameEvents;
using PlayerStates;
using Skills;
using StateMachineSystem;
using Stats;
using UnityEngine;

// 1인칭 플레이어, 스탯·시전기·피해는 Entity가 맡고 입력·이동·시점은 붙은 컴포넌트를 가져와 HFSM으로 처리한다
[RequireComponent(typeof(InputController), typeof(CharacterController), typeof(PlayerCamera))]
[RequireComponent(typeof(WeaponController))]
public class Player : Entity
{
    [SerializeField] private Transform targetPoint;   // 적 스킬이 맞힐 몸 가운데, 비우면 발밑
    [SerializeField, Min(1f)] private float targetRadius = 20f;   // 조준한 적이 없을 때 스킬을 쓸 가장 가까운 적을 찾는 반경 (m)

    private CharacterController controller;
    private StateMachine stateMachine;
    private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)
    private SkillContainer skillSlots;   // 장착 슬롯을 읽을 스킬 컨테이너, Init에서 받는다

    private AutoWalkState autoWalk;   // 노드까지 자동으로 걷는 상태
    private bool walking;             // 걷는 중인지 (잠금이 풀리면 걷기로 돌아간다)

    private bool fighting;            // 살아 있는 적이 나와 싸우는 중인지 (체력 재생·평타 조건)
    public bool IsFighting => fighting;

    private readonly List<Renderer> hiddenRenderers = new List<Renderer>();   // 전투 중 꺼 둔 캐릭터 렌더러

    public InputController Input { get; private set; }
    public override Transform TargetPoint => targetPoint != null ? targetPoint : transform;
    public override Transform CastPoint => Weapons.CastPoint;   // 든 무기의 끝, 맨손이면 발밑
    public PlayerCamera PlayerCamera { get; private set; }
    public WeaponController Weapons { get; private set; }
    public TargetRadar Radar { get; private set; }       // 조준한 적이 없을 때 스킬 대상 (가장 가까운 적)
    public Vector2 MoveDirection { get; private set; }   // 마지막 WASD 입력 방향 (정규화)
    public bool IsBattle { get; private set; }            // 잠금이 풀리면 돌아갈 모드
    public bool IsLocked => stateMachine.Current is PlayerLockState;
    private Vector3 returnPosition;      // 전투에 들어가기 전 서 있던 곳, 나오면 여기로 돌아간다
    private Quaternion returnRotation;

    public event Action<bool> OnBattleChanged;   // 전투 모드가 켜지거나 꺼짐

    /// <summary>입력·캐릭터 컨트롤러·시점 컴포넌트를 가져오고 입력을 구독한다. 스탯은 Init에서 만든다.</summary>
    private void Awake()
    {
        Input = GetComponent<InputController>();
        controller = GetComponent<CharacterController>();
        PlayerCamera = GetComponent<PlayerCamera>();
        Weapons = GetComponent<WeaponController>();
        Input.OnMove += HandleMove;
    }

    /// <summary>데이터의 초기 스탯으로 스탯·시전기·레이더를 만들고 평타(비었으면 기본 평타)와 장착 슬롯을 시전기에 넘기고 시작 무기를 든 뒤 상태를 등록한다.</summary>
    /// <param name="data">초기 스탯을 가진 플레이어 데이터</param>
    public void Init(PlayerData data)
    {
        InitStats(data.Stats);
        Radar = new TargetRadar(targetRadius, TargetMask);
        Stats.OnStatChanged += HandleStatChanged;
        ApplySlotCount();
        skillSlots = Managers.Player.Skills;
        skillSlots.TryLearn(data.BasicAttack);   // 다른 평타로 바꿨다가 다시 낄 수 있게 기본 평타도 익혀 둔다
        if (skillSlots.BasicAttack == null) skillSlots.EquipBasicAttack(data.BasicAttack);
        Caster.SetSkills(skillSlots.Slots);
        Caster.SetBasicAttack(skillSlots.BasicAttack);
        Weapons.Equip(data.StartWeapon);
        skillSlots.OnSlotsChanged += HandleSlotsChanged;
        stateMachine = new StateMachine(new FreeModeState(this));
        stateMachine.AddState(new BattleModeState(this));
        stateMachine.AddState(new PlayerLockState());
        autoWalk = new AutoWalkState(this);
        stateMachine.AddState(autoWalk);
    }

    /// <summary>UI 열림·모두 닫힘·싸움 상태 이벤트를 구독하고 마우스 커서를 잠근다.</summary>
    private void OnEnable()
    {
        SetCursorLocked(true);
        events = Managers.Event;
        events.Subscribe<UIOpenedEvent>(HandleUIOpened);
        events.Subscribe<UIAllClosedEvent>(HandleUIAllClosed);
        events.Subscribe<FightChangedEvent>(HandleFightChanged);
    }

    /// <summary>UI 이벤트 구독을 해제하고 마우스 커서를 푼다.</summary>
    private void OnDisable()
    {
        SetCursorLocked(false);
        events?.Unsubscribe<UIOpenedEvent>(HandleUIOpened);
        events?.Unsubscribe<UIAllClosedEvent>(HandleUIAllClosed);
        events?.Unsubscribe<FightChangedEvent>(HandleFightChanged);
        events = null;
    }

    /// <summary>매 프레임 상태 머신을 돌리고 적과 싸우는 중이면 체력을 재생한다 (Init 전에는 아무것도 하지 않는다).</summary>
    private void Update()
    {
        if (stateMachine == null) return;
        if (IsBattle && fighting && !IsDead) Stats.Increase(EStatType.Hp, Stats.GetValue(EStatType.HpRegen) * Time.deltaTime);
        stateMachine.UpdateState(Time.deltaTime);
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

    /// <summary>슬롯·평타가 바뀌면 시전기가 다음 입장 때 다시 만들게 한다.</summary>
    private void HandleSlotsChanged()
    {
        Caster.SetSkills(skillSlots.Slots);
        Caster.SetBasicAttack(skillSlots.BasicAttack);
    }

    /// <summary>입력·슬롯·스탯 구독을 해제하고 시전기와 스탯을 정리한다.</summary>
    protected override void OnDestroy()
    {
        if (Input != null)
        {
            Input.OnMove -= HandleMove;
        }
        if (skillSlots != null) skillSlots.OnSlotsChanged -= HandleSlotsChanged;
        if (Stats != null) Stats.OnStatChanged -= HandleStatChanged;
        base.OnDestroy();
    }

    /// <summary>지금 서 있는 곳을 복귀 위치로 기억하고 전투 모드로 바꾼다.</summary>
    public void EnterBattle()
    {
        returnPosition = transform.position;
        returnRotation = transform.rotation;
        SetBattle(true);
    }

    /// <summary>전투를 끝내고 들어가기 전 서 있던 곳으로 돌아간다.</summary>
    public void ExitBattle()
    {
        if (!IsBattle) return;
        SetBattle(false);
        Teleport(returnPosition);
        transform.rotation = returnRotation;
    }

    /// <summary>맞으면 피격음, 이 피해로 죽었으면 사망음을 낸다.</summary>
    /// <param name="result">받은 피해</param>
    protected override void PlayHitFeedback(DamageResult result)
    {
        Managers.Audio.PlaySfx(IsDead ? Defines.Resource.Audio.SFX_DEAD : Defines.Resource.Audio.SFX_HIT);
    }

    /// <summary>전투 모드를 바꾸고, 바뀌었으면 체력(들어갈 때·돌아올 때 가득)·캐릭터 표시·커서를 맞춘 뒤 알린다. 잠겨 있으면 상태 전환은 잠금이 풀릴 때 반영된다.</summary>
    /// <param name="battle">전투 모드인지</param>
    private void SetBattle(bool battle)
    {
        bool changed = IsBattle != battle;
        IsBattle = battle;
        if (!battle) fighting = false;
        if (changed)
        {
            Stats.Increase(EStatType.Hp, MaxHp);
            SetRenderersVisible(!battle);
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

    /// <summary>입력 없이 목표 지점까지 걸어가 facing 방향으로 돌아서게 한다. 도착하면 PlayerArrivedEvent를 보내고 원래 모드로 돌아간다.</summary>
    /// <param name="target">걸어갈 월드 위치 (발 기준)</param>
    /// <param name="facing">도착 후 바라볼 방향</param>
    public void WalkTo(Vector3 target, Quaternion facing)
    {
        autoWalk.SetTarget(target, facing);
        walking = true;
        if (!IsLocked) ChangeToMode();
    }

    /// <summary>걷기가 끝나면 원래 모드로 돌아가고 도착을 알린다 (AutoWalkState 전용).</summary>
    internal void FinishWalk()
    {
        walking = false;
        ChangeToMode();
        Managers.Event.Publish(new PlayerArrivedEvent { Position = transform.position, Rotation = transform.rotation });
    }

    /// <summary>월드 방향으로 이동 속도 스탯 × 배율만큼 움직인다 (중력은 SimpleMove가 처리).</summary>
    /// <param name="direction">월드 이동 방향 (정규화)</param>
    /// <param name="speedScale">이동 속도에 곱할 배율</param>
    public void MoveWorld(Vector3 direction, float speedScale)
    {
        controller.SimpleMove(direction * ((float)Stats.GetValue(EStatType.MoveSpeed) * speedScale));
    }

    /// <summary>바라보는 방향 기준으로 이동 속도 스탯만큼 움직인다 (중력은 SimpleMove가 처리).</summary>
    /// <param name="direction">입력 방향 (x → 오른쪽, y → 앞)</param>
    public void Move(Vector2 direction)
    {
        MoveWorld(transform.right * direction.x + transform.forward * direction.y, 1f);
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

    /// <summary>걷는 중이면 걷기, 아니면 전투 여부에 맞는 모드 상태로 바꾼다.</summary>
    private void ChangeToMode()
    {
        if (walking)
        {
            stateMachine.ChangeState<AutoWalkState>();
        }
        else if (IsBattle)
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

    /// <summary>살아 있는 적이 있는지 기억한다.</summary>
    /// <param name="evt">싸움 상태 변경 이벤트</param>
    private void HandleFightChanged(FightChangedEvent evt)
    {
        fighting = evt.IsFighting;
    }

    /// <summary>입력 방향을 저장한다.</summary>
    /// <param name="direction">WASD 입력 방향</param>
    private void HandleMove(Vector2 direction)
    {
        MoveDirection = direction;
    }
}
