using System;
using Pvp;
using RunStates;
using RunSystem;
using StateMachineSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using WagonSystem;

namespace Sim
{
    // 밸런스 시뮬레이션 진행: 타이틀에서 런을 시작하고, 판 상태를 보며 봇이 사고 놓고 매칭·다음을 눌러 정한 런 수만큼 빠르게 돌린다
    public class SimRunner : MonoBehaviour
    {
        private const int TITLE_WAIT_FRAMES = 2;   // 타이틀이 Start를 마칠 때까지 기다릴 프레임

        private static SimRunner instance;

        private SimSettings settings;
        private RunBot bot;
        private SimMatcher matcher;
        private SimStore store;
        private RunnerController runner;   // 지금 런, 타이틀이면 null
        private TitleController title;     // 런을 시작할 타이틀, 런 중이면 null
        private int titleFrames;
        private int runIndex;        // 시작한 런 수
        private int preppedRound;    // 봇이 준비를 마친 판, 새 런이면 0
        private bool attached;       // 이번 런 매칭을 봇 풀로 바꿔 끼웠는지
        private bool runEnded;       // 이번 런 정산을 셌는지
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
            bot = new RunBot(settings.Style, settings.Seed);
            matcher = new SimMatcher(settings.Seed);
            store = new SimStore(settings.Style);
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
            store.Save();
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
            if (title != null && ++titleFrames > TITLE_WAIT_FRAMES && !Managers.Scene.IsTransitioning)
            {
                EFaction faction = settings.Factions[runIndex % settings.Factions.Count];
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
                return;
            }
            if (!attached)
            {
                Attach(context);
            }
            State state = context.Machine.Current;
            if (state is PrepState && preppedRound != context.Record.Round)
            {
                bot.PlayPrep(context);
                preppedRound = context.Record.Round;
                context.PrepPanel.Depart();
            }
            else if (state is ResultState)
            {
                context.OutcomeUI.Next();
            }
            else if (state is RunEndState && !runEnded)
            {
                FinishRun(context);
            }
        }

        /// <summary>새 런의 매칭을 봇 배치 풀로 바꿔 끼운다.</summary>
        /// <param name="context">판 데이터</param>
        private void Attach(RunContext context)
        {
            matcher.BeginRun("bot-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            TextAsset wagons = Managers.Resource.Get<TextAsset>(Defines.Resource.Data.ENEMY_WAGONS);
            EnemyMatcher local = new EnemyMatcher(JsonUtility.FromJson<WagonSnapshotBook>(wagons.text).Wagons);
            context.Matcher = new PvpMatcher(local, context.Pieces, matcher.Upload, matcher.FindOpponent);
            attached = true;
            runEnded = false;
        }

        /// <summary>런을 세어 저장하고, 남았으면 정산을 넘겨 타이틀로 돌아간다.</summary>
        /// <param name="context">판 데이터</param>
        private void FinishRun(RunContext context)
        {
            runEnded = true;
            runIndex++;
            Progress = (float)runIndex / settings.TotalRuns;
            Status = $"{runIndex}/{settings.TotalRuns}런 · 대결 {store.Count}판 · 봇 배치 {matcher.PoolCount}개";
            store.Save();
            if (runIndex >= settings.TotalRuns)
            {
                Stop();
                OnFinished?.Invoke();
                return;
            }
            runner = null;
            context.OutcomeUI.Next();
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
