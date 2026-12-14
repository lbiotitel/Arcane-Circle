using System.Collections.Generic;
using Combat;
using Currencies;
using Cysharp.Threading.Tasks;
using Items;
using RunStates;
using SceneSystem;
using StateMachineSystem;
using UISystem;
using UnityEngine;
using UnityEngine.Serialization;
using WagonSystem;

namespace RunSystem
{
    // 러너 씬 진입점, 메인에서 고른 종족으로 시작 카드를 받고 판 진행(준비 → 낮 → [보스 → 보상] → 야영 → 거래 반복)을 상태 머신으로 돌린다
    public class RunnerController : MonoBehaviour
    {
        private const int START_CARDS = 3;   // 시작할 때 받는 계약 종족 카드 수

        [SerializeField] private Transform spawnPoint;   // 마부 자리 위 출발점, 정면이 달리는 방향
        [SerializeField, Range(0.1f, 1f)] private float walkSpeedScale = 0.5f;   // 이동 속도 스탯에 곱할 배율

        [SerializeField, FormerlySerializedAs("cardPool")] private List<WagonPartData> allCards = new List<WagonPartData>();   // 공용·종족 카드 전체
        [SerializeField] private WagonPartData startPlank;    // 시작할 때 2장 주는 판자
        [SerializeField] private WagonPartData startTurret;   // 시작 카드에 포탑이 없으면 주는 기본 포탑
        [SerializeField] private EFaction testFaction = EFaction.Orc;   // 메인에서 고른 종족이 없을 때 쓰는 시험용 종족

        [SerializeField, Min(10f)] private float dayLength = 250f;        // 하루에 달리는 거리 (m), 끝나면 밤
        [SerializeField, Min(10f)] private float regionLength = 1000f;    // 지역 하나의 길이 (m), 끝에서 그 땅의 보스
        [SerializeField, Range(0f, 1f)] private float nightHeal = 0.5f;   // 밤에 쉬며 채우는 체력 (최대 체력 비율)
        [SerializeField] private List<RunnerRegion> regions = new List<RunnerRegion>();   // 지역 후보, 판마다 섞어 차례로 지난다

        [SerializeField] private Vector2Int gridSize = new Vector2Int(9, 11);   // 마차 조립 격자 칸 수
        [SerializeField] private RectInt chassis = new RectInt(3, 4, 3, 4);     // 뗄 수 없는 기본 차대
        [SerializeField] private Vector2Int driverCell = new Vector2Int(4, 5);  // 마부 자리 (성을 놓는 칸)

        [SerializeField] private RunnerTreadmill treadmill;
        [SerializeField] private RunnerSpawner spawner;
        [SerializeField] private RunnerWagon wagon;          // 마차 모형·포탑·막사
        [SerializeField] private Wagon wagonEntity;          // 적이 노리는 마차 전투 개체
        [SerializeField] private WagonData wagonData;        // 마차 초기 스탯
        [SerializeField] private RunCamera viewCamera;   // 마차를 보는 고정 카메라, 마차 크기에 맞춰 물러나고 준비 중엔 내려다본다

        [SerializeField] private PlayerHUD playerHUD;
        [SerializeField] private RunnerHUD runnerHUD;
        [SerializeField] private RunnerSidePanel sidePanel;
        [SerializeField] private RunScreenLayout screenLayout;   // 옆 패널 밀어 넣기·빼기
        [SerializeField] private RunnerPrepPanel prepPanel;
        [SerializeField] private WagonWorkshopUI workshop;
        [SerializeField] private PartUpgradeUI upgradeUI;
        [SerializeField] private PartCardUI cardUI;               // 영주 보상 카드 고르기
        [SerializeField] private MorningShopUI shopUI;
        [SerializeField] private BackpackUI backpackUI;           // 전투 씬의 가방 창을 복사해 둔 것, 밤에 짐 더미를 정리한다

        private WagonHUDPresenter hudPresenter;
        private RunSidePanelPresenter sidePresenter;

        private readonly RunContext context = new RunContext();
        private StateMachine machine;

        private WagonLayout layout;
        private PartUpgrades upgrades;            // 정수로 올리는 부품 종류별 강화 (갈래 하나)
        private WagonStatApplier statApplier;     // 부품·강화 스탯을 마차에 건다
        private CastleAim castleAim;              // 좌클릭으로 성을 조준한다

