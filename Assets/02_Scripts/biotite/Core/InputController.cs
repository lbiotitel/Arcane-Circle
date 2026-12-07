using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 마우스 입력을 읽어 휠·중간 버튼 드래그를 이벤트로 알린다
public class InputController : MonoBehaviour
{
    public event Action<float, Vector2> OnZoom;   // (휠 방향 +1/-1, 포인터 화면 좌표)
    public event Action<Vector2> OnPan;           // 중간 버튼을 누른 채 움직인 양 (화면 픽셀)

    /// <summary>매 프레임 휠과 중간 버튼 드래그를 읽어 이벤트를 발생시킨다.</summary>
    private void Update()
    {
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
