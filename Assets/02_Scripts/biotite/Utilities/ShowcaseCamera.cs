using UnityEngine;
using UnityEngine.InputSystem;

namespace CastleSystem
{
    // 모델 씬 카메라: WASD로 바닥 위를 움직이고 마우스 휠로 다가가거나 물러난다
    public class ShowcaseCamera : MonoBehaviour
    {
        private const float SPEED_HEIGHT = 20f;   // 이 높이에서 moveSpeed로 움직인다 (m)

        [SerializeField, Min(0f)] private float moveSpeed = 15f;      // 초당 이동 (m)
        [SerializeField, Min(1f)] private float fastMultiplier = 3f;  // Shift를 누를 때 배율

        [SerializeField, Min(0f)] private float zoomStep = 4f;        // 휠 한 칸당 높이 변화 (m)
        [SerializeField, Min(0.1f)] private float minHeight = 4f;
        [SerializeField, Min(0.1f)] private float maxHeight = 80f;

        /// <summary>매 프레임 이동과 확대·축소를 처리한다.</summary>
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard != null) Move(keyboard);
            if (mouse != null) Zoom(mouse.scroll.ReadValue().y);
        }

        /// <summary>WASD로 높이를 유지한 채 바닥 위를 움직인다, 높을수록 빠르다.</summary>
        /// <param name="keyboard">키보드</param>
        private void Move(Keyboard keyboard)
        {
            Vector2 input = Vector2.zero;
            if (keyboard.wKey.isPressed) input.y += 1f;
            if (keyboard.sKey.isPressed) input.y -= 1f;
            if (keyboard.dKey.isPressed) input.x += 1f;
            if (keyboard.aKey.isPressed) input.x -= 1f;
            if (input == Vector2.zero) return;
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
            float speed = moveSpeed * Mathf.Max(0.2f, transform.position.y / SPEED_HEIGHT);
            if (keyboard.leftShiftKey.isPressed) speed *= fastMultiplier;
            transform.position += (forward * input.y + right * input.x).normalized * speed * Time.deltaTime;
        }

        /// <summary>보는 방향으로 다가가거나 물러나되 높이를 범위 안에 둔다.</summary>
        /// <param name="scroll">휠 값, 위로 굴리면 양수</param>
        private void Zoom(float scroll)
        {
            if (Mathf.Approximately(scroll, 0f)) return;
            float down = -transform.forward.y;
            if (down < 0.01f) return;
            float height = Mathf.Clamp(transform.position.y - Mathf.Sign(scroll) * zoomStep, minHeight, maxHeight);
            transform.position += transform.forward * ((transform.position.y - height) / down);
        }
    }
}
