using System.Collections.Generic;
using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 보상 화면 위쪽의 부품 카드 고르기, 누르면 고른 부품을 바로 콜백으로 돌려주고 그 카드만 가운데로 키워 닫힐 때까지 남긴다 (마우스를 올린 카드는 커진다)
    public class PartCardUI : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text titleText;   // 고르라는 안내, 고르면 끈다
        [SerializeField] private List<PartCardView> cards = new List<PartCardView>();
        private readonly List<Vector3> homes = new List<Vector3>();   // 카드마다 처음 자리
        private float homeScale;                                      // 카드의 처음 크기

        [SerializeField, Min(1f)] private float hoverScale = 1.15f;          // 마우스를 올린 카드의 배율
        [SerializeField, Min(0.01f)] private float hoverDuration = 0.15f;    // 커지고 돌아오는 시간 (초)

        [SerializeField] private Image flash;                                // 고른 카드 위에서 번쩍이는 판
        [SerializeField, Min(0.01f)] private float moveDuration = 0.28f;     // 가운데로 커지며 오는 시간 (초)
        [SerializeField, Min(0.01f)] private float landDuration = 0.12f;     // 내려찍는 시간 (초)
        [SerializeField, Min(0.01f)] private float flashDuration = 0.4f;     // 번쩍임이 퍼지는 시간 (초)
        [SerializeField, Min(1f)] private float riseScale = 1.3f;            // 올 때 커지는 배율
        [SerializeField, Min(1f)] private float pickedScale = 1.12f;         // 내려찍은 뒤 배율
        private Sequence pickSequence;

        private readonly List<WagonPartData> shown = new List<WagonPartData>();
        private Action<WagonPartData> onPicked;

        /// <summary>카드의 처음 자리를 기억하고 클릭·마우스 올림을 구독한 뒤 닫아 둔다.</summary>
        private void Awake()
        {
            homeScale = cards[0].Rect.localScale.x;
            for (int i = 0; i < cards.Count; i++)
            {
                homes.Add(cards[i].Rect.localPosition);
                cards[i].Tag = i;
                cards[i].OnClicked += HandleClicked;
                cards[i].OnHoverEntered += HandleHoverEntered;
                cards[i].OnHoverExited += HandleHoverExited;
            }
            root.SetActive(false);
        }

        /// <summary>연출을 멈추고 카드 구독을 푼다.</summary>
        private void OnDestroy()
        {
            pickSequence?.Kill();
            foreach (PartCardView card in cards)
            {
                card.Rect.DOKill();
                card.OnClicked -= HandleClicked;
                card.OnHoverEntered -= HandleHoverEntered;
                card.OnHoverExited -= HandleHoverExited;
            }
        }

        /// <summary>부품 카드를 처음 자리에 그려 창을 띄운다.</summary>
        /// <param name="options">보여 줄 부품</param>
        /// <param name="picked">고르면 바로 부를 콜백</param>
        public void Show(IReadOnlyList<WagonPartData> options, Action<WagonPartData> picked)
        {
            pickSequence?.Kill();
            shown.Clear();
            shown.AddRange(options);
            onPicked = picked;
            titleText.gameObject.SetActive(true);
            flash.gameObject.SetActive(false);
            for (int i = 0; i < cards.Count; i++)
            {
                bool exists = i < shown.Count;
                cards[i].gameObject.SetActive(exists);
                if (!exists) continue;
                cards[i].Rect.DOKill();
                cards[i].Rect.localPosition = homes[i];
                cards[i].Rect.localScale = Vector3.one * homeScale;
                cards[i].SetInteractable(true);
                cards[i].Show(shown[i], string.Empty);
            }
            root.SetActive(true);
        }

        /// <summary>연출을 멈추고 창을 닫는다.</summary>
        public void Hide()
        {
            pickSequence?.Kill();
            onPicked = null;
            root.SetActive(false);
        }

        /// <summary>아직 고르기 전이면 올린 카드를 맨 위로 올리며 키운다.</summary>
        /// <param name="card">마우스를 올린 카드</param>
        private void HandleHoverEntered(PartCardView card)
        {
            if (onPicked == null) return;
            card.Rect.SetAsLastSibling();
            ScaleTo(card, homeScale * hoverScale);
        }

        /// <summary>아직 고르기 전이면 카드를 원래 크기로 되돌린다.</summary>
        /// <param name="card">마우스가 나간 카드</param>
        private void HandleHoverExited(PartCardView card)
        {
            if (onPicked != null) ScaleTo(card, homeScale);
        }

        /// <summary>카드 크기를 부드럽게 바꾼다.</summary>
        /// <param name="card">카드</param>
        /// <param name="scale">바꿀 크기</param>
        private void ScaleTo(PartCardView card, float scale)
        {
            card.Rect.DOKill();
            card.Rect.DOScale(scale, hoverDuration).SetEase(Ease.OutBack).SetUpdate(true);
        }

        /// <summary>고른 부품을 한 번만 돌려주고 고른 연출을 튼다.</summary>
        /// <param name="card">누른 카드</param>
        private void HandleClicked(PartCardView card)
        {
            if (onPicked == null) return;
            Action<WagonPartData> callback = onPicked;
            onPicked = null;
            PlayPicked(card);
            callback(shown[card.Tag]);
        }

        /// <summary>나머지 카드를 지우고 고른 카드를 가운데로 키워 내려찍은 뒤 번쩍인다.</summary>
        /// <param name="picked">고른 카드</param>
        private void PlayPicked(PartCardView picked)
        {
            foreach (PartCardView card in cards) card.Rect.DOKill();
            titleText.gameObject.SetActive(false);
            picked.Rect.SetAsLastSibling();
            pickSequence = DOTween.Sequence().SetUpdate(true);
            foreach (PartCardView card in cards)
            {
                if (card == picked || !card.gameObject.activeSelf) continue;
                pickSequence.Join(card.FadeOut(moveDuration));
                pickSequence.Join(card.Rect.DOScale(homeScale * 0.8f, moveDuration).SetEase(Ease.InQuad));
            }
            pickSequence.Join(picked.Rect.DOLocalMoveX(0f, moveDuration).SetEase(Ease.OutCubic));
            pickSequence.Join(picked.Rect.DOScale(homeScale * riseScale, moveDuration).SetEase(Ease.OutCubic));
            pickSequence.Append(picked.Rect.DOScale(homeScale * pickedScale, landDuration).SetEase(Ease.InQuad));
            pickSequence.AppendCallback(() => ShowFlash(picked));
            pickSequence.Append(flash.rectTransform.DOScale(homeScale * pickedScale * 1.35f, flashDuration).SetEase(Ease.OutCubic));
            pickSequence.Join(DOTween.To(() => flash.color.a, SetFlashAlpha, 0f, flashDuration));
        }

        /// <summary>내려찍는 순간 효과음을 내고 번쩍임을 켠다.</summary>
        /// <param name="picked">고른 카드</param>
        private void ShowFlash(PartCardView picked)
        {
            Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_RESOURCE_GET);
            flash.rectTransform.localPosition = picked.Rect.localPosition + Vector3.up * (picked.Rect.rect.height * picked.Rect.localScale.y * 0.5f);
            flash.rectTransform.localScale = picked.Rect.localScale;
            flash.transform.SetAsLastSibling();
            SetFlashAlpha(0.9f);
            flash.gameObject.SetActive(true);
        }

        /// <summary>번쩍이는 판의 투명도를 바꾼다.</summary>
        /// <param name="alpha">투명도 (0~1)</param>
        private void SetFlashAlpha(float alpha)
        {
            Color color = flash.color;
            color.a = alpha;
            flash.color = color;
        }
    }
}
