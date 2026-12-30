using System;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace SettingsSystem.UI
{
    // 예·아니오를 묻는 팝업, 예를 누르면 받은 동작을 실행한다
    public class ConfirmUI : UIBase
    {
        [SerializeField] private TMP_Text message;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        private Action onYes;

        /// <summary>버튼 이벤트를 연결한다.</summary>
        private void Awake()
        {
            yesButton.onClick.AddListener(HandleYesClicked);
            noButton.onClick.AddListener(HandleNoClicked);
        }

        /// <summary>버튼 이벤트 연결을 푼다.</summary>
        private void OnDestroy()
        {
            yesButton.onClick.RemoveListener(HandleYesClicked);
            noButton.onClick.RemoveListener(HandleNoClicked);
        }

        /// <summary>물을 글과 예를 누르면 할 동작을 정한다.</summary>
        /// <param name="text">물을 글</param>
        /// <param name="yes">예를 누르면 할 동작</param>
        public void Show(string text, Action yes)
        {
            message.text = text;
            onYes = yes;
        }

        /// <summary>닫힐 때 동작을 잊는다.</summary>
        protected override void OnClose()
        {
            onYes = null;
        }

        /// <summary>닫고 받은 동작을 실행한다.</summary>
        private void HandleYesClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            Action action = onYes;
            CloseSelf();
            action?.Invoke();
        }

        /// <summary>아무것도 하지 않고 닫는다.</summary>
        private void HandleNoClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            CloseSelf();
        }
    }
}
