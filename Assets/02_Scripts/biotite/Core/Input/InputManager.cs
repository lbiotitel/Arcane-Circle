using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace GameInput
{
    // 패드 버튼의 쓰임 (입력 액션 Pad 맵의 액션 이름과 같다)
    public enum EPadButton
    {
        Confirm,        // A: 들기·놓기·계약
        Turn,           // X: 회전·꺼내기·바로 사기
        Lock,           // Y: 상점 잠금
        PreviousZone,   // LB: 앞의 곳으로·대결 느리게
        NextZone,       // RB: 다음 곳으로·대결 빠르게
        Reroll,         // LT: 상점 다시 뽑기
        Depart,         // RT 길게: 매칭
    }

    // 게임 전체 입력: 마지막으로 쓴 장치가 마우스인지 패드인지 가리고, 패드 버튼·방향·스크롤을 읽어 준다
    public class InputManager
    {
        private const string PAD_MAP = "Pad";
        private const string MOVE_ACTION = "Move";
        private const string SCROLL_ACTION = "Scroll";

        private const float MOUSE_THRESHOLD = 6f;    // 마우스를 썼다고 보는 한 프레임 이동 (화면 픽셀)
        private const float STICK_THRESHOLD = 0.5f;  // 방향으로 보는 스틱 기울기

        private const float REPEAT_DELAY = 0.35f;    // 방향을 누르고 있을 때 되풀이하기까지 (초)
        private const float REPEAT_RATE = 0.1f;      // 되풀이 간격 (초)
        private Vector2Int heldDirection;
        private float nextRepeat;

        private readonly InputAction moveAction;
        private readonly InputAction scrollAction;
        private readonly InputAction[] buttonActions;   // EPadButton 순서

        private bool isJustChanged;   // 이번 프레임에 장치가 바뀌었는지, 바꾼 버튼은 동작시키지 않는다

        public bool IsPad { get; private set; }          // 마지막으로 쓴 장치가 패드인지
        public Vector2Int Move { get; private set; }     // 이번 프레임에 옮길 방향 (위가 +y), 누르고 있으면 되풀이
        public float Scroll => IsPad ? scrollAction.ReadValue<Vector2>().y : 0f;   // 오른쪽 스틱 위아래 (-1~1)

        public event Action OnDeviceChanged;

        /// <summary>패드 액션을 찾아 켜고, 마우스 없이 패드만 있으면 패드로 시작한다.</summary>
        /// <param name="actions">프로젝트 입력 액션</param>
        public InputManager(InputActionAsset actions)
        {
            InputActionMap map = actions.FindActionMap(PAD_MAP, true);
            moveAction = map.FindAction(MOVE_ACTION, true);
            scrollAction = map.FindAction(SCROLL_ACTION, true);
            string[] names = Enum.GetNames(typeof(EPadButton));
            buttonActions = new InputAction[names.Length];
            for (int i = 0; i < names.Length; i++) buttonActions[i] = map.FindAction(names[i], true);
            map.Enable();
            IsPad = Mouse.current == null && Gamepad.current != null;
        }

        #region 매 프레임

        /// <summary>쓰는 장치와 패드 방향을 갱신한다 (Managers가 다른 것보다 먼저 부른다).</summary>
        public void Tick()
        {
            isJustChanged = false;
            if (IsPad && (Gamepad.current == null || IsMouseUsed())) SetPad(false);
            else if (!IsPad && IsPadUsed()) SetPad(true);
            Move = ReadMove();
        }

        /// <summary>쓰는 장치를 바꾸고 커서를 숨기거나 보인 뒤 알린다.</summary>
        /// <param name="isPad">패드인지</param>
        private void SetPad(bool isPad)
        {
            IsPad = isPad;
            isJustChanged = true;
            Cursor.visible = !isPad;
            OnDeviceChanged?.Invoke();
        }

        /// <summary>누른 방향을 처음 한 번, 그 뒤로는 간격마다 돌려준다.</summary>
        /// <returns>옮길 방향, 없으면 0</returns>
        private Vector2Int ReadMove()
        {
            Vector2 value = IsPad ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            Vector2Int direction = Vector2Int.zero;
            if (value.magnitude >= STICK_THRESHOLD) direction = Mathf.Abs(value.x) > Mathf.Abs(value.y) ? new Vector2Int((int)Mathf.Sign(value.x), 0) : new Vector2Int(0, (int)Mathf.Sign(value.y));
            bool isNew = direction != heldDirection;
            heldDirection = direction;
            if (direction == Vector2Int.zero || !isNew && Time.unscaledTime < nextRepeat) return Vector2Int.zero;
            nextRepeat = Time.unscaledTime + (isNew ? REPEAT_DELAY : REPEAT_RATE);
            return isJustChanged ? Vector2Int.zero : direction;
        }

        #endregion

        #region 버튼과 장치 읽기

        /// <summary>패드 버튼이 이번 프레임에 눌렸는지 본다 (장치를 바꾼 누름은 뺀다).</summary>
        /// <param name="button">버튼의 쓰임</param>
        /// <returns>눌렸는지</returns>
        public bool WasPressed(EPadButton button)
        {
            return IsPad && !isJustChanged && buttonActions[(int)button].WasPerformedThisFrame();
        }

        /// <summary>마우스를 눌렀거나 떨림보다 크게 움직였는지 본다.</summary>
        /// <returns>썼는지</returns>
        private static bool IsMouseUsed()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return false;
            return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.delta.ReadValue().magnitude > MOUSE_THRESHOLD;
        }

        /// <summary>패드의 버튼이나 스틱을 눌렀는지 본다 (스틱 쏠림은 누름으로 치지 않는다).</summary>
        /// <returns>썼는지</returns>
        private static bool IsPadUsed()
        {
            Gamepad pad = Gamepad.current;
            if (pad == null) return false;
            foreach (InputControl control in pad.allControls) if (control is ButtonControl button && button.wasPressedThisFrame) return true;
            return false;
        }

        #endregion
    }
}
