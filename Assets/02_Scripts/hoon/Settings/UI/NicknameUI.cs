using System;
using Pvp;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace SettingsSystem.UI
{
    // 닉네임을 정할 때까지 닫히지 않는 창: 이름을 넣으면 서버가 #번호를 붙여 등록하고, 서버에 못 붙으면 임시 이름으로 닫힌다
    public class NicknameUI : UIBase
    {
        [SerializeField] private TMP_InputField input;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TMP_Text message;   // 규칙 안내나 결과

        private Action onDone;

        /// <summary>확인 버튼과 Enter를 연결한다.</summary>
        private void Awake()
        {
            confirmButton.onClick.AddListener(HandleConfirmClicked);
            input.onSubmit.AddListener(HandleSubmit);
        }

        /// <summary>연결을 푼다.</summary>
        private void OnDestroy()
        {
            confirmButton.onClick.RemoveListener(HandleConfirmClicked);
            input.onSubmit.RemoveListener(HandleSubmit);
        }

        /// <summary>닉네임을 정하고 나면 할 동작을 정한다.</summary>
        /// <param name="done">정하고 나면 부를 동작</param>
        public void Show(Action done)
        {
            onDone = done;
        }

        /// <summary>입력칸에 임시 이름(없으면 빈칸)을 넣고 안내를 띄운 뒤 입력칸에 포커스를 둔다.</summary>
        protected override void OnOpen()
        {
            input.SetTextWithoutNotify(PvpServer.TemporaryNickname);
            message.text = $"{PvpServer.MIN_NICKNAME_LENGTH}~{PvpServer.MAX_NICKNAME_LENGTH}자";
            SetBusy(false);
            input.ActivateInputField();
        }

        /// <summary>닫힐 때 동작을 잊는다.</summary>
        protected override void OnClose()
        {
            onDone = null;
        }

        /// <summary>정할 때까지 닫히지 않게 뒤로를 무시한다.</summary>
        protected internal override void OnBack()
        {
        }

        /// <summary>Enter를 누르면 확인과 같다.</summary>
        /// <param name="text">입력한 글</param>
        private void HandleSubmit(string text)
        {
            HandleConfirm();
        }

        /// <summary>클릭 소리를 내고 확인한다 (Enter는 소리 없이 HandleConfirm으로 간다).</summary>
        private void HandleConfirmClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            HandleConfirm();
        }

        /// <summary>서버에 등록을 요청하고 기다린다.</summary>
        private void HandleConfirm()
        {
            if (!confirmButton.interactable)
            {
                return;
            }
            SetBusy(true);
            message.text = "확인 중…";
            PvpServer.ClaimNickname(input.text, HandleClaimed);
        }

        /// <summary>등록되거나 서버에 못 붙으면(임시 이름) 닫고 알리고, 이름 문제면 까닭을 띄운다 (그 사이 창이 파괴됐으면 아무것도 하지 않는다).</summary>
        /// <param name="result">등록 결과</param>
        private void HandleClaimed(ENicknameResult result)
        {
            if (this == null)
            {
                return;
            }
            SetBusy(false);
            if (result == ENicknameResult.Failed)
            {
                PvpServer.UseTemporaryNickname();
            }
            if (result == ENicknameResult.Ok || result == ENicknameResult.Failed)
            {
                Action done = onDone;
                CloseSelf();
                done?.Invoke();
                return;
            }
            message.text = NicknameMessages.Of(result);
            input.ActivateInputField();
        }

        /// <summary>기다리는 동안 입력과 확인을 막는다.</summary>
        /// <param name="busy">기다리는 중인지</param>
        private void SetBusy(bool busy)
        {
            confirmButton.interactable = !busy;
            input.interactable = !busy;
        }
    }
}
