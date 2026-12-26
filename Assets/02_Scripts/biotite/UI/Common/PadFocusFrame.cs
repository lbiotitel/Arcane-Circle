using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UISystem
{
    // 패드로 고른 버튼을 감싸는 테두리, Bootstrap 캔버스 맨 위에 하나만 두고 모든 화면이 함께 쓴다
    public class PadFocusFrame : MonoBehaviour
    {
        [SerializeField] private Image frame;
        [SerializeField, Min(0f)] private float padding = 8f;   // 버튼 밖으로 나오는 폭 (UI 단위)

        private readonly Vector3[] corners = new Vector3[4];

        /// <summary>마우스를 쓰는 동안은 방향·확인이 버튼을 누르지 않게 막는다.</summary>
        private void Update()
        {
            if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = Managers.Input.IsPad;
        }

        /// <summary>고른 버튼에 맞춰 테두리를 옮기고, 고른 것이 없으면 숨긴다.</summary>
        private void LateUpdate()
        {
            GameObject selected = Managers.Input.IsPad && EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            frame.enabled = selected != null && selected.activeInHierarchy;
            if (!frame.enabled) return;
            ((RectTransform)selected.transform).GetWorldCorners(corners);
            RectTransform rect = frame.rectTransform;
            rect.position = (corners[0] + corners[2]) * 0.5f;
            rect.sizeDelta = (Vector2)(corners[2] - corners[0]) / rect.lossyScale.x + Vector2.one * (padding * 2f);
        }
    }
}
