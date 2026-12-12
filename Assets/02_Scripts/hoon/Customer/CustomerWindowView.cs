using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Customer
{
    // 손님 창구 월드 UI: 요청 대화창(문구·수락·거절 칸)과 손님 수 표지판을 그린다
    public class CustomerWindowView : MonoBehaviour
    {
        [SerializeField] private Transform dialog;              // 대화창 캔버스, 닫혀 있으면 꺼 둔다
        [SerializeField] private TMP_Text message;
        [SerializeField] private CustomerChoice acceptChoice;
        [SerializeField] private CustomerChoice declineChoice;
        [SerializeField] private TMP_Text signLabel;            // 창구 옆 표지판 글자
        [SerializeField] private float popDuration = 0.25f;

        private Vector3 dialogScale;
        private string acceptLabel;
        private string acceptBlockedReason;

        public event Action OnAcceptSelected;
        public event Action OnDeclineSelected;

        /// <summary>대화창 원래 크기를 기억해 숨기고 선택 칸을 구독한다.</summary>
        private void Awake()
        {
            dialogScale = dialog.localScale;
            dialog.gameObject.SetActive(false);
            acceptChoice.OnInteracted += HandleAcceptInteracted;
            declineChoice.OnInteracted += HandleDeclineInteracted;
        }

        /// <summary>선택 칸 구독을 해제한다.</summary>
        private void OnDestroy()
        {
            acceptChoice.OnInteracted -= HandleAcceptInteracted;
            declineChoice.OnInteracted -= HandleDeclineInteracted;
        }

        /// <summary>요청 문구와 선택 칸을 채워 대화창을 튀어나오게 연다.</summary>
        /// <param name="text">요청 문구</param>
        /// <param name="accept">수락 칸 문구</param>
        /// <param name="decline">거절 칸 문구</param>
        /// <param name="canAccept">수락할 수 있는지</param>
        /// <param name="blockedReason">수락할 수 없을 때 안내 문구</param>
        public void ShowRequest(string text, string accept, string decline, bool canAccept, string blockedReason)
        {
            message.text = text;
            acceptLabel = accept;
            acceptBlockedReason = blockedReason;
            acceptChoice.Set(accept, canAccept, blockedReason);
            declineChoice.Set(decline, true, decline);
            dialog.DOKill();
            dialog.gameObject.SetActive(true);
            dialog.localScale = dialogScale * 0.6f;
            dialog.DOScale(dialogScale, popDuration).SetEase(Ease.OutBack);
        }

        /// <summary>연출 없이 수락 칸의 고를 수 있는지만 바꾼다.</summary>
        /// <param name="canAccept">수락할 수 있는지</param>
        public void SetAcceptable(bool canAccept)
        {
            acceptChoice.Set(acceptLabel, canAccept, acceptBlockedReason);
        }

        /// <summary>대화창을 줄이며 닫는다.</summary>
        public void HideRequest()
        {
            dialog.DOKill();
            dialog.DOScale(dialogScale * 0.6f, popDuration * 0.6f).SetEase(Ease.InBack).OnComplete(() => dialog.gameObject.SetActive(false));
        }

        /// <summary>표지판에 남은 손님 수나 영업 종료를 보여 준다.</summary>
        /// <param name="remaining">남은 손님 수</param>
        /// <param name="total">하루 손님 수</param>
        /// <param name="open">영업 중인지</param>
        public void ShowQueue(int remaining, int total, bool open)
        {
            signLabel.text = open ? $"오늘 손님\n{remaining} / {total}" : "영업 종료";
        }

        /// <summary>수락 칸 선택을 알린다.</summary>
        private void HandleAcceptInteracted()
        {
            OnAcceptSelected?.Invoke();
        }

        /// <summary>거절 칸 선택을 알린다.</summary>
        private void HandleDeclineInteracted()
        {
            OnDeclineSelected?.Invoke();
        }
    }
}
