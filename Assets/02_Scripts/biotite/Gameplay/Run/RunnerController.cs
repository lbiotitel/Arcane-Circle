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
    // 러너 씬 진입점, 메인에서 고른 종족으로 시작 카드를 받고 판 진행([준비 → 상단 대결 → 보상(카드·화물)]×4 → 영주 도시 장사 → 준비 → 영주 대결 → 보상 반복)을 상태 머신으로 돌린다
    public class RunnerController : MonoBehaviour
    {
        [SerializeField, Range(0.1f, 10f)] private float walkSpeedScale = 1.5f;   // 이동 속도 스탯에 곱할 배율

        [SerializeField, FormerlySerializedAs("cardPool")] private List<WagonPartData> allCards = new List<WagonPartData>();   // 공용·종족 카드 전체
        [SerializeField] private List<FactionData> factions = new List<FactionData>();   // 종족 전체, 종족마다 타는 이동 요새를 찾는다
        [SerializeField] private EFaction testFaction = EFaction.Orc;   // 메인에서 고른 종족이 없을 때 쓰는 시험용 종족

        [SerializeField] private RunMapData map;   // 맵 규칙 (상단 수·적 예산·보상·지역), Run Editor에서 고친다

        [SerializeField] private Vector2Int gridSize = new Vector2Int(9, 11);   // 마차 조립 격자 칸 수
        [SerializeField] private RectInt chassis = new RectInt(3, 4, 3, 3);     // 뗄 수 없는 기본 차대
        [SerializeField] private Vector2Int driverCell = new Vector2Int(4, 5);  // 차대의 가운데 칸 (모형 위치의 기준)

        [SerializeField] private RunnerTreadmill treadmill;
        [SerializeField] private RunnerDuel duel;            // 적 마차와 대결
        [SerializeField] private RunnerScenery scenery;      // 지역 테마로 배경을 꾸민다
        [SerializeField] private RunnerWagon wagon;          // 마차 모형·포탑·막사
        [SerializeField] private Wagon wagonEntity;          // 플레이어 마차 전투 개체
        [SerializeField] private WagonData wagonData;        // 마차 초기 스탯
        [SerializeField] private RunCamera viewCamera;   // 마차를 보는 고정 카메라, 마차 크기에 맞춰 물러나고 준비 중엔 내려다본다

        [SerializeField] private PlayerHUD playerHUD;
        [SerializeField] private RunnerHUD runnerHUD;
        [SerializeField] private RunTimelineUI timeline;   // 지금 지역 출발~영주 진행 슬라이더
        [SerializeField] private RunnerSidePanel sidePanel;
        [SerializeField] private RunScreenLayout screenLayout;   // 옆 패널 밀어 넣기·빼기
        [SerializeField] private RunnerPrepPanel prepPanel;
        [SerializeField] private WagonWorkshopUI workshop;
        [SerializeField] private DuelResultUI resultUI;           // 준비 화면의 지난 대결 준 피해
        [SerializeField] private PartCardUI cardUI;               // 대결 보상 카드 고르기
        [SerializeField] private MorningShopUI shopUI;
        [SerializeField] private BackpackUI backpackUI;           // 전투 씬의 가방 창을 복사해 둔 것, 대결 뒤 화물을 정리한다

        private WagonHUDPresenter hudPresenter;
        private RunSidePanelPresenter sidePresenter;

        private readonly RunContext context = new RunContext();
        public RunContext Context => context;   // 콘솔 등 바깥에서 판 상태를 읽는다
        private StateMachine machine;

        private WagonLayout layout;
        private WagonStatApplier statApplier;     // 부품 스탯을 마차에 건다

        /// <summary>마차·조립·HUD·판 묶음을 만들고, 고른 종족으로 판을 준비해 마차 손질 상태부터 돌린다.</summary>
        private void Start()
        {
            wagonEntity.Init(wagonData);
            wagon.Init(treadmill);
            context.Factions = factions;
            context.Faction = Managers.Player.SelectedFaction ?? testFaction;
            wagon.SetFortress(context.FortressOf(context.Faction));
            duel.Init(wagon, wagonEntity, wagonData, map, treadmill);

            BattleRun run = new BattleRun();
            context.Wallet = Managers.Player.Currency;
            hudPresenter = new WagonHUDPresenter(wagonEntity, context.Wallet, playerHUD);
            sidePresenter = new RunSidePanelPresenter(context.Wallet, run.RoomLoot, sidePanel);
            statApplier = new WagonStatApplier(wagonEntity.Stats);
            layout = new WagonLayout(gridSize, chassis, driverCell);
            layout.OnChanged += HandleLayoutChanged;
            workshop.Bind(layout, wagon);
            HandleLayoutChanged();

            FillContext(run);
            wagonEntity.OnDied += HandleWagonDied;
            BeginRun();
            machine = new StateMachine(new PrepState(context));
            machine.AddState(new DuelState(context));
            machine.AddState(new RewardState(context));
            machine.AddState(new TradeState(context));
            machine.AddState(new DeadState(context, ReturnToSelect));
            context.Machine = machine;
        }

        /// <summary>판 상태들이 함께 쓸 데이터·월드·창을 묶음에 담는다.</summary>
        /// <param name="run">짐 더미와 가방</param>
        private void FillContext(BattleRun run)
        {
            context.Map = map;
            context.Deck = new RunDeck(allCards);
            context.Route = new RegionRoute(map);
            context.EnemyBuilder = new EnemyWagonBuilder(allCards, gridSize, chassis, driverCell);
            context.Layout = layout;
            context.Run = run;
            context.Shop = new MorningShop();
            context.WagonEntity = wagonEntity;
            context.WalkSpeedScale = walkSpeedScale;
            context.Duel = duel;
            context.Treadmill = treadmill;
            context.Scenery = scenery;
            context.Wagon = wagon;
            context.Camera = viewCamera;
            context.HUD = runnerHUD;
            context.PrepPanel = prepPanel;
            context.ScreenLayout = screenLayout;
            context.ResultUI = resultUI;
            context.CardUI = cardUI;
            context.BackpackUI = backpackUI;
            context.ShopUI = shopUI;
        }

        /// <summary>계약 종족으로 덱·시작 패를 만들어 창고에 넣고 시작 골드를 준 뒤, 가방·이긴 수·날짜·지역을 처음으로 돌린다.</summary>
        private void BeginRun()
        {
            layout.Reset(context.Deck.Begin(context.Faction));
            context.Run.Begin(Time.time, context.BagSlots());
            context.Wins = 0;
            context.Day = 0;
            context.Wallet.Add(ECurrencyType.Gold, map.StartGold);
            context.StartEssence = context.Wallet.Get(ECurrencyType.Essence);
            context.Route.Begin(context.Faction);
            context.EnterRegion(true);
        }

        /// <summary>진행 슬라이더를 갱신하고 지금 상태를 돌린다.</summary>
        private void Update()
        {
            if (machine == null) return;
            timeline.SetProgress(context.Route.StartDistance, context.Route.Length, map.EncounterGap, context.Route.Distance);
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

        /// <summary>조립이 바뀌면 모형·포탑·막사를 다시 만들고 스탯을 다시 걸며 카메라 거리·준비 시점 격자를 맞춘다.</summary>
        private void HandleLayoutChanged()
        {
            wagon.Rebuild(layout, duel.EnemySide, duel.PlayerSide, true);
            RefreshStats();
            viewCamera.Frame(wagon.Reach, wagon.DeckTop);
            Vector2 grid = (Vector2)gridSize * RunnerWagon.CELL_SIZE;
            viewCamera.FramePrep(wagon.transform.TransformPoint(RunnerWagon.CellToLocal(layout, (Vector2)(gridSize - Vector2Int.one) * 0.5f, wagon.DeckTop)), grid);
        }

        /// <summary>부품 스탯을 마차에 다시 걸고 포탑을 맞춘 뒤, 싸우는 중이 아니니 체력을 가득 채운다.</summary>
        private void RefreshStats()
        {
            statApplier.Apply(layout);
            wagon.ConfigureTurrets(layout, wagonEntity);
            wagonEntity.Refill();
        }

        /// <summary>구독을 풀고 Presenter·시간 배율을 정리한다.</summary>
        private void OnDestroy()
        {
            hudPresenter?.Dispose();
            sidePresenter?.Dispose();
            if (layout != null) layout.OnChanged -= HandleLayoutChanged;
            if (wagonEntity != null) wagonEntity.OnDied -= HandleWagonDied;
            Time.timeScale = 1f;
        }
    }
}
