using System;
using DG.Tweening;
using UnityEngine;

namespace Customer
{
    // 창구 카운터의 탁상 벨, F로 누르면 다음 손님을 부르라고 알린다
    public class CustomerBell : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform model;            // 누를 때 눌리는 연출을 줄 모델
        [SerializeField] private string sfxKey;              // 벨 효과음 키, 비우면 소리 없음

        public string PromptText => "손님 부르기";

        public event Action OnInteracted;

        /// <summary>눌리는 연출과 효과음을 내고 알린다.</summary>
        public void Interact()
        {
            model.DOKill(true);
            model.DOPunchScale(new Vector3(0.15f, -0.25f, 0.15f), 0.25f, 6);
            if (!string.IsNullOrEmpty(sfxKey))
            {
                Managers.Audio.PlaySfx(sfxKey);
            }
            OnInteracted?.Invoke();
        }
    }
}
