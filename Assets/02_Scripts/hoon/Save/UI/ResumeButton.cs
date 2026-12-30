using Pvp;
using SettingsSystem.UI;
using UnityEngine;
using UnityEngine.UI;

namespace RunSaving
{
    // 타이틀의 이어하기 버튼: 저장한 도전이 있을 때만 보이고, 누르면 서버 기록과 맞춰 본 뒤 이어한다
    [RequireComponent(typeof(Button))]
    public class ResumeButton : MonoBehaviour
    {
        public const string NEW_RUN_QUESTION = "저장한 도전이 있습니다.\n새로 시작하면 포기합니다.";
        private const string UNREACHABLE_QUESTION = "서버에 연결하지 못했습니다.\nRP 없이 이어할까요?";
        private const string MISMATCH_QUESTION = "서버 기록과 다른 저장입니다.\nRP 없이 이어할까요?";

        [SerializeField] private TitleController title;

        private Button button;

        /// <summary>버튼을 연결하고 저장한 도전이 없으면 숨긴다.</summary>
        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(HandleClicked);
            gameObject.SetActive(RunSaveStore.HasSave);
        }

        /// <summary>버튼 연결을 푼다.</summary>
        private void OnDestroy()
        {
            button.onClick.RemoveListener(HandleClicked);
        }

        /// <summary>포기하면 잃을 RP를 알리는 글을 만든다.</summary>
        /// <param name="cost">잃을 RP</param>
        /// <returns>다음 줄에 붙일 글, 잃을 것이 없으면 빈 문자열</returns>
        public static string CostText(int cost)
        {
            return cost > 0 ? $"\nRP {cost}점을 잃습니다." : "";
        }

        /// <summary>서버 기록과 맞춰 보고, 맞지 않으면 RP 없이 이어할지 묻는다.</summary>
        private void HandleClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            button.interactable = false;
            PvpServer.ResumeRun(RunSaveStore.Current, result =>
            {
                if (this == null)
                {
                    return;   // 기다리는 사이 새 도전을 시작했다
                }
                button.interactable = true;
                if (result == EResumeResult.Ok)
                {
                    StartSaved();
                    return;
                }
                Managers.UI.Popup.Open<ConfirmUI>().Show(result == EResumeResult.Mismatch ? MISMATCH_QUESTION : UNREACHABLE_QUESTION, StartUnranked);
            });
        }

        /// <summary>이 도전을 RP로 세지 않고 이어한다.</summary>
        private void StartUnranked()
        {
            RunSaveStore.Current.Server.IsRanked = false;
            StartSaved();
        }

        /// <summary>저장한 도전의 종족으로 게임 씬을 연다.</summary>
        private void StartSaved()
        {
            RunSaveStore.Resuming = RunSaveStore.Current;
            title.StartRun(RunSaveStore.Current.Faction);
        }
    }
}
