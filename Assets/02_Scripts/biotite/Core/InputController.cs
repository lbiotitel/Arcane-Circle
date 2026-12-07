using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 키보드·마우스 입력을 읽어 스킬 트리 토글, 휠, 중간 버튼 드래그를 이벤트로 알린다
public class InputController : MonoBehaviour
{
    public event Action<float, Vector2> OnZoom;   // (휠 방향 +1/-1, 포인터 화면 좌표)
    public event Action<Vector2> OnPan;           // 중간 버튼을 누른 채 움직인 양 (화면 픽셀)
    public event Action OnSkillTreeToggle;        // Tab 키를 누름

    /// <summary>매 프레임 Tab 키, 휠, 중간 버튼 드래그를 읽어 이벤트를 발생시킨다.</summary>
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
        {
            OnSkillTreeToggle?.Invoke();
        }
        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }
        float scroll = mouse.scroll.ReadValue().y;
        if (scroll != 0f)
        {
            OnZoom?.Invoke(Mathf.Sign(scroll), mouse.position.ReadValue());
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
}
