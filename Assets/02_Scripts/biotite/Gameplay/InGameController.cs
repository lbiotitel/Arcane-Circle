using Currencies;
using Enemies;
using Enemies.UI;
using GameEvents;
using Items;
using Maps.UI;
using Skills.UI;
using SkillTree;
using SkillTree.UI;
using UISystem;
using UnityEngine;
using UnityEngine.Serialization;

// 인게임 씬 진입점, 모델과 Presenter를 만들어 연결한다 (지도 진행은 StageController)
public class InGameController : MonoBehaviour
{
    [SerializeField] private Transform playerSpawnPoint;   // 플레이어를 만들 위치
    private Player player;                // PlayerFactory가 만든 플레이어

    [SerializeField] private HeldItemLabel heldItemLabel;
    [SerializeField, FormerlySerializedAs("breakableSpawner")] private Enemies.EnemySpawner enemySpawner;
    [SerializeField] private Enemies.RewardSpawner rewardSpawner;
    [SerializeField] private Enemies.StageController stage;   // 지도 진행과 단계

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

    private MapPresenter mapPresenter;   // M키로 열 때마다 새로 만든다
    private MapUI mapUI;

    /// <summary>플레이어를 만들어 씬 오브젝트에 연결하고, 단계 컨트롤러와 트리 런타임과 스탯 반영기, HUD·상호작용 안내·조준점 Presenter를 만들고 이벤트를 구독한다.</summary>
    private void Start()
    {
        currency = Managers.Player.Currency;
        ui = Managers.UI;
        events = Managers.Event;
        player = PlayerFactory.Create(playerSpawnPoint.position, playerSpawnPoint.rotation, gameObject.scene);
        player.GetComponent<InteractionController>().SetHeldLabel(heldItemLabel);
        stage.Init(player);   // 스포너가 적을 세우기 전에 첫 단계를 넘긴다
        enemySpawner.Init(player);
        rewardSpawner.Init(player);
        SkillTreeAsset asset = Managers.Resource.Get<SkillTreeAsset>(Defines.Resource.Data.SKILL_TREE_ASSET);
        skillTree = new SkillTreeRuntime(asset, currency);
        skillTreeStatApplier = new SkillTreeStatApplier(skillTree, player.Stats);
        playerHUDPresenter = new PlayerHUDPresenter(player, currency, playerHUD, Managers.Resource.GetAll<SpellBookData>(), Managers.UI.Popup);
        interactionPromptPresenter = new InteractionPromptPresenter(player.GetComponent<InteractionController>(), interactionPromptUI);
        crosshairPresenter = new CrosshairPresenter(events, crosshairUI);
        player.Input.OnMapToggle += OnMapToggle;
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
        mapPresenter?.Dispose();
        skillPresenter?.Dispose();
        skillTreePresenter?.Dispose();
        playerHUDPresenter?.Dispose();
        interactionPromptPresenter?.Dispose();
        crosshairPresenter?.Dispose();
        statPresenter?.Dispose();
        skillTreeStatApplier?.Dispose();
        events?.Unsubscribe<SkillUIOpenRequestedEvent>(HandleSkillUIOpenRequested);
        events?.Unsubscribe<SkillTreeOpenRequestedEvent>(HandleSkillTreeOpenRequested);
        events?.Unsubscribe<BestiaryOpenRequestedEvent>(HandleBestiaryOpenRequested);
        ui?.Clear();
        if (player != null) player.Input.OnMapToggle -= OnMapToggle;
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
        ui.Sheet.Open<SkillUI>(created => skillPresenter = new SkillPresenter(Managers.Player.Skills, created,
            Managers.Resource.GetAll<SpellBookData>(), ui.Popup));
    }

    /// <summary>몬스터 도감 시트를 연다 (다른 책상 시트가 열려 있으면 바뀐다). 처음 열 때 적 데이터와 발견 기록을 넘긴다.</summary>
    /// <param name="evt">몬스터 도감 열기 요청 이벤트</param>
    private void HandleBestiaryOpenRequested(BestiaryOpenRequestedEvent evt)
    {
        ui.Sheet.Open<BestiaryUI>(created => created.Init(Managers.Resource.GetAll<EnemyData>(), Managers.Player.Bestiary));
    }

    /// <summary>전투 중이고 지도가 있으면 지도 시트를 보기 전용으로 열고, 열려 있으면 닫는다.</summary>
    private void OnMapToggle()
    {
        if (mapUI != null && mapUI.IsOpen)
        {
            ui.Sheet.Close(mapUI);
            return;
        }
        if (stage.Map == null || !player.IsBattle) return;
        mapPresenter?.Dispose();
        mapUI = ui.Sheet.Open<MapUI>();
        mapUI.SetClosable(true);
        mapPresenter = new MapPresenter(stage.Map, mapUI);
    }
}
