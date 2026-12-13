using System.Collections.Generic;
using Currencies;
using Cysharp.Threading.Tasks;
using Enemies;
using Enemies.UI;
using GameEvents;
using Maps;
using Maps.UI;
using SceneSystem;
using Skills.UI;
using SkillTree;
using SkillTree.UI;
using UISystem;
using UnityEngine;

// 인게임(오두막) 씬 진입점, 모델과 Presenter를 만들어 연결하고 던전 지도에서 던전을 고르면 배틀씬을 올린다 (전투 진행은 배틀씬의 BattleController)
public class InGameController : MonoBehaviour
{
    [SerializeField] private Transform playerSpawnPoint;   // 플레이어를 만들 위치
    private Player player;                // PlayerFactory가 만든 플레이어

    [SerializeField] private HeldItemLabel heldItemLabel;
    [SerializeField] private BattleScreenLayout screenLayout;   // 전투 중 화면을 전투(왼쪽)·가방(오른쪽)으로 나눈다

    [SerializeField] private PlayerHUD playerHUD;
    [SerializeField] private InteractionPromptUI interactionPromptUI;
    [SerializeField] private CrosshairUI crosshairUI;

    private CurrencyContainer currency;   // 종료 시 Managers가 먼저 사라져도 구독 해제할 수 있게 캐시
    private UIContainer ui;               // 종료 시 Managers가 먼저 사라져도 UI를 정리할 수 있게 캐시
    private EventManager events;          // 종료 시 Managers가 먼저 사라져도 구독 해제할 수 있게 캐시

    private SkillTreeRuntime skillTree;
    private SkillTreeStatApplier skillTreeStatApplier;

    public SkillTreeRuntime SkillTree => skillTree;   // 콘솔 등 외부에서 읽기용

    private PlayerHUDPresenter playerHUDPresenter;
    private InteractionPromptPresenter interactionPromptPresenter;
    private CrosshairPresenter crosshairPresenter;

    private SkillTreeUI skillTreeUI;                 // 처음 열 때 생성된다
    private SkillTreePresenter skillTreePresenter;   // 처음 열 때 생성된다
    private StatPresenter statPresenter;             // 패시브 트리 시트를 처음 열 때 생성된다
    private SkillPresenter skillPresenter;           // 처음 열 때 생성된다
    private DungeonMapUI dungeonMapUI;               // 처음 열 때 생성된다
    private OptionUI optionUI;                       // 처음 열 때 생성된다

    /// <summary>플레이어를 만들어 씬 오브젝트에 연결하고, 트리 런타임과 스탯 반영기, HUD·상호작용 안내·조준점 Presenter를 만들고 이벤트를 구독한다.</summary>
    private void Start()
    {
        currency = Managers.Player.Currency;
        ui = Managers.UI;
        events = Managers.Event;
        player = PlayerFactory.Create(playerSpawnPoint.position, playerSpawnPoint.rotation, gameObject.scene);
        player.GetComponent<InteractionController>().SetHeldLabel(heldItemLabel);
        SkillTreeAsset asset = Managers.Resource.Get<SkillTreeAsset>(Defines.Resource.Data.SKILL_TREE_ASSET);
        skillTree = new SkillTreeRuntime(asset, currency);
        skillTreeStatApplier = new SkillTreeStatApplier(skillTree, player.Stats);
        playerHUDPresenter = new PlayerHUDPresenter(player, currency, playerHUD, Managers.UI.Popup);
        interactionPromptPresenter = new InteractionPromptPresenter(player.GetComponent<InteractionController>(), interactionPromptUI);
        crosshairPresenter = new CrosshairPresenter(events, crosshairUI);
        player.OnBattleChanged += HandleBattleChanged;
        player.Input.OnOptionToggle += HandleOptionToggle;
        events.Subscribe<DungeonMapOpenRequestedEvent>(HandleDungeonMapOpenRequested);
        events.Subscribe<SkillUIOpenRequestedEvent>(HandleSkillUIOpenRequested);
        events.Subscribe<SkillTreeOpenRequestedEvent>(HandleSkillTreeOpenRequested);
        events.Subscribe<BestiaryOpenRequestedEvent>(HandleBestiaryOpenRequested);
    }

    /// <summary>HUD 스킬 칸의 쿨타임을 갱신한다.</summary>
    private void Update()
    {
        playerHUDPresenter?.Tick();
    }