        /// <summary>마차·조립·HUD·판 묶음을 만들고, 고른 종족으로 판을 준비해 마차 손질 상태부터 돌린다.</summary>
        private void Start()
        {
            wagonEntity.Init(wagonData);
            spawner.Init(wagonEntity, spawnPoint, treadmill);
            wagon.Init(treadmill);
            castleAim = new CastleAim(wagon, viewCamera.GetComponent<Camera>());

            BattleRun run = new BattleRun();
            context.Wallet = Managers.Player.Currency;
            hudPresenter = new WagonHUDPresenter(wagonEntity, context.Wallet, playerHUD);
            sidePresenter = new RunSidePanelPresenter(context.Wallet, run.RoomLoot, sidePanel);
            upgrades = new PartUpgrades(context.Wallet);
            upgrades.OnChanged += RefreshStats;
            upgradeUI.Bind(upgrades, context.Wallet);
            statApplier = new WagonStatApplier(wagonEntity.Stats);
            layout = new WagonLayout(gridSize, chassis, driverCell);
            layout.OnChanged += HandleLayoutChanged;
            workshop.Bind(layout);
            workshop.OnPartSelected += upgradeUI.Select;
            HandleLayoutChanged();

            FillContext(run);
            wagonEntity.OnDied += HandleWagonDied;
            BeginRun();
            machine = new StateMachine(new PrepState(context));
            machine.AddState(new DayState(context));
            machine.AddState(new LordState(context));
            machine.AddState(new RewardState(context));
            machine.AddState(new NightState(context));
            machine.AddState(new TradeState(context));
            machine.AddState(new DeadState(context, ReturnToSelect));
            context.Machine = machine;
        }

        /// <summary>판 상태들이 함께 쓸 데이터·월드·창을 묶음에 담는다.</summary>
        /// <param name="run">짐 더미와 가방</param>
        private void FillContext(BattleRun run)
        {
            context.Faction = Managers.Player.SelectedFaction ?? testFaction;
            context.DayLength = dayLength;
            context.NightHeal = nightHeal;
            context.Deck = new RunDeck(allCards, startPlank, startTurret);
            context.Route = new RegionRoute(regions, regionLength);
            context.Rewards = new KillRewards(spawner, context.Wallet, run.RoomLoot);
            context.Layout = layout;
            context.Run = run;
            context.Shop = new MorningShop();
            context.WagonEntity = wagonEntity;
            context.WalkSpeedScale = walkSpeedScale;
            context.Spawner = spawner;
            context.Treadmill = treadmill;
            context.Wagon = wagon;
            context.Camera = viewCamera;
            context.HUD = runnerHUD;
            context.PrepPanel = prepPanel;
            context.ScreenLayout = screenLayout;
            context.UpgradeUI = upgradeUI;
            context.CardUI = cardUI;
            context.BackpackUI = backpackUI;
            context.ShopUI = shopUI;
        }

        /// <summary>계약 종족으로 덱·시작 패를 만들어 창고에 넣고, 가방·처치 수·날짜·지역을 처음으로 돌린다.</summary>
        private void BeginRun()
        {
            layout.Reset(context.Deck.Begin(context.Faction, START_CARDS));
            context.Run.Begin(Time.time, context.BagSlots());
            context.Rewards.Reset();
            context.Day = 0;
            context.StartEssence = context.Wallet.Get(ECurrencyType.Essence);
            context.Route.Begin(spawner.Distance);
            if (context.Route.Current != null) spawner.SetRoster(context.Route.Current.Enemies);
        }

        /// <summary>HUD·성 조준을 갱신하고 지금 상태를 돌린다.</summary>
        private void Update()
        {
            if (machine == null) return;
            castleAim.Tick();
            runnerHUD.SetProgress(spawner.Distance, context.Rewards.Kills);
            machine.UpdateState(Time.deltaTime);
        }

        /// <summary>마차가 부서지면 쓰러짐 상태로 넘긴다.</summary>
        /// <param name="entity">부서진 마차</param>
        private void HandleWagonDied(Entity entity)
        {
            machine.ChangeState<DeadState>();
        }

        /// <summary>판을 끝내고 타이틀의 종족 선택으로 돌아간다.</summary>
        private void ReturnToSelect()
        {
            if (Managers.Scene.IsTransitioning) return;
            Managers.Scene.NewTransition()
                .WithOverlay()
                .LoadScene(EScene.Title)
                .UnloadScene(EScene.RunScene)
                .RunAsync()
                .Forget();
        }

        /// <summary>조립이 바뀌면 모형·포탑·막사를 다시 만들고 스탯을 다시 걸며 적이 닿는 거리와 카메라 거리를 맞춘다.</summary>
        private void HandleLayoutChanged()
        {
            wagon.Rebuild(layout, spawner.Alive);
            RefreshStats();
            spawner.ContactRange = wagon.Reach;
            viewCamera.Frame(wagon.Reach);
        }

        /// <summary>부품·강화 스탯을 마차에 다시 걸고 포탑을 맞춘다.</summary>
        private void RefreshStats()
        {
            statApplier.Apply(layout, upgrades);
            wagon.ConfigureTurrets(layout, upgrades, wagonEntity);
        }

        /// <summary>구독을 풀고 Presenter·시간 배율을 정리한다.</summary>
        private void OnDestroy()
        {
            hudPresenter?.Dispose();
            sidePresenter?.Dispose();
            context.Rewards?.Dispose();
            if (layout != null) layout.OnChanged -= HandleLayoutChanged;
            if (upgrades != null) upgrades.OnChanged -= RefreshStats;
            workshop.OnPartSelected -= upgradeUI.Select;
            if (wagonEntity != null) wagonEntity.OnDied -= HandleWagonDied;
            Time.timeScale = 1f;
        }
    }
}
