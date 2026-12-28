using System;
using System.Collections.Generic;
using System.Globalization;
using Pvp;
using RunStates;
using RunSystem;
using StateMachineSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using WagonSystem;

namespace Sim
{
    // 밸런스 시뮬레이션 진행: 타이틀에서 런을 시작하고, 판 상태를 보며 런마다 성향에 맞는 봇이 사고 놓고 매칭·다음을 눌러 정한 런 수만큼 빠르게 돌리며 판마다 기록을 남긴다
    public class SimRunner : MonoBehaviour
    {
        private const int TITLE_WAIT_FRAMES = 2;   // 타이틀이 Start를 마칠 때까지 기다릴 프레임
        private const float STALL_SECONDS = 60f;   // 한 단계가 실제 시간으로 이만큼 넘으면 그때 상황을 로그로 남긴다
        private const int RUN_SEED_STEP = 7919;    // 런마다 봇 씨앗 간격

        private static SimRunner instance;

        private SimSettings settings;
        private IRunBot bot;         // 이번 런 봇
        private EBotStyle style;     // 이번 런 봇 성향
        private PieceValueBook learnedBook;   // 배운 가치 봇이 쓸 가치표, 그 성향이 없으면 null
        private BoardEval meter;     // 모든 봇의 배치를 같은 점수표로 매긴다
        private PrepLog log;         // 이번 판 준비 기록
        private RoundRow pending;    // 준비를 마치고 대결 결과를 기다리는 판 기록
        private readonly HashSet<PlacedPart> beforeDuel = new HashSet<PlacedPart>();   // 대결 전에 놓여 있던 기물, 대결 뒤 합체를 센다
        private int recordedRound;   // 결과까지 적은 판
        private SimMatcher matcher;
        private SimStore store;
        private RunnerController runner;   // 지금 런, 타이틀이면 null
        private TitleController title;     // 런을 시작할 타이틀, 런 중이면 null
        private int titleFrames;
        private int runIndex;        // 시작한 런 수
        private int preppedRound;    // 봇이 준비를 마친 판, 새 런이면 0
        private bool attached;       // 이번 런 매칭을 봇 풀로 바꿔 끼웠는지
        private bool runEnded;       // 이번 런 정산을 셌는지
        private string phase = "";   // 지금 단계 (로그용)
        private float phaseStart;    // 지금 단계를 시작한 실제 시각
        private float phaseGameStart;
        private bool stallLogged;
        private float savedCapture;
        private int savedVSync;
        private int savedFrameRate;
        private bool savedBackground;

        public static bool IsRunning => instance != null;
        public static float Progress { get; private set; }   // 끝낸 런 비율 (0~1)
        public static string Status { get; private set; } = "";

        public event Action OnFinished;   // 정한 런을 다 돌았을 때

