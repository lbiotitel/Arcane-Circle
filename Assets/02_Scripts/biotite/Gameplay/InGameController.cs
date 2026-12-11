using System;
using System.Collections.Generic;
using System.Linq;
using Currencies;
using Cysharp.Threading.Tasks;
using GameEvents;
using Items;
using Maps;
using Maps.UI;
using Skills.UI;
using SkillTree;
using SkillTree.UI;
using UISystem;
using UnityEngine;
using UnityEngine.Serialization;

// 인게임 씬 진입점, 모델과 Presenter를 만들어 연결한다
public class InGameController : MonoBehaviour
{
    [SerializeField] private Transform playerSpawnPoint;   // 플레이어를 만들 위치
    private Player player;                // PlayerFactory가 만든 플레이어

    [SerializeField] private HeldItemLabel heldItemLabel;
    [SerializeField] private Enemies.EnemySequenceData stageSequence;   // 단계 순서대로 담은 적 목록
    [SerializeField, FormerlySerializedAs("breakableSpawner")] private Enemies.EnemySpawner enemySpawner;
    [SerializeField] private Enemies.RewardSpawner rewardSpawner;
    [SerializeField] private StageUI stageUI;   // 현재 단계 표시
    private Enemies.StageController stage;

    public Enemies.StageController Stage => stage;   // 콘솔 등 외부에서 읽기용

    [SerializeField] private StatGUI statGUI;
    [SerializeField] private PlayerHUD playerHUD;
    [SerializeField] private InteractionPromptUI interactionPromptUI;
    [SerializeField] private CrosshairUI crosshairUI;

    private CurrencyContainer currency;   // 종료 시 Managers가 먼저 사라져도 구독 해제할 수 있게 캐시
    private UIContainer ui;               // 종료 시 Managers가 먼저 사라져도 UI를 정리할 수 있게 캐시
    private EventManager events;          // 종료 시 Managers가 먼저 사라져도 구독 해제할 수 있게 캐시

    private SkillTreeRuntime skillTree;
    private SkillTreeStatApplier skillTreeStatApplier;

    public SkillTreeRuntime SkillTree => skillTree;   // 콘솔 등 외부에서 읽기용

    private StatPresenter statPresenter;
    private PlayerHUDPresenter playerHUDPresenter;
    private InteractionPromptPresenter interactionPromptPresenter;
    private CrosshairPresenter crosshairPresenter;

    private SkillTreeUI skillTreeUI;                 // 처음 열 때 생성된다
    private SkillTreePresenter skillTreePresenter;   // 처음 열 때 생성된다
    private SkillPresenter skillPresenter;           // 처음 열 때 생성된다

    [SerializeField] private MapGenerationData mapData;   // 전투로 가는 문을 탈 때 만들 지도 규칙
    [SerializeField] private MapWorldLayout mapLayout;    // 지도 노드를 놓을 월드 바닥
    [SerializeField] private MapCorridorBuilder corridorBuilder;   // 방을 일직선으로 만들고 끝 벽을 여는 오브젝트
    [SerializeField] private RouteSignBoard signBoard;        // 방 끝에 다음 방 표지판을 세울 오브젝트
    [SerializeField] private RoomBannerUI roomBanner;         // 노드를 고르면 띄울 "방 n / 10" 표지판
    [SerializeField, Min(0f)] private float signDelay = 2.5f;   // 전투가 끝나고 표지판을 세우기까지 (초)
    private MapProgress mapProgress;                      // 문을 탈 때마다 새 지도로 생성된다
    private MapPresenter mapPresenter;
    private MapUI mapUI;

