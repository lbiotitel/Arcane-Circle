using System;
using RunSaving;
using SettingsSystem.UI;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace PauseSystem
{
    // 게임 중 일시정지 메뉴: 계속·옵션·저장 후 종료·게임 포기(저장하지 않는 모드는 나가기), 열려 있는 동안 게임 시간을 멈춘다
    public class PauseMenuUI : UIBase
    {
        private const string FORFEIT_QUESTION = "이 도전을 포기할까요?";
        private const string FORFEIT_TEXT = "게임 포기";
        private const string QUIT_QUESTION = "이 판에서 나갈까요?";
        private const string QUIT_TEXT = "나가기";

        [SerializeField] private Button resumeButton;
        [SerializeField] private Button optionButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button forfeitButton;
        [SerializeField] private TMP_Text forfeitText;
        [SerializeField] private Button dimButton;   // 메뉴 바깥 어두운 배경, 누르면 계속

        private float savedTimeScale;   // 열기 전 시간 배율 (대결 멈춤·빠르게 포함)
        private RunSaver saver;
        private Action quitToTitle;

        /// <summary>버튼 이벤트를 연결한다.</summary>
        private void Awake()
        {
            resumeButton.onClick.AddListener(HandleResumeClicked);
            optionButton.onClick.AddListener(HandleOptionClicked);
            saveButton.onClick.AddListener(HandleSaveClicked);
            forfeitButton.onClick.AddListener(HandleForfeitClicked);
            dimButton.onClick.AddListener(HandleResumeClicked);
        }

        /// <summary>버튼 이벤트 연결을 푼다.</summary>
        private void OnDestroy()
        {
            resumeButton.onClick.RemoveListener(HandleResumeClicked);
            optionButton.onClick.RemoveListener(HandleOptionClicked);
            saveButton.onClick.RemoveListener(HandleSaveClicked);
            forfeitButton.onClick.RemoveListener(HandleForfeitClicked);
            dimButton.onClick.RemoveListener(HandleResumeClicked);
        }

        /// <summary>저장·포기할 도전을 받는다 (이미 끝난 도전은 포기할 수 없고, 저장하지 않는 모드는 나가기만 있다).</summary>
        /// <param name="saver">도전의 저장</param>
        /// <param name="quitToTitle">타이틀로 가는 동작</param>
        public void Show(RunSaver saver, Action quitToTitle)
        {
            this.saver = saver;
            saveButton.gameObject.SetActive(saver.IsSaved);
            forfeitButton.interactable = !saver.IsSaved || !saver.IsOver;
            forfeitText.text = saver.IsSaved ? FORFEIT_TEXT : QUIT_TEXT;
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

        /// <summary>저장하고 메뉴를 닫은 뒤(시간 되돌림) 타이틀로 간다.</summary>
        private void HandleSaveClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            saver.SaveAndClose();
            Leave();
        }

        /// <summary>포기할지(잃을 RP와 함께), 저장하지 않는 모드면 나갈지 묻는다.</summary>
        private void HandleForfeitClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            Managers.UI.Popup.Open<ConfirmUI>().Show(saver.IsSaved ? FORFEIT_QUESTION + ResumeButton.CostText(saver.ForfeitCost) : QUIT_QUESTION, HandleForfeitConfirmed);
        }

        /// <summary>도전을 포기하고(저장하지 않는 모드면 그냥) 타이틀로 간다.</summary>
        private void HandleForfeitConfirmed()
        {
            if (saver.IsSaved)
            {
                saver.Forfeit();
            }
            Leave();
        }

        /// <summary>메뉴를 닫고 타이틀로 간다 (나가는 동안 대결이 끝나 결과가 기록되지 않게 시간은 멈춰 둔다).</summary>
        private void Leave()
        {
            Action action = quitToTitle;
            CloseSelf();
            Time.timeScale = 0f;   // RunnerController가 사라질 때 되돌린다
            action?.Invoke();
        }
    }
}
