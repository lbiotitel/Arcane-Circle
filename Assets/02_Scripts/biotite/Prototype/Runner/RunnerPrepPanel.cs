using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Prototype.Runner
{
    // 출발 준비·부품 붙이기 창, 마차 조립 창을 담고 제목·버튼 글자를 바꾸며 켜고 끄고 버튼을 이벤트로 내보낸다 (RunnerController가 직접 부른다)
    public class RunnerPrepPanel : MonoBehaviour
    {
        [SerializeField] private Button departButton;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text buttonText;

        public event Action OnDepartClicked;

        /// <summary>출발 버튼을 구독한다.</summary>
        private void Awake()
        {
            departButton.onClick.AddListener(HandleDepartClicked);
        }

        /// <summary>출발 버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            departButton.onClick.RemoveListener(HandleDepartClicked);
        }

        /// <summary>제목과 버튼 글자를 바꿔 창을 띄운다.</summary>
        /// <param name="title">창 제목</param>
        /// <param name="button">버튼 글자</param>
        public void Show(string title, string button)
        {
            titleText.text = title;
            buttonText.text = button;
            gameObject.SetActive(true);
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
    }
}
