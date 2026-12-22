using System.Collections.Generic;
using Combat;
using Currencies;
using Cysharp.Threading.Tasks;
using Pvp;
using RunStates;
using SceneSystem;
using StateMachineSystem;
using UISystem;
using UnityEngine;
using WagonSystem;

namespace RunSystem
{
    // 러너 씬 진입점, 메인에서 고른 종족으로 시작 기물을 받고 판 진행(준비 → 대결 → 결과를 트로피를 다 모으거나 하트를 다 잃을 때까지 반복 → 정산)을 상태 머신으로 돌린다
    public class RunnerController : MonoBehaviour
    {
        [SerializeField, Range(0.1f, 10f)] private float walkSpeedScale = 1.5f;   // 이동 속도 스탯에 곱할 배율

        private List<WagonPartData> allPieces;   // 공용·종족 기물 전체
        private List<FactionData> factions;   // 종족 전체, 종족마다 타는 이동 요새를 찾는다
        [SerializeField] private EFaction testFaction = EFaction.Orc;   // 메인에서 고른 종족이 없을 때 쓰는 시험용 종족

        private RunMapData map;   // 판 규칙 (골드·종족의 땅), Run Editor에서 고친다

        private TextAsset enemyWagons;   // 저장된 적 배치 (JSON), Enemy Wagon Editor에서 고친다

        [SerializeField] private RunnerTreadmill treadmill;
        [SerializeField] private DuelController duelController;            // 적 마차와 대결
        [SerializeField] private RunnerScenery scenery;      // 지역 테마로 배경을 꾸민다
        [SerializeField] private WagonController wagonController;          // 마차 모형·포탑·막사
        [SerializeField] private Wagon wagon;          // 플레이어 마차 전투 개체
        private WagonData wagonData;        // 마차 초기 스탯·격자 규격
        [SerializeField] private RunCamera viewCamera;   // 마차를 보는 고정 카메라, 마차 크기에 맞춰 물러나고 준비 중엔 내려다본다

        [SerializeField] private PlayerHUD playerHUD;
        [SerializeField] private RunnerPrepPanel prepPanel;
        [SerializeField] private WagonWorkshopUI workshop;
        [SerializeField] private RunShopUI shopUI;                 // 준비 화면 상점
        [SerializeField] private FortressInfoUI infoUI;           // 준비 화면 왼쪽 위 요새 정보와 판 성적
        [SerializeField] private DuelOutcomeUI outcomeUI;         // 대결 결과·정산 창
        [SerializeField] private DuelResultUI resultUI;           // 준비 화면의 지난 대결 준 피해

        [SerializeField] private EnergyBarUI energyBar;           // 우리 마차 행동력
        [SerializeField] private DuelClockUI clockUI;             // 대결 중 싸운 시간
        [SerializeField] private DuelLogUI logUI;                 // 대결 중 발동한 우리 기물
        [SerializeField] private EnemyHudUI enemyHud;             // 대결 중 적 마차 체력·행동력

        [SerializeField] private DuelSpeedUI speedUI;             // 대결 중 멈춤·재생·빠르게 버튼
        [SerializeField] private MatchmakingUI matchUI;           // 매칭 기다림·매칭 완료 창

        private WagonHUDPresenter hudPresenter;

        private readonly RunContext context = new RunContext();
        public RunContext Context => context;   // 콘솔 등 바깥에서 판 상태를 읽는다
        private StateMachine machine;

        private WagonLayout layout;
        private WagonStatApplier statApplier;     // 기물 스탯을 마차에 건다

        #region 런 준비

        /// <summary>데이터를 꺼내 요새와 화면을 준비하고, 고른 종족으로 판을 시작한다 (뒤 단계가 앞 단계의 결과를 쓴다).</summary>
        private void Start()
        {
            LoadData();
            PrepareWagons();
            ConnectViews();
            FillContext();
            BeginRun();       // 시작 기물을 넣으며 요새를 처음 만든다
            StartStates();    // 준비 상태로 바로 들어간다
        }

        /// <summary>RunScene 라벨로 올라온 기물·종족·판 규칙·요새 규격·적 배치를 꺼낸다.</summary>
        private void LoadData()
        {
            allPieces = Managers.Resource.GetAll<WagonPartData>();
            factions = Managers.Resource.GetAll<FactionData>();
            map = Managers.Resource.Get<RunMapData>(Defines.Resource.Data.RUN_MAP);
            wagonData = Managers.Resource.Get<WagonData>(Defines.Resource.Data.WAGON_DATA);
            enemyWagons = Managers.Resource.Get<TextAsset>(Defines.Resource.Data.ENEMY_WAGONS);
        }

        /// <summary>고른 종족의 요새로 우리 마차를 준비하고 대결에 넘긴다.</summary>
        private void PrepareWagons()
        {
            wagon.Init(wagonData);
            DuelEventQueue duelEventQueue = new DuelEventQueue();   // 두 마차와 대결이 함께 쓰는 사건 줄
            wagonController.Init(treadmill, duelEventQueue, EDuelSide.Player);
            context.Factions = factions;
            context.Faction = Managers.Player.SelectedFaction ?? testFaction;
            if (!string.IsNullOrEmpty(Pvp.PvpServer.DisplayName)) context.PlayerName = Pvp.PvpServer.DisplayName;   // 닉네임(없으면 임시 이름), 둘 다 없으면 "플레이어"
            Pvp.PvpServer.BeginRun();   // 이번 플레이에서 만난 상대 목록을 비운다
            FactionData faction = context.FactionOf(context.Faction);
            wagonController.SetFortress(faction.Fortress);
            context.Wallet = Managers.Player.Currency;
            duelController.Init(wagonController, wagon, faction, wagonData, map, treadmill, context.Wallet, duelEventQueue);
        }

