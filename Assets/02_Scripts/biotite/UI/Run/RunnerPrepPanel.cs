using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 출발 준비·기물 붙이기 창, 매칭 버튼을 이벤트로 내보낸다 (PrepState가 직접 부른다)
    public class RunnerPrepPanel : MonoBehaviour
    {
        [SerializeField] private Button departButton;
        [SerializeField] private TMP_Text buttonText;

        public event Action OnDepartClicked;

        /// <summary>버튼을 구독한다.</summary>
        private void Awake()
        {
            departButton.onClick.AddListener(HandleDepartClicked);
        }

        /// <summary>버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            departButton.onClick.RemoveListener(HandleDepartClicked);
        }

        /// <summary>버튼 글자를 바꿔 창을 띄운다.</summary>
        /// <param name="button">버튼 글자</param>
        public void Show(string button)
        {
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
