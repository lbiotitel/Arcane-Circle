using System;
using SettingsSystem.UI;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace PauseSystem
{
    // 게임 중 일시정지 메뉴: 계속·옵션·타이틀로·게임 종료, 열려 있는 동안 게임 시간을 멈춘다
    public class PauseMenuUI : UIBase
    {
        private const string TITLE_QUESTION = "타이틀로 돌아갈까요?\n진행 중인 판이 사라집니다.";
        private const string QUIT_QUESTION = "게임을 종료할까요?\n진행 중인 판이 사라집니다.";

        [SerializeField] private Button resumeButton;
        [SerializeField] private Button optionButton;
        [SerializeField] private Button titleButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button dimButton;   // 메뉴 바깥 어두운 배경, 누르면 계속

        private float savedTimeScale;   // 열기 전 시간 배율 (대결 멈춤·빠르게 포함)
        private Action quitToTitle;

        /// <summary>버튼 이벤트를 연결한다.</summary>
        private void Awake()
        {
            resumeButton.onClick.AddListener(HandleResumeClicked);
            optionButton.onClick.AddListener(HandleOptionClicked);
            titleButton.onClick.AddListener(HandleTitleClicked);
            quitButton.onClick.AddListener(HandleQuitClicked);
            dimButton.onClick.AddListener(HandleResumeClicked);
        }

        /// <summary>버튼 이벤트 연결을 푼다.</summary>
        private void OnDestroy()
        {
            resumeButton.onClick.RemoveListener(HandleResumeClicked);
            optionButton.onClick.RemoveListener(HandleOptionClicked);
            titleButton.onClick.RemoveListener(HandleTitleClicked);
            quitButton.onClick.RemoveListener(HandleQuitClicked);
            dimButton.onClick.RemoveListener(HandleResumeClicked);
        }

        /// <summary>타이틀로를 골랐을 때 할 동작을 정한다.</summary>
        /// <param name="quitToTitle">판을 버리고 타이틀로 가는 동작</param>
        public void Show(Action quitToTitle)
        {
            this.quitToTitle = quitToTitle;
        }

        /// <summary>지금 시간 배율을 기억하고 게임 시간을 멈춘다.</summary>
        protected override void OnOpen()
        {
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        /// <summary>기억한 시간 배율로 되돌린다.</summary>
        protected override void OnClose()
        {
            Time.timeScale = savedTimeScale;
        }

        /// <summary>클릭 소리를 내고 메뉴를 닫아 게임을 계속한다 (ESC는 소리 없이 CloseSelf로 닫힌다).</summary>
        private void HandleResumeClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            CloseSelf();
        }

        /// <summary>옵션 창을 메뉴 위에 연다.</summary>
        private void HandleOptionClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            Managers.UI.Popup.Open<OptionUI>();
        }

        /// <summary>확인 뒤 메뉴를 닫고(시간 되돌림) 타이틀로 간다.</summary>
        private void HandleTitleClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            Managers.UI.Popup.Open<ConfirmUI>().Show(TITLE_QUESTION, HandleTitleConfirmed);
        }

        /// <summary>메뉴를 닫고 타이틀로 간다.</summary>
        private void HandleTitleConfirmed()
        {
            Action action = quitToTitle;
            CloseSelf();
            action?.Invoke();
        }

        /// <summary>확인 뒤 게임을 끈다.</summary>
        private void HandleQuitClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            Managers.UI.Popup.Open<ConfirmUI>().Show(QUIT_QUESTION, Application.Quit);
        }
    }
}