        /// <summary>HUD를 잇고 빈 조립판을 만들어 조립 화면에 잇는다 (조립이 바뀌면 요새가 먼저, 화면이 나중에 바뀐다).</summary>
        private void ConnectViews()
        {
            hudPresenter = new WagonHUDPresenter(wagon, context.Wallet, playerHUD);
            energyBar.Show(wagon);
            statApplier = new WagonStatApplier(wagon.Stats);
            layout = wagonData.CreateLayout(new EffectBank());
            layout.OnChanged += HandleLayoutChanged;
            workshop.Bind(layout, wagonController, map.Fusions);
        }

        /// <summary>판 상태들이 함께 쓸 데이터·월드·창을 묶음에 담는다.</summary>
        private void FillContext()
        {
            context.Map = map;
            context.Deck = new RunDeck(allPieces, map);
            EnemyMatcher localMatcher = new EnemyMatcher(JsonUtility.FromJson<WagonSnapshotBook>(enemyWagons.text).Wagons);
            context.Matcher = new PvpMatcher(localMatcher, allPieces, PvpServer.Upload, PvpServer.FindOpponent);
            context.Pieces = allPieces;
            context.WagonData = wagonData;
            context.Layout = layout;
            context.Shop = new RunShop(context.Deck, context.Wallet, layout);
            context.Wagon = wagon;
            context.WalkSpeedScale = walkSpeedScale;
            context.Duel = duelController;
            context.Treadmill = treadmill;
            context.Scenery = scenery;
            context.WagonController = wagonController;
            context.Camera = viewCamera;
            context.PrepPanel = prepPanel;
            context.ResultUI = resultUI;
            context.ShopUI = shopUI;
            context.PlayerHUD = playerHUD;
            context.InfoUI = infoUI;
            context.OutcomeUI = outcomeUI;
            context.SpeedUI = speedUI;
            context.EnemyHud = enemyHud;
            context.ClockUI = clockUI;
            context.LogUI = logUI;
            context.MatchUI = matchUI;
        }

        #endregion

        #region 런 시작과 끝

        /// <summary>고른 종족으로 덱·시작 패를 만들어 창고에 넣고, 배경을 그 종족의 땅으로 꾸민다.</summary>
        private void BeginRun()
        {
            layout.Reset(context.Deck.Begin(context.FactionOf(context.Faction)));
            scenery.SetTheme(map.ThemeOf(context.Faction), true);
        }

        /// <summary>판 진행 상태를 등록하고 준비 상태부터 돌린다.</summary>
        private void StartStates()
        {
            machine = new StateMachine(new PrepState(context));
            machine.AddState(new DuelState(context));
            machine.AddState(new ResultState(context));
            machine.AddState(new RunEndState(context, ReturnToSelect));
            context.Machine = machine;
        }

        /// <summary>판을 버리고 타이틀 첫 화면으로 돌아간다 (고른 종족을 지워 종족 선택을 열지 않는다).</summary>
        public void QuitToTitle()
        {
            Managers.Player.SelectedFaction = null;
            ReturnToSelect();
        }

        /// <summary>판을 끝내고 이 씬의 에셋을 쓰던 창을 치운 뒤 타이틀의 종족 선택으로 돌아간다.</summary>
        private void ReturnToSelect()
        {
            if (Managers.Scene.IsTransitioning) return;
            Managers.UI.Clear();
            Managers.Scene.NewTransition()
                .WithOverlay()
                .LoadResources(Defines.Resource.Label.TITLE)
                .LoadScene(EScene.Title)
                .UnloadScene(EScene.RunScene)
                .ReleaseResources(Defines.Resource.Label.RUN_SCENE)
                .RunAsync()
                .Forget();
        }

        /// <summary>구독을 풀고 Presenter·시간 배율을 정리한다.</summary>
        private void OnDestroy()
        {
            hudPresenter?.Dispose();
            if (layout != null) layout.OnChanged -= HandleLayoutChanged;
            Time.timeScale = 1f;
        }

        #endregion

        #region 조립이 바뀔 때

        /// <summary>조립이 바뀌면 모형·포탑·막사를 다시 만들고 스탯을 다시 걸며 카메라 거리·준비 시점 격자를 맞춘다.</summary>
        private void HandleLayoutChanged()
        {
            wagonController.Rebuild(layout, duelController.EnemySide, duelController.PlayerSide, true);
            RefreshStats();
            viewCamera.Frame(wagonController.Reach, wagonController.DeckTop);
            Vector2 grid = (Vector2)layout.GridSize * WagonGrid.CELL_SIZE;
            viewCamera.FramePrep(wagonController.transform.TransformPoint(WagonGrid.CellToLocal(layout, (Vector2)(layout.GridSize - Vector2Int.one) * 0.5f, wagonController.DeckTop)), grid);
        }

        /// <summary>기물 스탯을 마차에 다시 걸고 포탑을 맞춘 뒤, 싸우는 중이 아니니 체력을 가득 채운다.</summary>
        private void RefreshStats()
        {
            statApplier.Apply(layout);
            wagonController.CombatStats.RefreshActions();
            wagonController.Refill();
        }

        #endregion
    }
}
