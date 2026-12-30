using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using RunSaving;
using RunSystem;
using SceneSystem;
using UISystem;
using UnityEngine;
using UnityEngine.UI;
using CastleSystem;

// 타이틀 씬 진입점, 메뉴(게임 시작·실시간 모드·도감·옵션·게임 종료)를 잇고 종족과 계약하면 RunScene으로 전환한다
public class TitleController : MonoBehaviour
{
    [SerializeField] private GameObject titleFrame;   // 제목·메뉴 묶음
    [SerializeField] private Button gameStartButton;
    [SerializeField] private Button realtimeButton;   // 실시간 모드(시제품)
    [SerializeField] private Button bookButton;
    [SerializeField] private Button optionButton;
    [SerializeField] private Button quitButton;

    private EScene runScene = EScene.RunScene;   // 종족과 계약하면 갈 씬, 누른 모드 버튼이 정한다

    [SerializeField] private FactionSelectUI factionSelect;
    [SerializeField] private GameObject feeLabel;   // 종족 선택의 참가비 글, RP가 있는 도전 모드에서만 보인다
    [SerializeField] private PieceBookUI pieceBook;
    [SerializeField] private TitleBackdrop backdrop;
    private bool bookLoading;   // 도감 기물을 올리는 중인지

    /// <summary>버튼과 종족 선택·도감 이벤트를 잇는다.</summary>
    private void Awake()
    {
        gameStartButton.onClick.AddListener(HandleGameStart);
        realtimeButton.onClick.AddListener(HandleRealtime);
        bookButton.onClick.AddListener(HandleBook);
        optionButton.onClick.AddListener(HandleOption);
        quitButton.onClick.AddListener(Application.Quit);
        factionSelect.OnConfirmed += StartRun;
        factionSelect.OnBack += HandleBack;
        pieceBook.OnClosed += HandleBookClosed;
    }

    /// <summary>배경음을 틀고 올라온 종족으로 배경과 종족 선택을 채우고 PvP 서버에 로그인하고 닉네임이 없으면 정하게 한다.</summary>
    private void Start()
    {
        Managers.Audio.PlayBgm(Defines.Resource.Audio.BGM_TITLE);
        List<FactionData> factions = Managers.Resource.GetAll<FactionData>();
        factions.Sort((a, b) => a.Faction.CompareTo(b.Faction));
        backdrop.Show(factions[Random.Range(0, factions.Count)]);
        factionSelect.Init(factions);
        Pvp.PvpServer.SignIn();   // 계정 탭의 플레이어 ID와 매칭을 위해 미리 로그인
        if (Pvp.PvpServer.Nickname == "") Managers.UI.Popup.Open<SettingsSystem.UI.NicknameUI>();   // 닉네임을 정할 때까지 닫히지 않는다
    }

    /// <summary>구독을 푼다.</summary>
    private void OnDestroy()
    {
        gameStartButton.onClick.RemoveListener(HandleGameStart);
        realtimeButton.onClick.RemoveListener(HandleRealtime);
        bookButton.onClick.RemoveListener(HandleBook);
        optionButton.onClick.RemoveListener(HandleOption);
        quitButton.onClick.RemoveListener(Application.Quit);
        factionSelect.OnConfirmed -= StartRun;
        factionSelect.OnBack -= HandleBack;
        pieceBook.OnClosed -= HandleBookClosed;
    }

    /// <summary>시작 버튼을 누르면 저장한 도전이 있으면 포기할지 물은 뒤, 도전 모드의 종족 선택을 연다.</summary>
    private void HandleGameStart()
    {
        if (!RunSaveStore.HasSave)
        {
            OpenSelect(EScene.RunScene);
            return;
        }
        Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
        if (bookLoading || Managers.Scene.IsTransitioning) return;
        Managers.UI.Popup.Open<SettingsSystem.UI.ConfirmUI>().Show(ResumeButton.NEW_RUN_QUESTION + ResumeButton.CostText(RunSaveStore.Current.ForfeitCost), () => OpenSelect(EScene.RunScene));
    }

    /// <summary>실시간 모드 버튼을 누르면 실시간 모드의 종족 선택을 연다.</summary>
    private void HandleRealtime()
    {
        OpenSelect(EScene.RealtimeScene);
    }

    /// <summary>클릭 소리를 내고 갈 씬을 정한 뒤, 제목을 숨기고 지난번에 고른 종족부터 종족 선택을 연다.</summary>
    /// <param name="scene">종족과 계약하면 갈 씬</param>
    private void OpenSelect(EScene scene)
    {
        Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
        if (bookLoading || Managers.Scene.IsTransitioning) return;
        runScene = scene;
        titleFrame.SetActive(false);
        feeLabel.SetActive(scene == EScene.RunScene);
        factionSelect.Show(Managers.Player.SelectedFaction);
    }

    /// <summary>종족 선택을 닫고 제목으로 돌아간다 (이어하기는 늘 도전 모드라 갈 씬도 되돌린다).</summary>
    private void HandleBack()
    {
        runScene = EScene.RunScene;
        factionSelect.Hide();
        titleFrame.SetActive(true);
    }

    /// <summary>도감 버튼을 누르면 클릭 소리를 내고 도감을 연다.</summary>
    private void HandleBook()
    {
        Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
        if (!bookLoading && !Managers.Scene.IsTransitioning) OpenBookAsync().Forget();
    }

    /// <summary>기물을 올린 뒤 도감을 연다.</summary>
    private async UniTaskVoid OpenBookAsync()
    {
        bookLoading = true;
        bookButton.interactable = false;
        try
        {
            await Managers.Resource.LoadAsync(Defines.Resource.Label.PIECE_BOOK);
            if (this == null) return;   // 기다리는 사이 씬이 사라졌으면 끝낸다
            titleFrame.SetActive(false);
            pieceBook.Show(Managers.Resource.GetAll<PieceData>());
        }
        finally
        {
            bookLoading = false;
            if (bookButton != null) bookButton.interactable = true;
        }
    }

    /// <summary>도감이 닫히면 기물을 내리고 제목으로 돌아간다.</summary>
    private void HandleBookClosed()
    {
        Managers.Resource.Unload(Defines.Resource.Label.PIECE_BOOK);
        titleFrame.SetActive(true);
    }

    /// <summary>옵션 버튼을 누르면 클릭 소리를 내고 옵션 창을 연다.</summary>
    private void HandleOption()
    {
        Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
        Managers.UI.Popup.Open<OptionUI>();
    }

    /// <summary>고른 종족을 기억하고 배경음과 이 씬의 에셋을 쓰던 창을 치운 뒤 판 씬으로 전환한다.</summary>
    /// <param name="faction">계약한 종족</param>
    public void StartRun(EFaction faction)
    {
        if (Managers.Scene.IsTransitioning) return;
        Managers.Player.SelectedFaction = faction;
        Managers.Audio.StopBgm();
        Managers.UI.Clear();
        Managers.Scene.NewTransition()
            .WithOverlay()
            .LoadResources(Defines.Resource.Label.RUN_COMMON)
            .LoadResources(runScene.ToString())
            .LoadScene(runScene)
            .UnloadScene(EScene.Title)
            .ReleaseResources(Defines.Resource.Label.TITLE)
            .RunAsync()
            .Forget();
    }
}