    /// <summary>Presenter·반영기를 정리하고 입력·이벤트 구독을 해제한 뒤 이 씬에서 연 UI를 정리한다.</summary>
    private void OnDestroy()
    {
        skillPresenter?.Dispose();
        skillTreePresenter?.Dispose();
        playerHUDPresenter?.Dispose();
        interactionPromptPresenter?.Dispose();
        crosshairPresenter?.Dispose();
        statPresenter?.Dispose();
        skillTreeStatApplier?.Dispose();
        events?.Unsubscribe<DungeonMapOpenRequestedEvent>(HandleDungeonMapOpenRequested);
        events?.Unsubscribe<SkillUIOpenRequestedEvent>(HandleSkillUIOpenRequested);
        events?.Unsubscribe<SkillTreeOpenRequestedEvent>(HandleSkillTreeOpenRequested);
        events?.Unsubscribe<BestiaryOpenRequestedEvent>(HandleBestiaryOpenRequested);
        ui?.Clear();
        if (dungeonMapUI != null) dungeonMapUI.OnDungeonSelected -= HandleDungeonSelected;
        if (player != null)
        {
            player.OnBattleChanged -= HandleBattleChanged;
            player.Input.OnOptionToggle -= HandleOptionToggle;
        }
    }

    /// <summary>던전 지도 시트를 열고(처음이면 선택 이벤트를 구독) 던전마다 열렸는지 넘긴다.</summary>
    /// <param name="evt">던전 지도 열기 요청 이벤트</param>
    private void HandleDungeonMapOpenRequested(DungeonMapOpenRequestedEvent evt)
    {
        dungeonMapUI = ui.Sheet.Open<DungeonMapUI>(created => created.OnDungeonSelected += HandleDungeonSelected);
        DungeonRecord record = Managers.Player.Dungeons;
        List<(DungeonData, bool)> entries = new List<(DungeonData, bool)>();
        foreach (DungeonData dungeon in Managers.Resource.GetAll<DungeonData>()) entries.Add((dungeon, record.IsOpen(dungeon)));
        dungeonMapUI.Show(entries);
    }

    /// <summary>전환 중이 아니면 고른 던전을 기억하고 지도를 닫은 뒤, 오두막은 둔 채 배틀씬을 위에 올린다 (배틀씬의 BattleController가 판을 시작한다).</summary>
    /// <param name="dungeon">고른 던전</param>
    private void HandleDungeonSelected(DungeonData dungeon)
    {
        if (Managers.Scene.IsTransitioning) return;
        Managers.Player.SelectedDungeon = dungeon;
        ui.Sheet.Close(dungeonMapUI);
        Managers.Scene.NewTransition().WithOverlay().LoadScene(EScene.BattleScene).KeepActiveScene().RunAsync().Forget();
    }

    /// <summary>옵션 창이 열려 있으면 닫고, 아니면 연다.</summary>
    private void HandleOptionToggle()
    {
        if (optionUI != null && optionUI.IsOpen)
        {
            ui.Popup.Close(optionUI);
            return;
        }
        optionUI = ui.Popup.Open<OptionUI>();
    }

    /// <summary>전투 여부에 맞게 화면을 나누거나 되돌린다.</summary>
    /// <param name="battle">전투 모드인지</param>
    private void HandleBattleChanged(bool battle)
    {
        screenLayout.SetBattle(battle, player.PlayerCamera.Camera);
    }

    /// <summary>패시브 트리 시트가 닫혀 있으면 연다 (스킬 등록 시트가 열려 있으면 바뀐다). 처음 열 때 뷰와 트리·스탯 Presenter를 만든다.</summary>
    /// <param name="evt">패시브 트리 열기 요청 이벤트</param>
    private void HandleSkillTreeOpenRequested(SkillTreeOpenRequestedEvent evt)
    {
        if (skillTreeUI != null && skillTreeUI.IsOpen) return;
        skillTreeUI = ui.Sheet.Open<SkillTreeUI>(created =>
        {
            created.Init(skillTree.Asset, player.Input);
            skillTreePresenter = new SkillTreePresenter(skillTree, currency, created.View, ui.Popup);
            PlayerData playerData = Managers.Resource.Get<PlayerData>(Defines.Resource.Data.PLAYER_DATA);
            statPresenter = new StatPresenter(player.Stats, playerData.ClassName, playerData.ClassIcon, created.StatPanel);
        });
    }

    /// <summary>스킬 등록 시트를 연다 (패시브 트리 시트가 열려 있으면 바뀐다). 처음 열 때 Presenter를 만든다.</summary>
    /// <param name="evt">스킬 UI 열기 요청 이벤트</param>
    private void HandleSkillUIOpenRequested(SkillUIOpenRequestedEvent evt)
    {
        ui.Sheet.Open<SkillUI>(created => skillPresenter = new SkillPresenter(Managers.Player.Skills, created, ui.Popup));
    }

    /// <summary>몬스터 도감 시트를 연다 (다른 책상 시트가 열려 있으면 바뀐다). 처음 열 때 적 데이터와 발견 기록을 넘긴다.</summary>
    /// <param name="evt">몬스터 도감 열기 요청 이벤트</param>
    private void HandleBestiaryOpenRequested(BestiaryOpenRequestedEvent evt)
    {
        ui.Sheet.Open<BestiaryUI>(created => created.Init(Managers.Resource.GetAll<EnemyData>(), Managers.Player.Bestiary));
    }
}
