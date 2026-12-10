using System;
using DG.Tweening;
using UnityEngine;

namespace Slots
{
    // 슬롯머신 레버, 티켓이 들어 있으면 당겨졌다가 말랑하게 튕겨 돌아오고 끝까지 내려간 순간 알린다, 없으면 덜컹 흔들리기만 한다
    public class SlotLever : MonoBehaviour, IInteractable
    {
        [SerializeField] private SlotMachine machine;   // 당길 수 있는지 물어볼 본체

        [SerializeField] private float pullAngle = -70f;         // 당길 때 X축으로 내려가는 각도 (음수 = 앞쪽으로)
        [SerializeField, Min(0f)] private float pullDuration = 0.18f;
        [SerializeField, Min(0f)] private float returnDuration = 0.6f;   // 튕기며 제자리로 돌아오는 시간
        [SerializeField] private Vector3 lockedShake = new Vector3(8f, 0f, 0f);   // 티켓이 없을 때 덜컹 흔들리는 각도

        private Vector3 baseEuler;   // 제자리 각도
        private bool pulling;        // 당기는 중이라 다시 못 당기는지

        public string PromptText => machine.HasTicket ? "레버 당기기" : "티켓을 먼저 넣으세요";

        public event Action OnPulled;   // 끝까지 당겨졌을 때

        /// <summary>제자리 각도를 기억한다.</summary>
        private void Awake()
        {
            baseEuler = transform.localEulerAngles;
        }

        /// <summary>꺼질 때 남은 동작을 멈추고 제자리로 돌린다.</summary>
        private void OnDisable()
        {
            transform.DOKill();
            transform.localEulerAngles = baseEuler;
            pulling = false;
        }

        /// <summary>당길 수 있으면 당기고, 아니면 덜컹 흔든다.</summary>
        public void Interact()
        {
            if (pulling) return;
            if (!machine.CanPull)
            {
                transform.DOComplete();
                transform.DOPunchRotation(lockedShake, 0.3f, 8, 0.5f);
                return;
            }
            Pull();
        }

        /// <summary>끝까지 당겨 알린 뒤 말랑하게 튕기며 제자리로 돌아온다.</summary>
        private void Pull()
        {
            pulling = true;
            transform.DOKill();
            transform.localEulerAngles = baseEuler;
            DOTween.Sequence()
                .Append(transform.DOLocalRotate(baseEuler + Vector3.right * pullAngle, pullDuration).SetEase(Ease.InQuad))
                .AppendCallback(() => OnPulled?.Invoke())
                .Append(transform.DOLocalRotate(baseEuler, returnDuration).SetEase(Ease.OutElastic))
                .OnComplete(() => pulling = false)
                .SetTarget(transform);
        }
    }
}