        /// <summary>설정대로 시뮬레이션을 시작한다 (서버를 끄고 게임 시간을 고정 간격으로 흘린다).</summary>
        /// <param name="settings">시뮬레이션 설정</param>
        public void Begin(SimSettings settings)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            this.settings = settings;
            matcher = new SimMatcher(settings.Seed);
            store = new SimStore(settings.OutputPath != "" ? settings.OutputPath : SimStore.PathOf(settings.StyleOf(0)));
            learnedBook = settings.Styles.Contains(EBotStyle.Learned) ? PieceValueBook.Load(settings.ValuesPath) : null;
            if (settings.Styles.Contains(EBotStyle.Learned) && learnedBook == null)
            {
                Debug.LogError($"[Sim] 배운 가치 성향인데 가치표를 읽지 못함: {settings.ValuesPath}");
            }
            runIndex = 0;
            Progress = 0f;
            Status = $"시작 · {settings.TotalRuns}런";
            PvpServer.Offline = true;
            PvpServer.OnDuelRecorded += HandleDuelRecorded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            ApplySpeed(true);
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                FindIn(SceneManager.GetSceneAt(i));
            }
        }

        /// <summary>시뮬레이션을 멈추고 지금까지의 기록을 저장한다.</summary>
        public void Stop()
        {
            if (instance != this)
            {
                return;
            }
            instance = null;
            store.Save(runIndex);
            PvpServer.Offline = false;
            PvpServer.OnDuelRecorded -= HandleDuelRecorded;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            ApplySpeed(false);
        }

        /// <summary>타이틀이면 다음 런을 시작하고, 런 중이면 지금 단계에 맞게 봇이 움직인다.</summary>
        private void Update()
        {
            if (instance != this)
            {
                return;
            }
            if (runner != null)
            {
                StepRun();
                return;
            }
            Track(title != null ? "타이틀" : "타이틀 기다림", null);
            if (title != null && ++titleFrames > TITLE_WAIT_FRAMES && !Managers.Scene.IsTransitioning)
            {
                EFaction faction = settings.FactionOf(runIndex);
                title.StartRun(faction);
                title = null;
            }
        }

        /// <summary>판 상태를 보고 준비면 사고 놓고 매칭을, 결과면 다음을, 정산이면 런을 세고 다음 런으로 넘긴다.</summary>
        private void StepRun()
        {
            RunContext context = runner.Context;
            if (context.Machine == null)
            {
                Track("런 준비", null);
                return;
            }
            if (!attached)
            {
                Attach(context);
            }
            State state = context.Machine.Current;
            Track($"판 {context.Record.Round} {state.GetType().Name}", context);
            if (state is PrepState && preppedRound != context.Record.Round)
            {
                log = new PrepLog(context.Shop.Gold);
                bot.PlayPrep(context, log);
                preppedRound = context.Record.Round;
                pending = CaptureRound(context);
                beforeDuel.Clear();
                beforeDuel.UnionWith(context.Layout.Placed);
                context.PrepPanel.Depart();
            }
            else if (state is ResultState)
            {
                FinishRound(context);
                context.OutcomeUI.Next();
            }
            else if (state is RunEndState && !runEnded)
            {
                FinishRun(context);
            }
        }

        /// <summary>단계가 바뀌면 한 줄 남기고, 한 단계가 너무 오래가면 그때 상황을 한 번 남긴다.</summary>
        /// <param name="next">지금 단계</param>
        /// <param name="context">판 데이터, 런 밖이면 null</param>
        private void Track(string next, RunContext context)
        {
            if (next != phase)
            {
                Debug.Log($"[Sim] 런 {runIndex + 1}/{settings.TotalRuns} · {next}");
                phase = next;
                phaseStart = Time.realtimeSinceStartup;
                phaseGameStart = Time.time;
                stallLogged = false;
                return;
            }
            if (stallLogged || Time.realtimeSinceStartup - phaseStart < STALL_SECONDS)
            {
                return;
            }
            stallLogged = true;
            string detail = $"게임 {Time.time - phaseGameStart:0}초 · 씬 전환 {Managers.Scene.IsTransitioning} · 타이틀 {title != null} · 씬 [{LoadedScenes()}]";
            if (context != null)
            {
                DuelController duel = context.Duel;
                detail += $" · 싸움 {duel.IsFighting} · 시계 {duel.Clock:0.0} · 둘 다 앉음 {duel.IsSeated} · 우리 자세 끝 {context.WagonController.Animation.IsSettled}"
                    + $" · 적 자세 끝 {(duel.EnemyWagonController != null ? duel.EnemyWagonController.Animation.IsSettled.ToString() : "없음")} · 달리기 {context.Treadmill.Speed:0.0}";
            }
            Debug.LogWarning($"[Sim] {phase}에서 {STALL_SECONDS:0}초 넘게 멈춤 · {detail}");
        }

        /// <summary>지금 올라온 씬과 다 올라왔는지를 글로 준다 (멈춤 로그용).</summary>
        /// <returns>"이름(다 올라옴 여부)" 목록</returns>
        private static string LoadedScenes()
        {
            string[] names = new string[SceneManager.sceneCount];
            for (int i = 0; i < names.Length; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                names[i] = $"{scene.name}({(scene.isLoaded ? "올라옴" : "올리는 중")})";
            }
            return string.Join(", ", names);
        }

        /// <summary>새 런의 매칭을 봇 배치 풀로 바꿔 끼운다.</summary>
        /// <param name="context">판 데이터</param>
        private void Attach(RunContext context)
        {
            matcher.BeginRun("bot-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            TextAsset wagons = Managers.Resource.Get<TextAsset>(Defines.Resource.Data.ENEMY_WAGONS);
            EnemyMatcher local = new EnemyMatcher(JsonUtility.FromJson<WagonSnapshotBook>(wagons.text).Wagons);
            context.Matcher = new PvpMatcher(local, context.Pieces, matcher.Upload, matcher.FindOpponent);
            style = settings.StyleOf(runIndex);
            bot = CreateBot(style, context);
            meter = new BoardEval(PieceValues.FromPrices(context.Pieces), ScoreWeights.Default, context.Map.Fusions);
            pending = null;
            recordedRound = 0;
            attached = true;
            runEnded = false;
        }

        /// <summary>성향에 맞는 봇을 만든다 (런마다 씨앗을 달리한다).</summary>
        /// <param name="botStyle">봇 성향</param>
        /// <param name="context">이번 런 판 묶음</param>
        /// <returns>봇</returns>
        private IRunBot CreateBot(EBotStyle botStyle, RunContext context)
        {
            if (botStyle == EBotStyle.Score || botStyle == EBotStyle.Learned)
            {
                if (botStyle == EBotStyle.Learned && learnedBook == null)
                {
                    throw new InvalidOperationException("배운 가치 봇에 쓸 가치표가 없습니다: " + settings.ValuesPath);
                }
                ScoreWeights weights = ScoreWeights.Default;
                PieceValues values = botStyle == EBotStyle.Learned ? PieceValues.FromBook(learnedBook, context.Pieces) : PieceValues.FromPrices(context.Pieces);
                return new ScoreBot(new BoardEval(values, weights, context.Map.Fusions), weights);
            }
            return new RunBot(botStyle, settings.Seed + runIndex * RUN_SEED_STEP);
        }

        /// <summary>준비를 마친 때의 골드·칸·배치 점수로 판 기록을 만든다.</summary>
        /// <param name="context">지금 판 묶음</param>
        /// <returns>대결 결과를 기다리는 판 기록</returns>
        private RoundRow CaptureRound(RunContext context)
        {
            int round = context.Record.Round;
            int free = BoardEval.CountDeck(context.Layout, out int used);
            return new RoundRow(matcher.BotId, style.ToString(), context.Faction.ToString(), round, log, context.Shop.Gold, used, free, meter.Score(context.Layout, round));
        }

        /// <summary>대결 결과와 대결 뒤 생긴 합체·변신 기물 수를 판 기록에 채워 쌓는다 (판마다 한 번).</summary>
        /// <param name="context">지금 판 묶음</param>
        private void FinishRound(RunContext context)
        {
            RunRecord record = context.Record;
            if (pending == null || recordedRound == record.Round)
            {
                return;
            }
            int fusions = 0;
            foreach (PlacedPart part in context.Layout.Placed)
            {
                if (!beforeDuel.Contains(part))
                {
                    fusions++;
                }
            }
            pending.Finish(fusions, context.Won, record.Trophies, record.Hearts);
            store.AddRound(pending);
            recordedRound = record.Round;
            pending = null;
        }

        /// <summary>런을 세어 저장하고, 남았으면 정산을 넘겨 타이틀로 돌아간다.</summary>
        /// <param name="context">판 데이터</param>
        private void FinishRun(RunContext context)
        {
            runEnded = true;
            runIndex++;
            Progress = (float)runIndex / settings.TotalRuns;
            Status = $"{runIndex}/{settings.TotalRuns}런 · 대결 {store.Count}판 · 봇 배치 {matcher.PoolCount}개 · 방금 {style}";
            store.AddRun(CaptureRun(context));
            store.Save(runIndex);
            if (runIndex >= settings.TotalRuns)
            {
                Stop();
                OnFinished?.Invoke();
                return;
            }
            runner = null;
            context.OutcomeUI.Next();
        }

        /// <summary>끝난 런의 결과와 마지막 배치를 기록 한 줄로 만든다.</summary>
        /// <param name="context">판 데이터</param>
        /// <returns>런 결과</returns>
        private RunRow CaptureRun(RunContext context)
        {
            RunRecord record = context.Record;
            WagonLayout layout = context.Layout;
            WagonSnapshot snapshot = new WagonSnapshot { Name = matcher.BotId, Faction = context.Faction, Round = record.Round };
            snapshot.Capture(layout);
            List<Vector2Int> chassis = new List<Vector2Int>();
            for (int x = 0; x < layout.GridSize.x; x++)
            {
                for (int y = 0; y < layout.GridSize.y; y++)
                {
                    if (layout.Board.IsChassis(new Vector2Int(x, y)))
                    {
                        chassis.Add(new Vector2Int(x, y));
                    }
                }
            }
            string time = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
            return new RunRow(matcher.BotId, Application.version, style.ToString(), context.Faction.ToString(), record.Round, record.Trophies, record.Hearts,
                record.IsCleared, layout.GridSize, chassis, JsonUtility.ToJson(snapshot), time);
        }

        /// <summary>새로 올라온 씬에서 타이틀이나 런을 찾는다.</summary>
        /// <param name="scene">올라온 씬</param>
        /// <param name="mode">올리는 방식</param>
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            FindIn(scene);
        }

        /// <summary>그 씬에 런이 있으면 새 런으로, 타이틀이 있으면 런을 시작할 곳으로 잡는다 (전환 중 남아 있는 옛 씬은 보지 않는다).</summary>
        /// <param name="scene">찾을 씬</param>
        private void FindIn(Scene scene)
        {
            HideView(scene);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                RunnerController foundRunner = root.GetComponentInChildren<RunnerController>();
                if (foundRunner != null)
                {
                    runner = foundRunner;
                    title = null;
                    preppedRound = 0;
                    attached = false;
                    return;
                }
                TitleController foundTitle = root.GetComponentInChildren<TitleController>();
                if (foundTitle != null && runner == null)
                {
                    title = foundTitle;
                    titleFrames = 0;
                    return;
                }
            }
        }

        /// <summary>그 씬 카메라가 아무것도 그리지 않게 한다 (카메라를 끄면 화면 좌표를 쓰는 코드가 깨져서 켠 채로 둔다).</summary>
        /// <param name="scene">씬</param>
        private static void HideView(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Camera view in root.GetComponentsInChildren<Camera>(true))
                {
                    view.cullingMask = 0;
                }
            }
        }

        /// <summary>봇이 남긴 대결 기록을 파일용으로 모은다.</summary>
        /// <param name="record">대결 기록</param>
        private void HandleDuelRecorded(DuelRecord record)
        {
            store.Add(record, matcher.BotId, matcher.LastOpponentId);
        }

        /// <summary>프레임마다 같은 게임 시간을 흘리고 프레임 제한을 풀거나, 원래대로 돌린다.</summary>
        /// <param name="on">빠르게 돌릴지</param>
        private void ApplySpeed(bool on)
        {
            if (on)
            {
                savedCapture = Time.captureDeltaTime;
                savedVSync = QualitySettings.vSyncCount;
                savedFrameRate = Application.targetFrameRate;
                savedBackground = Application.runInBackground;
                Time.captureDeltaTime = settings.StepSeconds;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                Application.runInBackground = true;
                return;
            }
            Time.captureDeltaTime = savedCapture;
            QualitySettings.vSyncCount = savedVSync;
            Application.targetFrameRate = savedFrameRate;
            Application.runInBackground = savedBackground;
        }

        /// <summary>Play를 끄거나 지워질 때 기록을 저장하고 설정을 돌린다.</summary>
        private void OnDestroy()
        {
            Stop();
        }
    }
}
