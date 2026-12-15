using System;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace UISystem
{
    // 출발 준비·부품 붙이기 창, 마차 조립 창을 담고 버튼 글자를 바꾸며 켜고 끄고 버튼을 이벤트로 내보낸다 (RunnerController가 직접 부른다)
    public class RunnerPrepPanel : MonoBehaviour
    {
        [SerializeField] private Button departButton;
        [SerializeField] private TMP_Text buttonText;

        [SerializeField] private Button rerollButton;   // 다른 적으로 바꾸기
        [SerializeField] private TMP_Text rerollText;

        public event Action OnDepartClicked;
        public event Action OnRerollClicked;

        /// <summary>버튼들을 구독한다.</summary>
        private void Awake()
        {
            departButton.onClick.AddListener(HandleDepartClicked);
            rerollButton.onClick.AddListener(HandleRerollClicked);
        }

        /// <summary>버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            departButton.onClick.RemoveListener(HandleDepartClicked);
            rerollButton.onClick.RemoveListener(HandleRerollClicked);
        }

        /// <summary>출발 버튼 글자를 바꿔 창을 띄운다.</summary>
        /// <param name="button">버튼 글자</param>
        public void Show(string button)
        {
            buttonText.text = button;
            gameObject.SetActive(true);
        }

        /// <summary>적 바꾸기 버튼을 그린다.</summary>
        /// <param name="shown">보일지</param>
        /// <param name="text">버튼 글자</param>
        /// <param name="affordable">골드가 되는지 (안 되면 못 누른다)</param>
        public void SetReroll(bool shown, string text, bool affordable)
        {
            rerollButton.gameObject.SetActive(shown);
            rerollText.text = text;
            rerollButton.interactable = affordable;
        }

        /// <summary>창을 닫는다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>출발을 알린다.</summary>
        private void HandleDepartClicked()
        {
            OnDepartClicked?.Invoke();
        }

        /// <summary>적 바꾸기를 알린다.</summary>
        private void HandleRerollClicked()
        {
            OnRerollClicked?.Invoke();
        }
    }
}
