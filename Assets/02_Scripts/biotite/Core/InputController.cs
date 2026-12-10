using System;
using GameEvents;
using UnityEngine;
using UnityEngine.InputSystem;

// 키보드·마우스 입력을 읽어 이동, 시점, 스킬 트리 토글, 상호작용, 사용, 휠, 중간 버튼 드래그를 이벤트로 알린다, 콘솔이 열려 있으면 막는다 (Player보다 먼저 실행)
[DefaultExecutionOrder(-100)]
public class InputController : MonoBehaviour
{
    public event Action<float, Vector2> OnScroll;   // 휠을 굴림 (방향 +1 위/-1 아래, 포인터 화면 좌표)
    public event Action<Vector2> OnPan;           // 중간 버튼을 누른 채 움직인 양 (화면 픽셀)
    public event Action OnSkillTreeToggle;        // Tab 키를 누름
    public event Action<Vector2> OnMove;          // WASD 방향 (정규화), 바뀔 때만
    public event Action OnInteract;               // F 키를 누름
    public event Action OnBossChallenge;          // R 키를 누름
    public event Action<int> OnStageChange;       // Q는 -1(이전 단계), E는 +1(다음 단계)
    public event Action OnBattleExit;             // Space 키를 누름
    public event Action<int> OnSkillSelect;       // 숫자 1~8 키를 누름 (0부터 센 칸 번호)

    private const int SKILL_KEY_COUNT = 8;   // 스킬 선택 숫자 키 개수 (1~8)

    public Vector2 PointerPosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;   // 마우스 화면 좌표
    public event Action OnUse;                    // 마우스 왼쪽 버튼을 누름
    public bool IsUseHeld => !blocked && Mouse.current != null && Mouse.current.leftButton.isPressed;   // 마우스 왼쪽 버튼을 누르고 있는지 (콘솔이 열려 있으면 false)
    public event Action<Vector2> OnLook;          // 마우스 이동량 (화면 픽셀), 움직일 때만

    private Vector2 moveDirection;

    private EventManager events;   // 종료 시 Managers가 먼저 사라져도 구독 해제할 수 있게 캐시
    private bool blocked;          // 콘솔이 열려 있어 입력을 내보내지 않는 중

    /// <summary>콘솔 열림·닫힘 이벤트를 구독한다.</summary>
    private void OnEnable()
    {
        events = Managers.Event;
        events.Subscribe<ConsoleToggledEvent>(HandleConsoleToggled);
    }

    /// <summary>콘솔 이벤트 구독을 푼다.</summary>
    private void OnDisable()
    {
        events?.Unsubscribe<ConsoleToggledEvent>(HandleConsoleToggled);
        events = null;
    }

    /// <summary>콘솔이 열리면 입력을 막고 걷던 방향을 멈춘다.</summary>
    /// <param name="evt">콘솔 열림·닫힘 이벤트</param>
    private void HandleConsoleToggled(ConsoleToggledEvent evt)
    {
        blocked = evt.IsOpen;
        if (!blocked || moveDirection == Vector2.zero) return;
        moveDirection = Vector2.zero;
        OnMove?.Invoke(moveDirection);
    }

    /// <summary>콘솔이 열려 있지 않으면 매 프레임 WASD, Tab 키, 마우스 이동, 휠, 중간 버튼 드래그를 읽어 이벤트를 발생시킨다.</summary>
    private void Update()
    {
        if (blocked) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            ReadKeyboard(keyboard);
        }
        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }
        Vector2 lookDelta = mouse.delta.ReadValue();
        if (lookDelta != Vector2.zero)
        {
            OnLook?.Invoke(lookDelta);
        }
        if (mouse.leftButton.wasPressedThisFrame)
        {
            OnUse?.Invoke();
        }
        float scroll = mouse.scroll.ReadValue().y;
        if (scroll != 0f)
        {
            OnScroll?.Invoke(Mathf.Sign(scroll), mouse.position.ReadValue());
        }
        if (mouse.middleButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            if (delta != Vector2.zero)
            {
                OnPan?.Invoke(delta);
            }
        }
    }

    /// <summary>WASD 방향이 바뀌었으면 OnMove를, Tab은 OnSkillTreeToggle을, F는 OnInteract를, R은 OnBossChallenge를, Q/E는 OnStageChange를 발생시킨다.</summary>
    /// <param name="keyboard">현재 키보드</param>
    private void ReadKeyboard(Keyboard keyboard)
    {
        Vector2 direction = ReadMoveDirection(keyboard);
        if (direction != moveDirection)
        {
            moveDirection = direction;
            OnMove?.Invoke(direction);
        }
        if (keyboard.tabKey.wasPressedThisFrame)
        {
            OnSkillTreeToggle?.Invoke();
        }
        if (keyboard.fKey.wasPressedThisFrame)
        {
            OnInteract?.Invoke();
        }
        if (keyboard.rKey.wasPressedThisFrame) OnBossChallenge?.Invoke();
        if (keyboard.qKey.wasPressedThisFrame) OnStageChange?.Invoke(-1);
        if (keyboard.eKey.wasPressedThisFrame) OnStageChange?.Invoke(1);
        if (keyboard.spaceKey.wasPressedThisFrame) OnBattleExit?.Invoke();
        for (int i = 0; i < SKILL_KEY_COUNT; i++)
            if (keyboard[Key.Digit1 + i].wasPressedThisFrame) OnSkillSelect?.Invoke(i);
    }

    /// <summary>눌린 WASD 키로 정규화된 방향을 만든다.</summary>
    /// <param name="keyboard">현재 키보드</param>
    /// <returns>방향 (x: D − A, y: W − S), 안 누르면 0</returns>
    private static Vector2 ReadMoveDirection(Keyboard keyboard)
    {
        float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        float y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        return new Vector2(x, y).normalized;
    }
}