    /// <summary>플레이어를 만들어 씬 오브젝트에 연결하고, 단계 컨트롤러와 트리 런타임과 스탯 반영기, 스탯·HUD·상호작용 안내·조준점 Presenter를 만들고 이벤트를 구독한다.</summary>
    private void Start()
    {
        currency = Managers.Player.Currency;
        ui = Managers.UI;
        events = Managers.Event;
        player = PlayerFactory.Create(playerSpawnPoint.position, playerSpawnPoint.rotation, gameObject.scene);
        player.GetComponent<InteractionController>().SetHeldLabel(heldItemLabel);
        stage = new Enemies.StageController(stageSequence, Managers.Player.Kills, enemySpawner, stageUI);   // 스포너가 적을 세우기 전에 첫 단계를 넘긴다
        enemySpawner.Init(player);
        rewardSpawner.Init(player);
        SkillTreeAsset asset = Managers.Resource.Get<SkillTreeAsset>(Defines.Resource.Data.SKILL_TREE_ASSET);
        skillTree = new SkillTreeRuntime(asset, currency);
        skillTreeStatApplier = new SkillTreeStatApplier(skillTree, player.Stats);
        statPresenter = new StatPresenter(player.Stats, statGUI);
        playerHUDPresenter = new PlayerHUDPresenter(player, currency, playerHUD);
        interactionPromptPresenter = new InteractionPromptPresenter(player.GetComponent<InteractionController>(), interactionPromptUI);
        crosshairPresenter = new CrosshairPresenter(events, crosshairUI);
        player.Input.OnSkillTreeToggle += OnSkillTreeToggle;
        player.Input.OnMapToggle += OnMapToggle;
        signBoard.Init(player);
        signBoard.OnSelected += HandleSignSelected;
        player.OnBattleChanged += HandleBattleChanged;
        events.Subscribe<SkillUIOpenRequestedEvent>(HandleSkillUIOpenRequested);
        events.Subscribe<MapOpenRequestedEvent>(HandleMapOpenRequested);
        events.Subscribe<BattleClearedEvent>(HandleBattleCleared);
    }

    /// <summary>HUD 스킬 칸의 쿨타임을 갱신한다.</summary>
    private void Update()
    {
        playerHUDPresenter?.Tick();
    }

    /// <summary>Presenter·반영기를 정리하고 입력·이벤트 구독을 해제한 뒤 이 씬에서 연 UI를 정리한다.</summary>
    private void OnDestroy()
    {
        mapPresenter?.Dispose();
        if (mapProgress != null) mapProgress.OnMoved -= HandleMapNodeSelected;
        skillPresenter?.Dispose();
        skillTreePresenter?.Dispose();
        playerHUDPresenter?.Dispose();
        interactionPromptPresenter?.Dispose();
        crosshairPresenter?.Dispose();
        statPresenter?.Dispose();
        skillTreeStatApplier?.Dispose();
        stage?.Dispose();
        events?.Unsubscribe<SkillUIOpenRequestedEvent>(HandleSkillUIOpenRequested);
        events?.Unsubscribe<MapOpenRequestedEvent>(HandleMapOpenRequested);
        events?.Unsubscribe<BattleClearedEvent>(HandleBattleCleared);
        ui?.Clear();
        if (signBoard != null) signBoard.OnSelected -= HandleSignSelected;
        if (player != null)
        {
            player.Input.OnSkillTreeToggle -= OnSkillTreeToggle;
            player.Input.OnMapToggle -= OnMapToggle;
            player.OnBattleChanged -= HandleBattleChanged;
        }
    }

    /// <summary>스킬 트리 시트가 열려 있으면 닫고 아니면 연다. 처음 열 때 뷰와 Presenter를 만든다.</summary>
    private void OnSkillTreeToggle()
    {
        if (skillTreeUI != null && skillTreeUI.IsOpen)
        {
            ui.Sheet.Close(skillTreeUI);
            return;
        }
        skillTreeUI = ui.Sheet.Open<SkillTreeUI>(created =>
        {
            created.Init(skillTree.Asset, player.Input);
            skillTreePresenter = new SkillTreePresenter(skillTree, currency, created.View, ui.Popup);
        });
    }

    /// <summary>스킬 시트를 연다. 처음 열 때 Presenter를 만든다.</summary>
    /// <param name="evt">스킬 UI 열기 요청 이벤트</param>
    private void HandleSkillUIOpenRequested(SkillUIOpenRequestedEvent evt)
    {
        ui.Sheet.Open<SkillUI>(created => skillPresenter = new SkillPresenter(Managers.Player.Skills, created,
            Managers.Resource.GetAll<SpellBookData>(), ui.Popup));
    }

    /// <summary>무작위 시드로 새 지도를 만들어 방을 일직선으로 깔고, 문으로 들어가 출발 구간에 1층 표지판을 세운다. 이전 지도는 정리한다.</summary>
    /// <param name="evt">지도 열기 요청 이벤트</param>
    private void HandleMapOpenRequested(MapOpenRequestedEvent evt)
    {
        if (mapProgress != null) mapProgress.OnMoved -= HandleMapNodeSelected;
        mapProgress = new MapProgress(MapGenerator.Generate(mapData, UnityEngine.Random.Range(int.MinValue, int.MaxValue)));
        mapProgress.OnMoved += HandleMapNodeSelected;
        corridorBuilder.Build(mapProgress.Graph.Seed, mapProgress.Graph.FloorCount + 1);
        evt.Door.Travel(player);
        player.transform.rotation = mapLayout.Facing;
        ShowSigns(0, mapProgress.Graph.GetFloor(0));
    }

