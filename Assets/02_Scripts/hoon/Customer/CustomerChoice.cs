using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Customer
{
    // 손님 대화창 안의 선택 칸(수락·거절), 조준점으로 겨누고 F로 고른다
    public class CustomerChoice : MonoBehaviour, IInteractable
    {
        private const float BLOCKED_ALPHA = 0.35f;   // 고를 수 없을 때 칸 투명도

        [SerializeField] private TMP_Text label;
        [SerializeField] private CanvasGroup group;

        private bool usable;
        private string blockedReason;

        public string PromptText => usable ? label.text : blockedReason;

        public event Action OnInteracted;

        /// <summary>칸 문구와 고를 수 있는지 정한다.</summary>
        /// <param name="text">칸 문구</param>
        /// <param name="canUse">고를 수 있는지</param>
        /// <param name="reason">고를 수 없을 때 안내 문구</param>
        public void Set(string text, bool canUse, string reason)
        {
            label.text = text;
            usable = canUse;
            blockedReason = reason;
            group.alpha = canUse ? 1f : BLOCKED_ALPHA;
        }

        /// <summary>고를 수 있으면 눌리는 연출을 하고 알린다.</summary>
        public void Interact()
        {
            if (!usable)
            {
                transform.DOKill(true);
                transform.DOShakePosition(0.25f, new Vector3(4f, 0f, 0f), 20);
                return;
            }
            transform.DOKill(true);
            transform.DOPunchScale(Vector3.one * -0.12f, 0.2f, 6);
            OnInteracted?.Invoke();
        }
    }
}
