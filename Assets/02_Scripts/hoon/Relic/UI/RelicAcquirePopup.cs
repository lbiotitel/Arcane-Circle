using System;
using DG.Tweening;
using Shop;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Relics.UI
{
    // 유물 획득 연출 View, 배너·빛살·자전하는 모델·설명을 보여 주고 F를 누르면 OnConfirm을 알린다
    public class RelicAcquirePopup : UIBase
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform banner;
        [SerializeField] private RectTransform rays;
        [SerializeField] private Image raysImage;
        [SerializeField] private RawImage modelImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text effectText;
        [SerializeField] private CanvasGroup details;        // 이름·효과 묶음
        [SerializeField] private CanvasGroup confirmPrompt;  // "F 확인"
        [SerializeField] private float confirmDelay = 0.8f;  // 이 시간 전의 F는 무시 (초)
        [SerializeField] private float raySpeed = 25f;       // 빛살 초당 회전 각도
        [SerializeField] private float spinSpeed = 45f;      // 모델 초당 자전 각도
        [SerializeField] private int resolution = 512;

        private RelicPreviewStage stage;
        private Sequence sequence;
        private float shownAt;
        private Vector2 bannerHome;   // 배너가 내려와 멈출 위치

        public event Action OnConfirm;

        /// <summary>유물을 보여 주고 등장 연출을 처음부터 재생한다.</summary>
        /// <param name="relic">얻은 유물</param>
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
            raysImage.color = new Color(color.r, color.g, color.b, raysImage.color.a);
            effectText.text = relic.DescribeEffects();
            shownAt = Time.unscaledTime;
            PlayIntro();
        }

        /// <summary>배너 제자리를 기억한다.</summary>
        private void Awake()
        {
            bannerHome = banner.anchoredPosition;
        }

        /// <summary>빛살과 모델을 돌린다.</summary>
        private void Update()
        {
            rays.Rotate(0f, 0f, -raySpeed * Time.unscaledDeltaTime);
            stage?.Rotate(new Vector2(spinSpeed * Time.unscaledDeltaTime, 0f));
        }

        /// <summary>대기 시간이 지난 뒤 F를 누르면 확인을 알린다. 같은 F가 상호작용으로 다시 들어가지 않게 LateUpdate에서 처리한다.</summary>
        private void LateUpdate()
        {
            if (Time.unscaledTime - shownAt < confirmDelay || Keyboard.current == null || !Keyboard.current.fKey.wasPressedThisFrame)
            {
                return;
            }
            OnConfirm?.Invoke();
        }

        /// <summary>닫힐 때 연출을 멈추고 무대를 끈다.</summary>
        protected override void OnClose()
        {
            sequence?.Kill();
            if (stage != null)
            {
                stage.gameObject.SetActive(false);
            }
        }

        /// <summary>풀에서 파괴될 때 무대도 지운다.</summary>
        private void OnDestroy()
        {
            sequence?.Kill();
            if (stage != null)
            {
                Destroy(stage.gameObject);
            }
        }

        /// <summary>배경 → 배너 → 모델 팝인 → 설명 → 확인 안내 순으로 나타나게 한다.</summary>
        private void PlayIntro()
        {
            sequence?.Kill();
            group.alpha = 0f;
            details.alpha = 0f;
            confirmPrompt.alpha = 0f;
            banner.anchoredPosition = bannerHome + new Vector2(0f, 120f);
            modelImage.rectTransform.localScale = Vector3.zero;
            rays.localScale = Vector3.one * 0.3f;

            sequence = DOTween.Sequence().SetUpdate(true)
                .Append(Fade(group, 0.2f))
                .Join(DOTween.To(() => banner.anchoredPosition, value => banner.anchoredPosition = value, bannerHome, 0.35f).SetEase(Ease.OutBack))
                .Insert(0.2f, modelImage.rectTransform.DOScale(1f, 0.45f).SetEase(Ease.OutBack, 2f))
                .Insert(0.2f, rays.DOScale(1f, 0.5f).SetEase(Ease.OutCubic))
                .Insert(0.5f, Fade(details, 0.3f))
                .Insert(confirmDelay, Fade(confirmPrompt, 0.3f));
        }

        /// <summary>CanvasGroup을 1까지 밝히는 트윈을 만든다 (DOTween UI 모듈 없이).</summary>
        /// <param name="target">밝힐 그룹</param>
        /// <param name="duration">걸리는 시간 (초)</param>
        /// <returns>만든 트윈</returns>
        private static Tween Fade(CanvasGroup target, float duration)
        {
            return DOTween.To(() => target.alpha, value => target.alpha = value, 1f, duration);
        }
    }
}
