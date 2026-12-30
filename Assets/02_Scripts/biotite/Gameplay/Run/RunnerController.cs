using System.Collections.Generic;
using Combat;
using Currencies;
using Cysharp.Threading.Tasks;
using Pvp;
using RunSaving;
using RunStates;
using SceneSystem;
using StateMachineSystem;
using UISystem;
using UnityEngine;
using CastleSystem;

namespace RunSystem
{
    // 러너 씬 진입점, 메인에서 고른 종족으로 시작 기물을 받고 판 진행(준비 → 대결 → 결과를 트로피를 다 모으거나 하트를 다 잃을 때까지 반복 → 정산)을 상태 머신으로 돌린다
    public class RunnerController : MonoBehaviour
    {
        private List<PieceData> allPieces;   // 공용·종족 기물 전체
        private List<FactionData> factions;   // 종족 전체, 종족마다의 땅과 패시브를 찾는다
        [SerializeField] private EFaction testFaction = EFaction.Orc;   // 메인에서 고른 종족이 없을 때 쓰는 시험용 종족

        private RunMapData map;   // 판 규칙 (골드·등급 확률), Run Editor에서 고친다

        private TextAsset enemyCastles;   // 저장된 적 배치 (JSON), Enemy Castle Editor에서 고친다

        [SerializeField] private DuelController duelController;            // 적 성과 대결
        [SerializeField] private RunnerScenery scenery;      // 지역 테마로 배경을 꾸민다
        [SerializeField] private CastleController castleController;          // 성 모형·포탑·막사
        [SerializeField] private Castle castle;          // 플레이어 성 전투 개체
        private CastleData castleData;        // 성 초기 스탯·격자 규격
        [SerializeField] private RunCamera viewCamera;   // 준비 때는 성과 상인을, 대결 때는 두 성을 담는 카메라

        [SerializeField] private PlayerHUD playerHUD;
        [SerializeField] private RunnerPrepPanel prepPanel;
        [SerializeField] private CastleWorkshopUI workshop;
        [SerializeField] private RunShopUI shopUI;                 // 준비 화면 상점
        [SerializeField] private CastleInfoUI infoUI;           // 준비 화면 왼쪽 위 성 정보와 판 성적
        [SerializeField] private DuelOutcomeUI outcomeUI;         // 대결 결과·정산 창
        [SerializeField] private DuelResultUI resultUI;           // 준비 화면의 지난 대결 준 피해

        [SerializeField] private DuelClockUI clockUI;             // 대결 중 싸운 시간
        [SerializeField] private DuelLogUI logUI;                 // 대결 중 발동한 우리 기물

        [SerializeField] private DuelSpeedUI speedUI;             // 대결 중 멈춤·재생·빠르게 버튼

        private CastleHUDPresenter hudPresenter;

        private readonly RunContext context = new RunContext();
        public RunContext Context => context;   // 콘솔 등 바깥에서 판 상태를 읽는다
        private StateMachine machine;
        private RunSave resumed;   // 이어하는 도전, 새 도전이면 null

        private CastleLayout layout;
        private CastleStatApplier statApplier;     // 기물 스탯을 성에 건다

        #region 런 준비

        /// <summary>데이터를 꺼내 성과 화면을 준비하고, 고른 종족으로 판을 시작한다 (뒤 단계가 앞 단계의 결과를 쓴다).</summary>
        private void Start()
        {
            LoadData();
            PrepareCastles();
            ConnectViews();
            FillContext();
            BeginRun();       // 시작 기물을 넣으며 성을 처음 만든다
            StartStates();    // 준비 상태로 바로 들어간다
        }

        /// <summary>RunScene 라벨로 올라온 기물·종족·판 규칙·성 규격·적 배치를 꺼낸다.</summary>
        private void LoadData()
        {
            allPieces = Managers.Resource.GetAll<PieceData>();
            factions = Managers.Resource.GetAll<FactionData>();
            map = Managers.Resource.Get<RunMapData>(Defines.Resource.Data.RUN_MAP);
            castleData = Managers.Resource.Get<CastleData>(Defines.Resource.Data.CASTLE_DATA);
            enemyCastles = Managers.Resource.Get<TextAsset>(Defines.Resource.Data.ENEMY_CASTLES);
        }