    /// <summary>일반 전투가 끝나면 잠시 뒤 다음 방 표지판을 세운다 (보스전이 끝나면 세우지 않음).</summary>
    /// <param name="evt">전투 종료 이벤트</param>
    private void HandleBattleCleared(BattleClearedEvent evt)
    {
        if (evt.IsBoss || mapProgress == null) return;
        ShowNextSignsAsync().Forget();
    }

    /// <summary>처치 연출을 볼 수 있게 기다린 뒤, 아직 전투 중이면 지금 방 끝에 이어진 노드 표지판을 세운다.</summary>
    private async UniTaskVoid ShowNextSignsAsync()
    {
        if (await UniTask.Delay(TimeSpan.FromSeconds(signDelay), cancellationToken: destroyCancellationToken).SuppressCancellationThrow()) return;
        if (!player.IsBattle || mapProgress.Current == null) return;
        ShowSigns(mapProgress.Current.Floor + 1, mapProgress.Current.Next);
    }

    /// <summary>방 끝에 노드 표지판을 열 순서(왼쪽부터)로 세운다.</summary>
    /// <param name="room">표지판을 세울 방 번호</param>
    /// <param name="nodes">고를 수 있는 노드</param>
    private void ShowSigns(int room, IReadOnlyList<MapNode> nodes)
    {
        signBoard.Show(nodes.OrderBy(node => node.Column).ToList(), mapLayout.GetSignPosition(room), mapLayout.Facing);
    }

    /// <summary>표지판을 고르면 그 노드로 이동을 요청한다 (갈 수 있는지는 모델이 판단).</summary>
    /// <param name="node">고른 노드</param>
    private void HandleSignSelected(MapNode node)
    {
        mapProgress.MoveTo(node);
    }

    /// <summary>전투에서 나가면 세워 둔 표지판을 치운다.</summary>
    /// <param name="battle">전투 모드인지</param>
    private void HandleBattleChanged(bool battle)
    {
        if (!battle) signBoard.Hide();
    }

    /// <summary>전투 중이고 지도가 있으면 지도 시트를 보기 전용으로 열고, 열려 있으면 닫는다.</summary>
    private void OnMapToggle()
    {
        if (mapUI != null && mapUI.IsOpen)
        {
            ui.Sheet.Close(mapUI);
            return;
        }
        if (mapProgress == null || !player.IsBattle) return;
        mapPresenter?.Dispose();
        mapUI = ui.Sheet.Open<MapUI>();
        mapUI.SetClosable(true);
        mapPresenter = new MapPresenter(mapProgress, mapUI);
    }

    /// <summary>노드로 이동하면 표지판을 치우고 방 표지판을 띄운 뒤 다음 전투가 보스인지 스포너에 알리고, 지금 방 끝 벽을 부수며 다음 방 입구까지 걷게 한다.</summary>
    /// <param name="node">이동한 노드</param>
    private void HandleMapNodeSelected(MapNode node)
    {
        signBoard.Hide();
        roomBanner.Show($"방 {node.Floor + 1} / {mapProgress.Graph.FloorCount} · {GetNodeName(node.Type)}");
        enemySpawner.SetNextBoss(node.Type == EMapNodeType.Boss);
        corridorBuilder.OpenGate(node.Floor);   // 층 n을 고를 때 서 있는 방은 n번
        player.WalkTo(mapLayout.GetStandPosition(node.Floor + 1), mapLayout.Facing);
    }

    /// <summary>노드 종류의 표시 이름을 돌려준다.</summary>
    /// <param name="type">노드 종류</param>
    /// <returns>한글 이름</returns>
    private static string GetNodeName(EMapNodeType type)
    {
        return type switch
        {
            EMapNodeType.Elite => "정예",
            EMapNodeType.Rest => "휴식",
            EMapNodeType.Event => "이벤트",
            EMapNodeType.Treasure => "보물",
            EMapNodeType.Boss => "보스",
            _ => "전투",
        };
    }
}
