using System;
using System.Text.RegularExpressions;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UISystem
{
    // 칙령 두루마리 한 장: 펼쳐지고, 마우스를 올리면 떠오르고, 고르면 인장이 찍힌다
    public class EdictCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float UNROLL_SECONDS = 0.35f;
        private const float HOVER_LIFT = 14f;          // 마우스를 올렸을 때 떠오르는 높이 (UI 단위)
        private const float HOVER_SECONDS = 0.12f;
        private const float STAMP_SECONDS = 0.16f;     // 인장이 내려와 찍히는 시간 (초)
        private const float STAMP_SCALE = 2.4f;        // 찍히기 전 인장 크기 배율
        private const float STAMP_SHAKE = 8f;          // 찍힐 때 두루마리가 눌리는 거리 (UI 단위)
        private const float FADED_ALPHA = 0.25f;       // 고르지 않은 두루마리의 진하기
        private const float FADE_SECONDS = 0.2f;

        [SerializeField] private Button button;        // 움직이지 않는 누름 자리
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text effectText;

        [SerializeField] private RectTransform body;   // 떠오르는 두루마리 전체
        [SerializeField] private CanvasGroup bodyGroup;
        [SerializeField] private RectTransform paperMask;   // 종이를 가리는 칸, 높이가 펼쳐진 길이
        [SerializeField] private float paperHeight = 432f;  // 다 펼친 종이 길이 (UI 단위)
        [SerializeField] private RectTransform seal;

        private Tween moveTween;    // 펼치기와 인장
        private Tween hoverTween;

        public event Action OnClicked;

        /// <summary>버튼을 잇는다.</summary>
        private void Awake()
        {
            button.onClick.AddListener(HandleClicked);
        }

        /// <summary>버튼을 풀고 연출을 멈춘다.</summary>
        private void OnDestroy()
        {
            button.onClick.RemoveListener(HandleClicked);
            Stop();
        }

        /// <summary>글을 바꾸고 말린 두루마리를 펼친다.</summary>
        /// <param name="title">이름</param>
        /// <param name="effect">효과</param>
        /// <param name="delay">펼치기 전에 기다릴 시간 (초)</param>
        public void Open(string title, string effect, float delay)
        {
            Stop();
            nameText.text = title;
            effectText.text = Regex.Replace(effect, @"\S+", "<nobr>$0</nobr>");   // 낱말 중간에서 줄이 끊기지 않게 한다
            seal.gameObject.SetActive(false);
            bodyGroup.alpha = 1f;
            body.anchoredPosition = Vector2.zero;
            button.interactable = true;
            SetPaperHeight(0f);
            moveTween = DOTween.To(() => paperMask.sizeDelta.y, SetPaperHeight, paperHeight, UNROLL_SECONDS).SetDelay(delay).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        /// <summary>더 누르지 못하게 하고 인장을 찍는다.</summary>
        /// <param name="onStamped">인장이 닿은 순간 부를 콜백</param>
        public void Stamp(Action onStamped)
        {
            Lock();
            seal.gameObject.SetActive(true);
            seal.localScale = Vector3.one * STAMP_SCALE;
            moveTween = DOTween.Sequence().SetUpdate(true)
                .Append(seal.DOScale(1f, STAMP_SECONDS).SetEase(Ease.InQuad))
                .AppendCallback(() => onStamped())
                .Append(body.DOPunchPosition(Vector3.down * STAMP_SHAKE, FADE_SECONDS));
        }

        /// <summary>더 누르지 못하게 하고 흐리게 한다.</summary>
        public void Fade()
        {
            Lock();
            moveTween = DOTween.To(() => bodyGroup.alpha, alpha => bodyGroup.alpha = alpha, FADED_ALPHA, FADE_SECONDS).SetUpdate(true);
        }

        /// <summary>마우스를 올리면 떠오른다.</summary>
        /// <param name="eventData">마우스 정보</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button.interactable) Lift(HOVER_LIFT);
        }

        /// <summary>마우스가 나가면 내려온다.</summary>
        /// <param name="eventData">마우스 정보</param>
        public void OnPointerExit(PointerEventData eventData)
        {
            if (button.interactable) Lift(0f);
        }

        /// <summary>두루마리를 그 높이로 옮긴다.</summary>
        /// <param name="height">높이 (UI 단위)</param>
        private void Lift(float height)
        {
            hoverTween?.Kill();
            hoverTween = DOTween.To(() => body.anchoredPosition, position => body.anchoredPosition = position, Vector2.up * height, HOVER_SECONDS).SetUpdate(true);
        }

        /// <summary>누르지 못하게 하고 종이를 다 펼친다.</summary>
        private void Lock()
        {
            Stop();
            button.interactable = false;
            SetPaperHeight(paperHeight);
        }

        /// <summary>종이가 펼쳐진 길이를 바꾼다.</summary>
        /// <param name="height">길이 (UI 단위)</param>
        private void SetPaperHeight(float height)
        {
            paperMask.sizeDelta = new Vector2(paperMask.sizeDelta.x, height);
        }

        /// <summary>하던 연출을 멈춘다.</summary>
        private void Stop()
        {
            moveTween?.Kill();
            hoverTween?.Kill();
        }

        /// <summary>눌렸다고 알린다.</summary>
        private void HandleClicked()
        {
            OnClicked?.Invoke();
        }
    }
}