        /// <summary>고른 종족의 성로 우리 성을 준비하고 대결에 넘긴다.</summary>
        private void PrepareCastles()
        {
            castle.Init(castleData);
            DuelEventQueue duelEventQueue = new DuelEventQueue();   // 두 성과 대결이 함께 쓰는 사건 줄
            castleController.Init(duelEventQueue, EDuelSide.Player);
            context.Factions = factions;
            context.Faction = Managers.Player.SelectedFaction ?? testFaction;
            if (!string.IsNullOrEmpty(Pvp.PvpServer.DisplayName)) context.PlayerName = Pvp.PvpServer.DisplayName;   // 닉네임(없으면 임시 이름), 둘 다 없으면 "플레이어"
            resumed = RunSaveStore.Resuming;
            RunSaveStore.Resuming = null;
            if (resumed == null) Pvp.PvpServer.BeginRun();   // 새 도전이면 지난 도전을 정산하고 만난 상대 목록을 비운다
            FactionData faction = context.FactionOf(context.Faction);
            castleController.SetFaction(faction);
            context.Wallet = Managers.Player.Currency;
            duelController.Init(castleController, castle, faction, castleData, map, context.Wallet, duelEventQueue);
        }

        /// <summary>HUD를 잇고 빈 조립판을 만들어 조립 화면에 잇는다 (조립이 바뀌면 성이 먼저, 화면이 나중에 바뀐다).</summary>
        private void ConnectViews()
        {
            hudPresenter = new CastleHUDPresenter(context.Wallet, playerHUD);
            statApplier = new CastleStatApplier(castle.Stats);
            layout = castleData.CreateLayout(new EffectBank());
            layout.OnChanged += HandleLayoutChanged;
            workshop.Bind(layout, castleController, map.Fusions);
        }

        /// <summary>판 상태들이 함께 쓸 데이터·월드·창을 묶음에 담는다.</summary>
        private void FillContext()
        {
            context.Map = map;
            context.Deck = new RunDeck(allPieces, map);
            EnemyMatcher localMatcher = new EnemyMatcher(JsonUtility.FromJson<CastleSnapshotBook>(enemyCastles.text).Castles);
            context.Matcher = new PvpMatcher(localMatcher, allPieces, PvpServer.Upload, PvpServer.FindOpponent);
            context.Pieces = allPieces;
            context.CastleData = castleData;
            context.Layout = layout;
            context.Shop = new RunShop(context.Deck, context.Wallet, layout);
            context.Castle = castle;
            context.Duel = duelController;
            context.Scenery = scenery;
            context.CastleController = castleController;
            context.Camera = viewCamera;
            context.PrepPanel = prepPanel;
            context.ResultUI = resultUI;
            context.ShopUI = shopUI;
            context.PlayerHUD = playerHUD;
            context.InfoUI = infoUI;
            context.OutcomeUI = outcomeUI;
            context.SpeedUI = speedUI;
            context.ClockUI = clockUI;
            context.LogUI = logUI;
            context.Saver = new RunSaver(context);
        }

        #endregion

        #region 런 시작과 끝

        /// <summary>지난 도전의 골드를 비우고, 고른 종족의 덱·시작 패를 만들거나 저장한 도전을 되살린 뒤 배경을 그 종족의 땅으로 꾸민다.</summary>
        private void BeginRun()
        {
            FactionData faction = context.FactionOf(context.Faction);
            context.Wallet.TrySpend(ECurrencyType.Gold, context.Wallet.Get(ECurrencyType.Gold));
            if (resumed != null) context.Saver.Restore(resumed);
            else layout.Reset(context.Deck.Begin(faction));
            scenery.SetTheme(faction.Theme);
        }

        /// <summary>판 진행 상태를 등록하고 준비 상태부터 돌린다.</summary>
        private void StartStates()
        {
            machine = new StateMachine(new PrepState(context));
            machine.AddState(new DuelState(context));
            machine.AddState(new ResultState(context));
            machine.AddState(new RunEndState(context, QuitToTitle));
            context.Machine = machine;
        }

        /// <summary>판을 끝내거나 버리고, 배경음과 이 씬의 에셋을 쓰던 창을 치운 뒤 타이틀로 돌아간다.</summary>
        public void QuitToTitle()
        {
            if (Managers.Scene.IsTransitioning) return;
            Managers.Audio.StopBgm();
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

        /// <summary>조립이 바뀌면 모형·포탑·막사를 다시 만들고 스탯을 다시 건다.</summary>
        private void HandleLayoutChanged()
        {
            castleController.Rebuild(layout, duelController.EnemySide, duelController.PlayerSide, true);
            RefreshStats();
        }

        /// <summary>기물 스탯을 성에 다시 걸고 포탑을 맞춘 뒤, 싸우는 중이 아니니 체력을 가득 채운다.</summary>
        private void RefreshStats()
        {
            statApplier.Apply(layout);
            castleController.CombatStats.RefreshActions();
            castleController.Refill();
        }

        #endregion
    }
}
