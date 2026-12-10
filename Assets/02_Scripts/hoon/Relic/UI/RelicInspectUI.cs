using Shop;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Relics.UI
{
    // 진열장 유물 살펴보기 View, 그 유물만 크게 띄우고 마우스 드래그로 돌린다
    public class RelicInspectUI : UIBase
    {
        [SerializeField] private RawImage modelImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private TMP_Text effectText;
        [SerializeField] private float rotateSpeed = 0.4f;   // 드래그 1픽셀당 회전 각도
        [SerializeField] private int resolution = 1024;

        private RelicPreviewStage stage;
        private int openedFrame;   // 연 프레임의 F로 바로 닫히지 않게 기억

        /// <summary>유물을 크게 띄우고 이름·등급·효과를 채운다.</summary>
        /// <param name="relic">살펴볼 유물</param>
        public void Show(RelicData relic)
        {
            if (stage == null)
            {
                stage = RelicPreviewStage.Create(resolution);
                modelImage.texture = stage.Texture;
            }
            stage.gameObject.SetActive(true);
            stage.Show(relic);
            Color color = ShopFormat.GradeColor(relic.Grade);
            nameText.text = relic.DisplayName;
            nameText.color = color;
            gradeText.text = GradeStyle.GetName(relic.Grade);
            gradeText.color = color;
            effectText.text = relic.DescribeEffects();
            openedFrame = Time.frameCount;
        }

        /// <summary>왼쪽 버튼을 누른 채 끌면 돌린다.</summary>
        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (stage != null && mouse != null && mouse.leftButton.isPressed)
            {
                stage.Rotate(mouse.delta.ReadValue() * rotateSpeed);
            }
        }

        /// <summary>F나 Esc를 누르면 닫는다 (연 프레임은 제외).</summary>
        private void LateUpdate()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || Time.frameCount == openedFrame)
            {
                return;
            }
            if (keyboard.fKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseSelf();
            }
        }

        /// <summary>닫힐 때 무대를 끈다.</summary>
        protected override void OnClose()
        {
            if (stage != null)
            {
                stage.gameObject.SetActive(false);
            }
        }

        /// <summary>풀에서 파괴될 때 무대도 지운다.</summary>
        private void OnDestroy()
        {
            if (stage != null)
            {
                Destroy(stage.gameObject);
            }
        }
    }
}
