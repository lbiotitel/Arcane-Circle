using DG.Tweening;
using UnityEngine;

namespace UISystem
{
    // 러너 화면 나누기, 오른쪽 옆 패널을 밀어 넣거나 빼며 그만큼 카메라 뷰포트와 HUD 영역을 넓히거나 좁힌다
    public class RunScreenLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform sidePanel;    // 오른쪽 재화·짐 더미 패널
        [SerializeField] private RectTransform screenArea;   // 카메라 위에 그리는 HUD 묶음
        [SerializeField] private Camera view;
        [SerializeField, Range(0.05f, 0.5f)] private float panelWidth = 0.25f;   // 패널 너비 (화면 비율)
        [SerializeField, Min(0.01f)] private float duration = 0.35f;            // 밀어 넣고 빼는 시간 (초)
        private float shown = 1f;   // 패널이 나온 정도 (0 = 숨김, 1 = 다 나옴)
        private Tween slide;

        /// <summary>트윈을 멈춘다.</summary>
        private void OnDestroy()
        {
            slide?.Kill();
        }

        /// <summary>옆 패널을 밀어 넣거나 빼고 화면 영역을 함께 맞춘다.</summary>
        /// <param name="visible">패널을 보일지</param>
        public void SetSidePanelShown(bool visible)
        {
            slide?.Kill();
            slide = DOTween.To(() => shown, Apply, visible ? 1f : 0f, duration).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        /// <summary>패널이 나온 정도에 맞춰 패널 앵커·HUD 영역·카메라 뷰포트를 바꾼다.</summary>
        /// <param name="value">나온 정도 (0~1)</param>
        private void Apply(float value)
        {
            shown = value;
            float split = 1f - panelWidth * value;
            screenArea.anchorMax = new Vector2(split, 1f);
            sidePanel.anchorMin = new Vector2(split, 0f);
            sidePanel.anchorMax = new Vector2(split + panelWidth, 1f);
            view.rect = new Rect(0f, 0f, split, 1f);
        }
    }
}
