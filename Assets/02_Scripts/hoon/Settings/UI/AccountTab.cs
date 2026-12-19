using Pvp;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SettingsSystem.UI
{
    // 계정 탭: 닉네임 저장(#번호는 서버가 붙임), 플레이어 ID 복사, 게임 버전, 계정 초기화(확인 팝업 뒤 닉네임 창)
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

        /// <summary>닉네임·플레이어 ID·버전을 그린다 (입력칸엔 #번호 없는 이름, 안내에 지금 닉네임, 로그인 전이면 ID 대신 "연결 안 됨").</summary>
        public void Refresh()
        {
            NicknameTag.TrySplit(PvpServer.Nickname, out string name, out _);
            nicknameInput.SetTextWithoutNotify(name ?? "");
            nicknameMessage.text = PvpServer.Nickname == "" ? "" : $"지금 닉네임: {PvpServer.Nickname}";
            saveButton.interactable = true;
            userIdText.text = PvpServer.UserId ?? "연결 안 됨";
            copyButton.interactable = PvpServer.UserId != null;
            copyLabel.text = "복사";
            versionText.text = Application.version;
        }

        /// <summary>입력한 닉네임을 서버에 등록하고 기다린다.</summary>
        private void HandleSaveClicked()
        {
            saveButton.interactable = false;
            nicknameMessage.text = "확인 중…";
            PvpServer.ClaimNickname(nicknameInput.text, HandleClaimed);
        }

        /// <summary>등록 결과를 알린다 (그 사이 창이 파괴됐으면 아무것도 하지 않는다).</summary>
        /// <param name="result">등록 결과</param>
        private void HandleClaimed(ENicknameResult result)
        {
            if (this == null)
            {
                return;
            }
            saveButton.interactable = true;
            nicknameMessage.text = NicknameMessages.Of(result);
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

        /// <summary>초기화가 끝나면 다시 그리고 새 닉네임을 정하게 한다 (그 사이 창이 파괴됐으면 아무것도 하지 않는다).</summary>
        private void HandleResetFinished()
        {
            if (this == null)
            {
                return;
            }
            resetButton.interactable = true;
            Refresh();
            Managers.UI.Popup.Open<NicknameUI>().Show(Refresh);
        }
    }
}
