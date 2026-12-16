using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using RunSystem;
using SceneSystem;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

// 타이틀 씬 진입점, 시작 버튼을 누르면 종족 선택을 열고 계약하면 RunScene으로 전환한다 (판에서 돌아오면 종족 선택부터)
public class TitleController : MonoBehaviour
{
    [SerializeField] private GameObject titleFrame;   // 제목·시작 버튼 묶음
    [SerializeField] private Button gameStartButton;
    [SerializeField] private FactionSelectUI factionSelect;

    /// <summary>버튼과 종족 선택 이벤트를 잇는다.</summary>
    private void Awake()
    {
        gameStartButton.onClick.AddListener(HandleGameStart);
        factionSelect.OnConfirmed += HandleConfirmed;
        factionSelect.OnBack += HandleBack;
    }

    /// <summary>올라온 종족을 종족 선택에 넘기고, 판에서 돌아왔으면 바로 연다.</summary>
    private void Start()
    {
        List<FactionData> factions = Managers.Resource.GetAll<FactionData>();
        factions.Sort((a, b) => a.Faction.CompareTo(b.Faction));
        factionSelect.Init(factions);
        if (Managers.Player.SelectedFaction.HasValue) OpenSelect();
    }

    /// <summary>구독을 푼다.</summary>
    private void OnDestroy()
    {
        gameStartButton.onClick.RemoveListener(HandleGameStart);
        factionSelect.OnConfirmed -= HandleConfirmed;
        factionSelect.OnBack -= HandleBack;
    }

    /// <summary>시작 버튼을 누르면 종족 선택을 연다.</summary>
    private void HandleGameStart()
    {
        if (!Managers.Scene.IsTransitioning) OpenSelect();
    }

    /// <summary>제목을 숨기고 종족 선택을 연다.</summary>
    private void OpenSelect()
    {
        titleFrame.SetActive(false);
        factionSelect.Show(Managers.Player.SelectedFaction);
    }

    /// <summary>종족 선택을 닫고 제목으로 돌아간다.</summary>
    private void HandleBack()
    {
        factionSelect.Hide();
        titleFrame.SetActive(true);
    }

    /// <summary>고른 종족을 기억하고 RunScene으로 전환한다.</summary>
    /// <param name="faction">계약한 종족</param>
    private void HandleConfirmed(EFaction faction)
    {
        if (Managers.Scene.IsTransitioning) return;
        Managers.Player.SelectedFaction = faction;
        Managers.Scene.NewTransition()
            .WithOverlay()
            .LoadResources(Defines.Resource.Label.RUN_SCENE)
            .LoadScene(EScene.RunScene)
            .UnloadScene(EScene.Title)
            .ReleaseResources(Defines.Resource.Label.TITLE)
            .RunAsync()
            .Forget();
    }
}
