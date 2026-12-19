using Pvp;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SettingsSystem.UI
{
    // 계정 탭: 닉네임 저장, 플레이어 ID 복사, 게임 버전, 계정 초기화(확인 팝업)
    public class AccountTab : MonoBehaviour
    {
        private const string RESET_QUESTION = "계정을 초기화할까요?\n플레이어 ID가 새로 바뀌고 닉네임이 지워집니다.";

        [SerializeField] private TMP_InputField nicknameInput;
        [SerializeField] private Button saveButton;
        [SerializeField] private TMP_Text nicknameMessage;   // 저장 결과나 규칙 안내
        [SerializeField] private TMP_Text userIdText;
        [SerializeField] private Button copyButton;
        [SerializeField] private TMP_Text copyLabel;         // 누르면 "복사됨"으로 바뀐다
        [SerializeField] private TMP_Text versionText;
        [SerializeField] private Button resetButton;

        /// <summary>버튼 이벤트를 연결한다.</summary>
        private void Awake()
        {
            saveButton.onClick.AddListener(HandleSaveClicked);
            copyButton.onClick.AddListener(HandleCopyClicked);
            resetButton.onClick.AddListener(HandleResetClicked);
        }

        /// <summary>버튼 이벤트 연결을 푼다.</summary>
        private void OnDestroy()
        {
            saveButton.onClick.RemoveListener(HandleSaveClicked);
            copyButton.onClick.RemoveListener(HandleCopyClicked);
            resetButton.onClick.RemoveListener(HandleResetClicked);
        }

        /// <summary>탭이 보일 때 지금 값을 그린다.</summary>
        private void OnEnable()
        {
            Refresh();
        }

        /// <summary>닉네임·플레이어 ID·버전을 그린다 (로그인 전이면 ID 대신 "연결 안 됨").</summary>
        public void Refresh()
        {
            nicknameInput.SetTextWithoutNotify(PvpServer.Nickname);
            nicknameMessage.text = "";
            userIdText.text = PvpServer.UserId ?? "연결 안 됨";
            copyButton.interactable = PvpServer.UserId != null;
            copyLabel.text = "복사";
            versionText.text = Application.version;
        }

        /// <summary>입력한 닉네임을 저장하고 결과를 알린다.</summary>
        private void HandleSaveClicked()
        {
            if (!PvpServer.SetNickname(nicknameInput.text))
            {
                nicknameMessage.text = $"닉네임은 {PvpServer.MIN_NICKNAME_LENGTH}~{PvpServer.MAX_NICKNAME_LENGTH}자로 정해 주세요";
                return;
            }
            nicknameInput.SetTextWithoutNotify(PvpServer.Nickname);
            nicknameMessage.text = "저장했습니다";
        }

        /// <summary>플레이어 ID를 클립보드에 복사한다.</summary>
        private void HandleCopyClicked()
        {
            GUIUtility.systemCopyBuffer = PvpServer.UserId;
            copyLabel.text = "복사됨";
        }

        /// <summary>계정 초기화를 확인 팝업으로 묻는다.</summary>
        private void HandleResetClicked()
        {
            Managers.UI.Popup.Open<ConfirmUI>().Show(RESET_QUESTION, HandleResetConfirmed);
        }

        /// <summary>계정을 초기화하고 끝나기를 기다린다.</summary>
        private void HandleResetConfirmed()
        {
            resetButton.interactable = false;
            userIdText.text = "초기화 중…";
            PvpServer.ResetAccount(HandleResetFinished);
        }

        /// <summary>초기화가 끝나면 다시 그린다 (그 사이 창이 파괴됐으면 아무것도 하지 않는다).</summary>
        private void HandleResetFinished()
        {
            if (this == null)
            {
                return;
            }
            resetButton.interactable = true;
            Refresh();
        }
    }
}
