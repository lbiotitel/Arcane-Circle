using Currencies;
using GameEvents;
using Items;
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

    /// <summary>플레이어를 만들어 씬 오브젝트에 연결하고, 단계 컨트롤러와 트리 런타임과 스탯 반영기, 스탯·HUD·상호작용 안내·조준점 Presenter를 만들고 이벤트를 구독한다.</summary>
    private void Start()
    {
        currency = Managers.Player.Currency;
        ui = Managers.UI;
        events = Managers.Event;
        player = PlayerFactory.Create(playerSpawnPoint.position, playerSpawnPoint.rotation, gameObject.scene);
        player.GetComponent<InteractionController>().SetHeldLabel(heldItemLabel);
        stage = new Enemies.StageController(stageSequence, Managers.Player.Kills, player.Input, enemySpawner, stageUI);   // 스포너가 적을 세우기 전에 첫 단계를 넘긴다
        enemySpawner.Init(player, Managers.Player.Kills, stageSequence);
        rewardSpawner.Init(player);
        SkillTreeAsset asset = Managers.Resource.Get<SkillTreeAsset>(Defines.Resource.Data.SKILL_TREE_ASSET);
        skillTree = new SkillTreeRuntime(asset, currency);
        skillTreeStatApplier = new SkillTreeStatApplier(skillTree, player.Stats);
        statPresenter = new StatPresenter(player.Stats, statGUI);
        playerHUDPresenter = new PlayerHUDPresenter(player, currency, playerHUD);
        interactionPromptPresenter = new InteractionPromptPresenter(player.GetComponent<InteractionController>(), interactionPromptUI);
        crosshairPresenter = new CrosshairPresenter(events, crosshairUI);
        player.Input.OnSkillTreeToggle += OnSkillTreeToggle;
        events.Subscribe<SkillUIOpenRequestedEvent>(HandleSkillUIOpenRequested);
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
        stage?.Dispose();
        events?.Unsubscribe<SkillUIOpenRequestedEvent>(HandleSkillUIOpenRequested);
        ui?.Clear();
        if (player != null)
        {
            player.Input.OnSkillTreeToggle -= OnSkillTreeToggle;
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
}
