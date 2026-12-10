using DG.Tweening;
using UnityEngine;

namespace Slots
{
    // 슬롯머신 투입구, 티켓을 넣을 수 있으면 본체에 넣고 티켓이 앞에서 톡 나타나 투입구로 쏙 빨려 들어가는 모습을 보인다
    public class SlotTicketSlot : MonoBehaviour, IInteractable
    {
        [SerializeField] private SlotMachine machine;   // 티켓을 넣을 본체

        [SerializeField] private Transform ticketVisual;   // 빨려 들어갈 티켓 스프라이트, 평소엔 꺼 둔다
        [SerializeField] private Vector3 startOffset = new Vector3(0f, 0f, -0.3f);   // 티켓이 나타날 위치 (투입구 기준 로컬)
        [SerializeField, Min(0f)] private float popDuration = 0.15f;
        [SerializeField, Min(0f)] private float insertDuration = 0.35f;

        private Vector3 visualScale;   // 티켓 스프라이트 원래 크기

        public string PromptText => machine.HasTicket ? "티켓이 들어 있음" : machine.CanInsert ? "티켓 넣기" : "티켓 없음";

        /// <summary>티켓 스프라이트 크기를 기억하고 숨긴다.</summary>
        private void Awake()
        {
            visualScale = ticketVisual.localScale;
            ticketVisual.gameObject.SetActive(false);
        }

        /// <summary>꺼질 때 남은 동작을 멈추고 티켓을 숨긴다.</summary>
        private void OnDisable()
        {
            ticketVisual.DOKill();
            ticketVisual.gameObject.SetActive(false);
        }

        /// <summary>본체가 티켓을 받으면 넣는 모습을 보인다.</summary>
        public void Interact()
        {
            if (!machine.TryInsertTicket()) return;
            PlayInsert();
        }

        /// <summary>티켓이 앞에서 톡 나타났다가 투입구로 빨려 들어가며 작아진다.</summary>
        private void PlayInsert()
        {
            ticketVisual.DOKill();
            ticketVisual.gameObject.SetActive(true);
            ticketVisual.localPosition = startOffset;
            ticketVisual.localScale = Vector3.zero;
            DOTween.Sequence()
                .Append(ticketVisual.DOScale(visualScale, popDuration).SetEase(Ease.OutBack))
                .Append(ticketVisual.DOLocalMove(Vector3.zero, insertDuration).SetEase(Ease.InBack))
                .Join(ticketVisual.DOScale(visualScale * 0.3f, insertDuration).SetEase(Ease.InQuad))
                .OnComplete(() => ticketVisual.gameObject.SetActive(false))
                .SetTarget(ticketVisual);
        }
    }
}
