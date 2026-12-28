using System;
using System.Collections.Generic;
using System.IO;
using Items;
using Pvp;
using RunSystem;
using Sim;
using UISystem;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace PvpStats
{
    // 개발자용 PvP 통계 창: 서버(유저) 또는 시뮬레이션 대결 기록으로 기물 선택률·승률·승률 차, 산점도, 종족·판별 승률, 기물 상세, 런 마지막 배치를 보여 주고 시뮬레이션을 돌린다
    public class PvpStatsWindow : EditorWindow
    {
        private const float ROW_HEIGHT = 28f;
        private const float CHART_MARGIN = 40f;
        private const string COMMON_NAME = "공용";   // 공용은 종족 에셋이 없어 이름을 따로 둔다
        private static readonly string[] TABS = { "기물", "산점도", "종족", "판", "배치", "런", "가치" };
        private static readonly string[] SOURCES = { "서버 (유저)", "Play 시뮬 (무작위)", "Play 시뮬 (등급 우선)", "Play 시뮬 (점수형)", "시뮬 묶음", "시뮬 누적 (밸런스별)" };
        private static readonly string[] STYLES = { "무작위", "등급 우선", "점수형", "배운 가치" };   // EBotStyle 순서
        private static readonly EFaction[] PLAYABLE = { EFaction.Orc, EFaction.Elf, EFaction.Demon, EFaction.Dwarf, EFaction.Human, EFaction.Pirate, EFaction.Undead };
        private static readonly string[] COLUMNS = { "", "이름", "종족", "등급", "선택률", "승률", "승률 차", "±", "피해 비중", "표본" };
        private static readonly float[] WIDTHS = { 32f, 170f, 70f, 60f, 70f, 70f, 70f, 60f, 80f, 60f };
        private static readonly EItemGrade[] GRADES = { EItemGrade.Normal, EItemGrade.Rare, EItemGrade.Unique, EItemGrade.Legend, EItemGrade.Mythic };
        private const float DETAIL_WIDTH = 320f;     // 오른쪽 기물 상세 패널 폭
        private const float RUN_LIST_WIDTH = 300f;   // 배치 탭 왼쪽 런 목록 폭
        private const int TAB_PIECES = 0;
        private const int TAB_SCATTER = 1;
        private const int TAB_LAYOUTS = 4;
        private const int TAB_VALUES = 6;
        private const string VALUES_FOLDER = "Library/PvpStats/values";   // 저장한 가치표
        private static readonly float[] VALUE_WIDTHS = { 170f, 60f, 60f, 50f, 70f, 70f, 70f };
        private const float BALANCE_CHART_HEIGHT = 220f;   // 런 탭의 버틴 비율 꺾은선 높이
        private static readonly float[] GROUP_WIDTHS = { 110f, 60f, 60f, 70f, 90f, 80f };
        private static readonly float[] ECONOMY_WIDTHS = { 40f, 50f, 70f, 60f, 60f, 70f, 50f, 50f, 50f, 70f, 60f };
        private static readonly Color[] factionColors =
        {
            new Color(0.95f, 0.45f, 0.35f), new Color(0.45f, 0.75f, 0.95f), new Color(0.55f, 0.9f, 0.45f), new Color(0.95f, 0.8f, 0.3f),
            new Color(0.8f, 0.5f, 0.95f), new Color(0.4f, 0.9f, 0.85f), new Color(0.95f, 0.6f, 0.8f), new Color(0.75f, 0.75f, 0.75f)
        };

        private readonly DuelCache cache = new DuelCache();
        [SerializeField] private SimSettings simSettings = new SimSettings();   // Play로 도메인이 다시 올라와도 남는다
        [SerializeField] private EDataSource source;
        [SerializeField] private bool simFoldout = true;
        [SerializeField] private SimSettings batchSettings = new SimSettings();
        [SerializeField] private int processCount = 6;
        [SerializeField] private SimBatch batch = new SimBatch();
        [SerializeField] private string batchFolder = "";   // 통계를 볼 묶음 폴더
        [SerializeField] private string poolHash = "";      // 누적에서 볼 밸런스 지문
        [SerializeField] private List<string> excludedBatches = new List<string>();   // 누적에서 뺀 묶음 이름
        private List<PoolEntry> poolEntries = new List<PoolEntry>();
        private List<BalanceVersion> versions = new List<BalanceVersion>();
        private string currentHash = "";   // 지금 프로젝트의 밸런스 지문
        private string currentCommit = "";
        private string buildHash = "";     // 시뮬 빌드에 들어간 밸런스 지문, 예전 빌드면 ""
        private string versionName = "";   // 이름 칸에 적는 중인 값
        private Vector2 poolScroll;
        private LearnResult learned;   // 「가치」 탭에서 마지막으로 배운 결과
        private Vector2 valuesScroll;
        private List<DuelRow> simRows = new List<DuelRow>();
        private List<RunRow> runs = new List<RunRow>();   // 시뮬 런 결과와 마지막 배치, 서버면 비어 있음
        private List<RoundRow> rounds = new List<RoundRow>();   // 시뮬 판마다 준비·결과, 서버면 비어 있음
        private string runStyle = "";   // 런 탭에서 볼 봇 성향, 비면 전체
        private Vector2 balanceScroll;
        private bool batchWasRunning;
        private readonly StatsFilter filter = new StatsFilter();
        private readonly Dictionary<string, WagonPartData> pieces = new Dictionary<string, WagonPartData>();
        private readonly Dictionary<string, string> factionNames = new Dictionary<string, string>();   // EFaction 이름 → 한글 이름

        private List<DuelRow> filtered = new List<DuelRow>();
        private List<PieceStat> pieceStats = new List<PieceStat>();
        private List<PieceStat> shownStats = new List<PieceStat>();   // 검색·등급·기물 종족으로 거른 기물 통계
        private string selectedId = "";   // 상세를 볼 기물, 없으면 ""
        private PieceDetail detail;
        private RunRow selectedRun;      // 배치 탭에서 고른 런
        private WagonSnapshot selectedLayout;
        private Dictionary<string, double> selectedDamage = new Dictionary<string, double>();
        private Vector2 detailScroll;
        private Vector2 runScroll;
        private FactionStat factionStat = new FactionStat();
        private List<RoundStat> roundStats = new List<RoundStat>();
        private bool dirty = true;
        private int tab;
        private int sortColumn = 4;
        private bool sortDescending = true;
        private Vector2 scroll;
        private string status = "";

        private List<DuelRow> Rows => source == EDataSource.Server ? cache.Rows : simRows;   // 지금 고른 출처의 기록 (시뮬이면 Play 파일이나 묶음 폴더)
        private EBotStyle SimStyle => source == EDataSource.SimRandom ? EBotStyle.Random : source == EDataSource.SimScore ? EBotStyle.Score : EBotStyle.Grade;

        // 통계를 볼 기록 출처
        private enum EDataSource
        {
            Server,      // 서버에 쌓인 유저 기록
            SimRandom,   // 무작위 봇 시뮬레이션
            SimGrade,    // 등급 우선 봇 시뮬레이션
            SimScore,    // 점수형 봇 시뮬레이션
            Batch,       // 시뮬 빌드 묶음
            Pool,        // 같은 밸런스 지문의 묶음을 모두 합친 누적
        }

        /// <summary>메뉴에서 창을 연다.</summary>
        [MenuItem("Tools/PvP 통계")]
        public static void Open()
        {
            GetWindow<PvpStatsWindow>("PvP 통계");
        }

        /// <summary>저장한 기록과 기물·종족 에셋을 읽는다.</summary>
        private void OnEnable()
        {
            wantsMouseMove = true;
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
            if (simSettings.Factions.Count == 0)
            {
                simSettings.Factions.AddRange(PLAYABLE);
            }
            if (batchSettings.Factions.Count == 0)
            {
                batchSettings.Factions.AddRange(PLAYABLE);
            }
            if (batchSettings.Styles.Count == 0)
            {
                batchSettings.Styles.Add(EBotStyle.Score);
            }
            batchWasRunning = batch.IsRunning;
            cache.Load();
            LoadAssets();
            status = cache.Rows.Count > 0 ? $"저장된 기록 {cache.Rows.Count}판" : "새로고침을 눌러 기록을 받으세요";
            if (source == EDataSource.Batch || source == EDataSource.Pool)
            {
                RefreshPool();
            }
            if (source != EDataSource.Server)
            {
                LoadSim();
            }
            dirty = true;
        }

        /// <summary>Play 상태 구독을 푼다.</summary>
        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeChanged;
        }

        /// <summary>시뮬레이션이 도는 동안 진행 막대를 다시 그리고, 묶음이 끝나면 그 기록을 다시 읽는다.</summary>
        private void Update()
        {
            if (SimRunner.IsRunning)
            {
                Repaint();
            }
            if (!batchWasRunning)
            {
                return;
            }
            if (batch.Poll())
            {
                Repaint();
            }
            if (!batch.IsRunning)
            {
                batchWasRunning = false;
                if ((source == EDataSource.Batch && batchFolder == batch.Folder) || source == EDataSource.Pool)
                {
                    RefreshPool();
                    LoadSim();
                }
            }
        }

        /// <summary>Play가 끝나면 시뮬레이션 기록을 다시 읽는다.</summary>
        /// <param name="change">Play 상태 변화</param>
        private void HandlePlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode && source != EDataSource.Server)
            {
                LoadSim();
            }
        }

        /// <summary>거르기 줄과 고른 탭을 그린다.</summary>
        private void OnGUI()
        {
            if (Event.current.type == EventType.MouseMove)
            {
                Repaint();
            }
            DrawToolbar();
            DrawSearchBar();
            if (source == EDataSource.Batch || source == EDataSource.Pool)
            {
                DrawBatchPanel();
                if (source == EDataSource.Pool)
                {
                    DrawPoolPanel();
                }
            }
            else if (source != EDataSource.Server)
            {
                DrawSimPanel();
            }
            if (dirty)
            {
                Recalculate();
            }
            tab = GUILayout.Toolbar(tab, TABS);
            EditorGUILayout.LabelField($"집계 {filtered.Count}판 (계정마다 하루 {DuelStats.MAX_PER_ACCOUNT_DAY}판까지)", EditorStyles.miniLabel);
            switch (tab)
            {
                case TAB_PIECES:
                case TAB_SCATTER:
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUILayout.VerticalScope())
                        {
                            if (tab == TAB_PIECES)
                            {
                                DrawPieces();
                            }
                            else
                            {
                                DrawScatter();
                            }
                        }
                        if (detail != null)
                        {
                            DrawDetail();
                        }
                    }
                    break;
                case 2:
                    DrawFactions();
                    break;
                case 3:
                    DrawRounds();
                    break;
                case TAB_LAYOUTS:
                    DrawLayouts();
                    break;
                case TAB_VALUES:
                    DrawValues();
                    break;
                default:
                    DrawRunBalance();
                    break;
            }
        }

        /// <summary>새로고침·버전·종족·판 범위·최소 표본을 그린다.</summary>
        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                source = (EDataSource)EditorGUILayout.Popup((int)source, SOURCES, EditorStyles.toolbarPopup, GUILayout.Width(120f));
                if (EditorGUI.EndChangeCheck())
                {
                    HandleSourceChanged();
                }
                if (source == EDataSource.Batch)
                {
                    DrawBatchPopup();
                }
                else if (source == EDataSource.Pool)
                {
                    DrawVersionPopup();
                }
                using (new EditorGUI.DisabledScope(cache.IsFetching))
                {
                    if (GUILayout.Button(cache.IsFetching ? "받는 중…" : "새로고침", EditorStyles.toolbarButton, GUILayout.Width(70f)))
                    {
                        HandleRefreshClicked();
                    }
                }
                GUILayout.Label(status, EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
            }
            EditorGUI.BeginChangeCheck();
            using (new EditorGUILayout.HorizontalScope())
            {
                filter.Version = Popup("버전", filter.Version, Versions(), 200f);
                filter.Faction = Popup("종족", filter.Faction, Factions(), 200f);
                EditorGUIUtility.labelWidth = 40f;
                filter.MinRound = Mathf.Max(1, EditorGUILayout.IntField("판", filter.MinRound, GUILayout.Width(80f)));
                EditorGUIUtility.labelWidth = 12f;
                filter.MaxRound = Mathf.Max(filter.MinRound, EditorGUILayout.IntField("~", filter.MaxRound, GUILayout.Width(52f)));
                EditorGUIUtility.labelWidth = 60f;
                filter.MinSamples = Mathf.Max(1, EditorGUILayout.IntField("최소 표본", filter.MinSamples, GUILayout.Width(110f)));
                EditorGUIUtility.labelWidth = 0f;
            }
            if (EditorGUI.EndChangeCheck())
            {
                dirty = true;
            }
        }

        /// <summary>출처를 바꾸면 그 기록을 읽고 다시 집계한다 (버전·종족 거르기는 비운다).</summary>
        private void HandleSourceChanged()
        {
            filter.Version = "";
            filter.Faction = "";
            if (source == EDataSource.Server)
            {
                status = $"저장된 기록 {cache.Rows.Count}판";
                runs = new List<RunRow>();
                rounds = new List<RoundRow>();
                SelectRun(null);
            }
            else
            {
                if (source == EDataSource.Batch || source == EDataSource.Pool)
                {
                    RefreshPool();
                }
                LoadSim();
            }
            dirty = true;
        }

        /// <summary>고른 성향의 Play 시뮬 파일, 고른 묶음 폴더, 또는 고른 밸런스의 누적 묶음 기록을 읽는다.</summary>
        private void LoadSim()
        {
            if (source == EDataSource.Pool)
            {
                List<string> folders = BatchPool.FoldersOf(poolEntries, poolHash, excludedBatches);
                simRows = SimStore.LoadFolders(folders);
                runs = SimStore.LoadRunsFolders(folders);
                rounds = SimStore.LoadRoundsFolders(folders);
            }
            else
            {
                simRows = source == EDataSource.Batch ? SimStore.LoadFolder(batchFolder) : SimStore.Load(SimStore.PathOf(SimStyle));
                runs = source == EDataSource.Batch ? SimStore.LoadRunsFolder(batchFolder) : SimStore.LoadRuns(SimStore.PathOf(SimStyle));
                rounds = source == EDataSource.Batch ? SimStore.LoadRoundsFolder(batchFolder) : SimStore.LoadRounds(SimStore.PathOf(SimStyle));
            }
            runStyle = "";
            SelectRun(null);
            status = $"시뮬 기록 {simRows.Count}판";
            dirty = true;
            Repaint();
        }

        /// <summary>시뮬레이션 설정·시작·멈춤·진행·기록 지우기를 그린다.</summary>
        private void DrawSimPanel()
        {
            simFoldout = EditorGUILayout.Foldout(simFoldout, "시뮬레이션 돌리기", true);
            if (!simFoldout)
            {
                return;
            }
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                DrawFactionToggles(simSettings);
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUIUtility.labelWidth = 90f;
                    simSettings.RunsPerFaction = Mathf.Clamp(EditorGUILayout.IntField("종족마다 런 수", simSettings.RunsPerFaction, GUILayout.Width(150f)), 1, 1000);
                    EditorGUIUtility.labelWidth = 0f;
                    GUILayout.Label($"= {simSettings.TotalRuns}런", EditorStyles.miniLabel);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("기록 지우기", GUILayout.Width(80f)) && EditorUtility.DisplayDialog("시뮬 기록 지우기", $"{SOURCES[(int)source]} 기록 {simRows.Count}판을 지울까요?", "지우기", "취소"))
                    {
                        SimStore.Clear(SimStore.PathOf(SimStyle));
                        LoadSim();
                    }
                    if (GUILayout.Button("시작", GUILayout.Width(60f)))
                    {
                        simSettings.Styles.Clear();
                        simSettings.Styles.Add(SimStyle);
                        simSettings.Seed = Environment.TickCount;
                        SimLauncher.Start(simSettings);
                    }
                }
            }
            if (SimRunner.IsRunning)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    Rect bar = GUILayoutUtility.GetRect(0f, 18f, GUILayout.ExpandWidth(true));
                    EditorGUI.ProgressBar(bar, SimRunner.Progress, SimRunner.Status);
                    if (GUILayout.Button("멈춤", GUILayout.Width(60f)))
                    {
                        EditorApplication.ExitPlaymode();
                    }
                }
            }
        }

        /// <summary>돌릴 종족 버튼 줄을 그린다.</summary>
        /// <param name="settings">고친 종족을 담을 설정</param>
        private void DrawFactionToggles(SimSettings settings)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (EFaction faction in PLAYABLE)
                {
                    bool on = settings.Factions.Contains(faction);
                    if (GUILayout.Toggle(on, FactionName(faction.ToString()), EditorStyles.miniButton, GUILayout.Width(56f)) != on)
                    {
                        if (on)
                        {
                            settings.Factions.Remove(faction);
                        }
                        else
                        {
                            settings.Factions.Add(faction);
                        }
                    }
                }
            }
        }

        /// <summary>섞어 돌릴 봇 성향 버튼을 그린다 (하나는 꼭 남는다, 여럿이면 서로 맞붙는다).</summary>
        /// <param name="settings">고친 성향을 담을 설정</param>
        private void DrawStyleToggles(SimSettings settings)
        {
            for (int i = 0; i < STYLES.Length; i++)
            {
                EBotStyle style = (EBotStyle)i;
                bool on = settings.Styles.Contains(style);
                if (GUILayout.Toggle(on, STYLES[i], EditorStyles.miniButton, GUILayout.Width(64f)) == on)
                {
                    continue;
                }
                if (!on)
                {
                    settings.Styles.Add(style);
                }
                else if (settings.Styles.Count > 1)
                {
                    settings.Styles.Remove(style);
                }
            }
        }

        /// <summary>통계를 볼 묶음 폴더를 고르는 목록을 그린다 (새것이 위).</summary>
        private void DrawBatchPopup()
        {
            string[] folders = Directory.Exists(SimStore.BATCH_FOLDER) ? Directory.GetDirectories(SimStore.BATCH_FOLDER) : new string[0];
            Array.Sort(folders);
            Array.Reverse(folders);
            string[] names = Array.ConvertAll(folders, folder => Path.GetFileName(folder));
            int index = Array.IndexOf(folders, batchFolder);
            int picked = EditorGUILayout.Popup(index, names, EditorStyles.toolbarPopup, GUILayout.Width(170f));
            if (picked != index && picked >= 0)
            {
                batchFolder = folders[picked];
                filter.Version = "";
                filter.Faction = "";
                LoadSim();
            }
        }

        /// <summary>시뮬 빌드·묶음 설정·시작·멈춤·프로세스별 진행·묶음 지우기를 그린다.</summary>
        private void DrawBatchPanel()
        {
            simFoldout = EditorGUILayout.Foldout(simFoldout, "시뮬 묶음 돌리기 (화면 없는 빌드 여러 개)", true);
            if (!simFoldout)
            {
                return;
            }
            bool running = batch.IsRunning;
            using (new EditorGUI.DisabledScope(running || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    DrawStyleToggles(batchSettings);
                    GUILayout.FlexibleSpace();
                    GUILayout.Label(SimBuilder.Exists ? $"빌드 {SimBuilder.BuiltAt}" : "빌드 없음", EditorStyles.miniLabel);
                    if (GUILayout.Button(SimBuilder.Exists ? "다시 빌드" : "빌드", GUILayout.Width(80f))
                        && EditorUtility.DisplayDialog("시뮬 빌드", "Addressables와 시뮬 전용 빌드를 만듭니다 (처음엔 10~20분). 코드나 기물을 바꿨으면 다시 빌드해야 반영됩니다.", "빌드", "취소"))
                    {
                        SimBuilder.Build();
                        RefreshPool();
                        GUIUtility.ExitGUI();
                    }
                }
                if (SimBuilder.Exists && buildHash == "")
                {
                    EditorGUILayout.HelpBox("이 빌드에는 밸런스 지문이 없습니다 (예전 빌드). 다시 빌드해야 묶음이 누적에 들어갑니다.", MessageType.Warning);
                }
                else if (SimBuilder.Exists && buildHash != currentHash)
                {
                    EditorGUILayout.HelpBox("빌드가 지금 기물 데이터와 다릅니다. 이대로 돌리면 빌드 때 밸런스로 쌓이니, 지금 데이터로 쌓으려면 다시 빌드하세요.", MessageType.Warning);
                }
                DrawFactionToggles(batchSettings);
                if (batchSettings.Styles.Contains(EBotStyle.Learned))
                {
                    DrawValuesPopup();
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUIUtility.labelWidth = 90f;
                    batchSettings.RunsPerFaction = Mathf.Clamp(EditorGUILayout.IntField("종족마다 런 수", batchSettings.RunsPerFaction, GUILayout.Width(150f)), 1, 100000);
                    EditorGUIUtility.labelWidth = 60f;
                    processCount = Mathf.Clamp(EditorGUILayout.IntField("동시 실행", processCount, GUILayout.Width(100f)), 1, 16);
                    EditorGUIUtility.labelWidth = 70f;
                    batchSettings.StepSeconds = Mathf.Clamp(EditorGUILayout.FloatField("프레임(초)", batchSettings.StepSeconds, GUILayout.Width(130f)), 0.005f, 0.2f);
                    EditorGUIUtility.labelWidth = 0f;
                    GUILayout.Label($"= {batchSettings.TotalRuns}런", EditorStyles.miniLabel);
                    GUILayout.FlexibleSpace();
                    using (new EditorGUI.DisabledScope(source != EDataSource.Batch || batchFolder == "" || !Directory.Exists(batchFolder)))
                    {
                        if (GUILayout.Button("묶음 지우기", GUILayout.Width(80f)) && EditorUtility.DisplayDialog("시뮬 묶음 지우기", $"{Path.GetFileName(batchFolder)} 기록 {simRows.Count}판을 지울까요?", "지우기", "취소"))
                        {
                            Directory.Delete(batchFolder, true);
                            batchFolder = "";
                            LoadSim();
                        }
                    }
                    bool missingValues = batchSettings.Styles.Contains(EBotStyle.Learned) && (batchSettings.ValuesPath == "" || !File.Exists(batchSettings.ValuesPath));
                    using (new EditorGUI.DisabledScope(!SimBuilder.Exists || batchSettings.Factions.Count == 0 || missingValues))
                    {
                        if (GUILayout.Button("시작", GUILayout.Width(60f)))
                        {
                            batch.Start(batchSettings, processCount);
                            batchWasRunning = true;
                            batchFolder = batch.Folder;
                            RefreshPool();
                            LoadSim();
                        }
                    }
                }
            }
            DrawBatchProgress(running);
        }

        /// <summary>지금 지문·커밋·빌드 지문과 묶음 목록을 다시 읽고, 새 지문에 버전 번호를 붙인다.</summary>
        private void RefreshPool()
        {
            currentHash = BalancePrint.Current();
            currentCommit = BalancePrint.Commit();
            BatchInfo build = BatchInfo.Load(BalancePrint.BUILD_PRINT_PATH);
            buildHash = build != null ? build.BalanceHash ?? "" : "";
            poolEntries = BatchPool.Scan(SimStore.BATCH_FOLDER);
            versions = BatchPool.LoadVersions(BatchPool.VERSIONS_PATH);
            if (BatchPool.Number(versions, poolEntries))
            {
                BatchPool.SaveVersions(BatchPool.VERSIONS_PATH, versions);
            }
            if (poolHash == "" || (poolHash != currentHash && BatchPool.Find(versions, poolHash) == null))
            {
                poolHash = currentHash;
            }
            BalanceVersion picked = BatchPool.Find(versions, poolHash);
            versionName = picked != null ? picked.Name : "";
        }

        /// <summary>누적에서 볼 밸런스 버전을 고르는 목록을 그린다 (새 번호가 위, 지금 데이터 표시).</summary>
        private void DrawVersionPopup()
        {
            List<string> hashes = new List<string>();
            List<string> names = new List<string>();
            if (BatchPool.Find(versions, currentHash) == null)
            {
                hashes.Add(currentHash);
                names.Add("새 밸런스 · 지금 · 아직 묶음 없음");
            }
            for (int i = versions.Count - 1; i >= 0; i--)
            {
                BalanceVersion version = versions[i];
                hashes.Add(version.Hash);
                names.Add($"밸런스 {version.Number}" + (version.Name != "" ? $" · {version.Name}" : "") + $" ({version.Since}~)" + (version.Hash == currentHash ? " · 지금" : ""));
            }
            int index = hashes.IndexOf(poolHash);
            int picked = EditorGUILayout.Popup(index, names.ToArray(), EditorStyles.toolbarPopup, GUILayout.Width(260f));
            if (picked != index && picked >= 0)
            {
                poolHash = hashes[picked];
                BalanceVersion version = BatchPool.Find(versions, poolHash);
                versionName = version != null ? version.Name : "";
                filter.Version = "";
                filter.Faction = "";
                LoadSim();
            }
        }

        /// <summary>누적 버전의 이름·합친 양, 그 버전 묶음의 넣기/빼기, 지문 없는 묶음을 그린다.</summary>
        private void DrawPoolPanel()
        {
            BalanceVersion version = BatchPool.Find(versions, poolHash);
            List<PoolEntry> mine = poolEntries.FindAll(entry => entry.Hash == poolHash && poolHash != "");
            List<PoolEntry> unknown = poolEntries.FindAll(entry => entry.Hash == "");
            int included = mine.FindAll(entry => !excludedBatches.Contains(entry.Name)).Count;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(version != null ? $"밸런스 {version.Number} · 지문 {poolHash}" : $"새 밸런스 · 지문 {poolHash}", EditorStyles.boldLabel, GUILayout.Width(220f));
                GUILayout.Label($"묶음 {included}/{mine.Count}개 · 런 {runs.Count} · 대결 {simRows.Count}판", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(version == null))
                {
                    EditorGUIUtility.labelWidth = 30f;
                    versionName = EditorGUILayout.TextField("이름", versionName, GUILayout.Width(200f));
                    EditorGUIUtility.labelWidth = 0f;
                    if (GUILayout.Button("이름 저장", GUILayout.Width(70f)) && version != null)
                    {
                        version.Name = versionName.Trim();
                        BatchPool.SaveVersions(BatchPool.VERSIONS_PATH, versions);
                    }
                }
            }
            if (poolHash != currentHash)
            {
                EditorGUILayout.HelpBox("지금 기물 데이터와 다른 예전 밸런스입니다. 새로 돌린 묶음은 여기에 쌓이지 않습니다.", MessageType.Info);
            }
            poolScroll = EditorGUILayout.BeginScrollView(poolScroll, GUILayout.MaxHeight(110f));
            foreach (PoolEntry entry in mine)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    bool on = !excludedBatches.Contains(entry.Name);
                    bool now = EditorGUILayout.ToggleLeft(entry.Name, on, GUILayout.Width(260f));
                    if (now != on)
                    {
                        if (now)
                        {
                            excludedBatches.Remove(entry.Name);
                        }
                        else
                        {
                            excludedBatches.Add(entry.Name);
                        }
                        LoadSim();
                    }
                    string commit = entry.Info.Commit;
                    GUILayout.Label($"런 {entry.RunsDone}/{entry.Info.Runs} · 커밋 {(commit != "" ? commit : "모름")}" + (commit != currentCommit ? " · 지금과 다른 코드" : ""), EditorStyles.miniLabel);
                }
            }
            foreach (PoolEntry entry in unknown)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label($"기준 모름: {entry.Name} (런 {entry.RunsDone})", EditorStyles.miniLabel, GUILayout.Width(330f));
                    if (GUILayout.Button("지금 밸런스로 표시", GUILayout.Width(120f)))
                    {
                        HandleStampClicked(entry);
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>지문 없는 묶음을 지금 밸런스에서 돌린 것으로 표시한다 (그 뒤로 기물 데이터를 안 바꿨을 때만).</summary>
        /// <param name="entry">지문 없는 묶음</param>
        private void HandleStampClicked(PoolEntry entry)
        {
            if (!EditorUtility.DisplayDialog("지금 밸런스로 표시", $"{entry.Name}을(를) 지금 기물 데이터(지문 {currentHash})로 돌린 묶음으로 표시할까요? 그 묶음을 돌린 뒤로 기물 데이터를 바꾸지 않았을 때만 하세요.", "표시", "취소"))
            {
                return;
            }
            string styles = entry.Name.Length > 16 ? entry.Name.Substring(16) : "";
            new BatchInfo(styles, entry.RunsDone, Directory.GetCreationTime(entry.Folder).ToString("yyyy-MM-dd HH:mm"), currentHash, "").Save(BatchInfo.PathIn(entry.Folder));
            RefreshPool();
            LoadSim();
        }

        /// <summary>배운 가치 봇이 읽을 가치표 파일을 고르는 목록을 그린다 (새것이 위).</summary>
        private void DrawValuesPopup()
        {
            string[] files = Directory.Exists(VALUES_FOLDER) ? Directory.GetFiles(VALUES_FOLDER, "*.json") : new string[0];
            Array.Sort(files);
            Array.Reverse(files);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("배운 가치 봇 가치표", GUILayout.Width(110f));
                if (files.Length == 0)
                {
                    GUILayout.Label("없음 (「가치」 탭에서 배우고 저장하세요)", EditorStyles.miniLabel);
                    return;
                }
                string[] paths = Array.ConvertAll(files, file => file.Replace('\\', '/'));
                int index = Array.IndexOf(paths, batchSettings.ValuesPath);
                if (index < 0)
                {
                    index = 0;
                    batchSettings.ValuesPath = paths[0];
                }
                int picked = EditorGUILayout.Popup(index, Array.ConvertAll(paths, path => Path.GetFileNameWithoutExtension(path)), GUILayout.Width(170f));
                batchSettings.ValuesPath = paths[picked];
                PieceValueBook book = PieceValueBook.Load(batchSettings.ValuesPath);
                GUILayout.Label(book != null ? book.Source : "읽지 못함", EditorStyles.miniLabel);
            }
        }

        /// <summary>가치 탭: 배우기·저장 버튼, 학습 요약, 기물마다 가격과 배운 가치 표(차이가 큰 순)를 그린다.</summary>
        private void DrawValues()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(filtered.Count == 0))
                {
                    if (GUILayout.Button("배우기", GUILayout.Width(70f)))
                    {
                        HandleLearnClicked();
                    }
                }
                using (new EditorGUI.DisabledScope(learned == null || !learned.IsBetter))
                {
                    if (GUILayout.Button("가치표 저장", GUILayout.Width(90f)))
                    {
                        HandleSaveValuesClicked();
                    }
                }
                GUILayout.Label(learned == null ? $"지금 출처·거르기의 대결 {filtered.Count}판으로 기물 가치를 배웁니다" : LearnSummary(learned), EditorStyles.miniLabel);
            }
            if (learned == null)
            {
                return;
            }
            if (!learned.IsBetter)
            {
                EditorGUILayout.HelpBox("남겨 둔 대결에서 가격만 쓴 예측보다 나아지지 않았습니다. 기록이 더 쌓인 뒤 다시 배우세요 (저장 막음).", MessageType.Warning);
            }
            string[] header = { "이름", "종족", "등급", "가격", "배운 가치", "차이", "나온 판" };
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < header.Length; i++)
                {
                    GUILayout.Label(header[i], EditorStyles.boldLabel, GUILayout.Width(VALUE_WIDTHS[i]));
                }
            }
            List<PieceValue> shown = learned.Values.FindAll(value => pieces.TryGetValue(value.Id, out WagonPartData data) && filter.MatchesPiece(value.Id, data.DisplayName, data.Grade, data.Faction));
            shown.Sort((a, b) => Math.Abs(b.Gap).CompareTo(Math.Abs(a.Gap)));
            valuesScroll = EditorGUILayout.BeginScrollView(valuesScroll);
            foreach (PieceValue value in shown)
            {
                WagonPartData data = pieces[value.Id];
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(data.DisplayName, GUILayout.Width(VALUE_WIDTHS[0]));
                    GUILayout.Label(FactionName(data.Faction.ToString()), GUILayout.Width(VALUE_WIDTHS[1]));
                    GUILayout.Label(GradeStyle.GetName(data.Grade), GUILayout.Width(VALUE_WIDTHS[2]));
                    GUILayout.Label(value.Price.ToString(), GUILayout.Width(VALUE_WIDTHS[3]));
                    GUILayout.Label(value.Value.ToString("0.0"), GUILayout.Width(VALUE_WIDTHS[4]));
                    GUILayout.Label((value.Gap > 0d ? "+" : "") + value.Gap.ToString("0.0"), GUILayout.Width(VALUE_WIDTHS[5]));
                    GUILayout.Label(value.Games.ToString(), GUILayout.Width(VALUE_WIDTHS[6]));
                }
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>학습 결과를 한 줄로 요약한다.</summary>
        /// <param name="result">학습 결과</param>
        /// <returns>요약 글</returns>
        private static string LearnSummary(LearnResult result)
        {
            double side = 1d / (1d + Math.Exp(-result.SideBias));
            return $"학습 {result.TrainSamples}판 · 시험 {result.TestSamples}판 · 가격 1 = 로짓 {result.PriceScale:0.000} · 같은 배치면 우리 쪽 {side:P1} 승 · "
                + $"정확도 {result.Accuracy:P1} (가격만 {result.BaselineAccuracy:P1}) · 로그 손실 {result.LogLoss:0.0000} (가격만 {result.BaselineLogLoss:0.0000})";
        }

        /// <summary>지금 출처·거르기의 대결 기록으로 기물 가치를 배운다.</summary>
        private void HandleLearnClicked()
        {
            learned = ValueLearner.Learn(filtered, pieces, ValueLearner.RIDGE);
            status = learned.IsBetter ? "가치 학습 끝: 가격만 쓴 예측보다 나음" : "가치 학습 끝: 가격만 쓴 예측보다 낫지 않음";
        }

        /// <summary>배운 가치를 가치표 파일로 저장하고 묶음의 배운 가치 봇이 쓰게 고른다.</summary>
        private void HandleSaveValuesClicked()
        {
            string from = source == EDataSource.Pool ? $"밸런스 {BatchPool.Find(versions, poolHash)?.Number.ToString() ?? "새"}" : source == EDataSource.Batch ? Path.GetFileName(batchFolder) : SOURCES[(int)source];
            string path = $"{VALUES_FOLDER}/{DateTime.Now:yyyyMMdd_HHmmss}.json";
            learned.ToBook($"{from} · 대결 {filtered.Count}판 · 시험 정확도 {learned.Accuracy:P1} (가격만 {learned.BaselineAccuracy:P1})").Save(path);
            batchSettings.ValuesPath = path;
            status = "가치표 저장: " + path;
        }

        /// <summary>묶음 전체와 프로세스별 진행 막대를 그린다.</summary>
        /// <param name="running">묶음이 도는 중인지</param>
        private void DrawBatchProgress(bool running)
        {
            if (batch.Workers.Count == 0 || (source == EDataSource.Batch && batch.Folder != batchFolder))
            {
                return;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                Rect bar = GUILayoutUtility.GetRect(0f, 18f, GUILayout.ExpandWidth(true));
                float total = batch.RunsTotal > 0 ? (float)batch.RunsDone / batch.RunsTotal : 0f;
                EditorGUI.ProgressBar(bar, total, $"{batch.RunsDone}/{batch.RunsTotal}런" + (running ? "" : " · 끝남"));
                using (new EditorGUI.DisabledScope(!running))
                {
                    if (GUILayout.Button("멈춤", GUILayout.Width(60f)))
                    {
                        batch.Stop();
                    }
                }
                if (GUILayout.Button("읽기", GUILayout.Width(40f)))
                {
                    LoadSim();
                }
            }
            for (int i = 0; i < batch.Workers.Count; i++)
            {
                SimWorker worker = batch.Workers[i];
                string state = worker.Stuck ? " · 멈춰서 끔" : worker.Exited && worker.RunsDone < worker.RunsTotal ? " · 중간에 끝남 (로그 확인)" : worker.Exited ? " · 끝" : "";
                Rect bar = GUILayoutUtility.GetRect(0f, 14f, GUILayout.ExpandWidth(true));
                EditorGUI.ProgressBar(bar, worker.RunsTotal > 0 ? (float)worker.RunsDone / worker.RunsTotal : 0f, $"#{i} {worker.RunsDone}/{worker.RunsTotal}{state}");
            }
        }

        /// <summary>검색 칸, 등급·기물 종족 버튼, 표 복사를 그린다 (바꾸면 보여 줄 기물만 다시 거른다).</summary>
        private void DrawSearchBar()
        {
            EditorGUI.BeginChangeCheck();
            using (new EditorGUILayout.HorizontalScope())
            {
                filter.Search = EditorGUILayout.TextField(filter.Search, EditorStyles.toolbarSearchField, GUILayout.Width(200f));
                GUILayout.Space(8f);
                foreach (EItemGrade grade in GRADES)
                {
                    Toggle(filter.Grades, grade, GradeStyle.GetName(grade), 48f);
                }
                GUILayout.Space(8f);
                foreach (EFaction faction in PLAYABLE)
                {
                    Toggle(filter.PieceFactions, faction, FactionName(faction.ToString()), 44f);
                }
                Toggle(filter.PieceFactions, EFaction.Common, COMMON_NAME, 44f);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("표 복사", GUILayout.Width(60f)))
                {
                    CopyCsv();
                }
            }
            if (EditorGUI.EndChangeCheck())
            {
                shownStats = pieceStats.FindAll(ShowsPiece);
            }
        }

        /// <summary>켜고 끄는 버튼 하나를 그리고 고른 값 모음에 넣거나 뺀다.</summary>
        /// <param name="set">고른 값 모음</param>
        /// <param name="value">이 버튼의 값</param>
        /// <param name="label">버튼 글</param>
        /// <param name="width">폭</param>
        /// <typeparam name="T">값 종류</typeparam>
        private static void Toggle<T>(HashSet<T> set, T value, string label, float width)
        {
            bool on = set.Contains(value);
            if (GUILayout.Toggle(on, label, EditorStyles.miniButton, GUILayout.Width(width)) == on)
            {
                return;
            }
            if (on)
            {
                set.Remove(value);
            }
            else
            {
                set.Add(value);
            }
        }

        /// <summary>기물이 검색어·등급·기물 종족 조건에 맞는지 본다 (에셋을 못 찾은 기물은 등급·종족을 고르지 않았을 때만 id로 찾는다).</summary>
        /// <param name="stat">기물 통계</param>
        /// <returns>보여 줄지</returns>
        private bool ShowsPiece(PieceStat stat)
        {
            if (pieces.TryGetValue(stat.Id, out WagonPartData data))
            {
                return filter.MatchesPiece(stat.Id, data.DisplayName, data.Grade, data.Faction);
            }
            return filter.Grades.Count == 0 && filter.PieceFactions.Count == 0 && PieceSearch.Matches(filter.Search, stat.Id, stat.Id);
        }

        /// <summary>지금 보이는 기물 표를 시트에 붙일 글로 클립보드에 넣는다.</summary>
        private void CopyCsv()
        {
            EditorGUIUtility.systemCopyBuffer = StatsCsv.ToCsv(shownStats, NameOf, id => FactionName(FactionOf(id)),
                id => pieces.TryGetValue(id, out WagonPartData data) ? GradeStyle.GetName(data.Grade) : "");
            status = $"기물 표 {shownStats.Count}줄을 복사함 (구글 시트에 붙여 넣기)";
        }

        /// <summary>기물 하나를 골라 상세를 구한다.</summary>
        /// <param name="id">기물 id</param>
        private void Select(string id)
        {
            selectedId = id;
            detail = DuelStats.Detail(filtered, id);
            detailScroll = Vector2.zero;
            Repaint();
        }

        /// <summary>오른쪽에 고른 기물의 요약, 판별 꺾은선, 같이 쓴 기물, 상대로 만났을 때 승률을 그린다.</summary>
        private void DrawDetail()
        {
            pieces.TryGetValue(detail.Id, out WagonPartData data);
            PieceStat stat = pieceStats.Find(each => each.Id == detail.Id);
            bool close = false;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(DETAIL_WIDTH)))
            {
                detailScroll = EditorGUILayout.BeginScrollView(detailScroll);
                using (new EditorGUILayout.HorizontalScope())
                {
                    Rect icon = GUILayoutUtility.GetRect(40f, 40f, GUILayout.Width(40f), GUILayout.Height(40f));
                    if (data != null && data.Icon != null)
                    {
                        LayoutView.DrawSprite(icon, data.Icon);
                    }
                    using (new EditorGUILayout.VerticalScope())
                    {
                        EditorGUILayout.LabelField(NameOf(detail.Id), EditorStyles.boldLabel);
                        EditorGUILayout.LabelField(data != null ? $"{FactionName(data.Faction.ToString())} · {GradeStyle.GetName(data.Grade)} · {detail.Id}" : detail.Id, EditorStyles.miniLabel);
                    }
                    if (GUILayout.Button("에셋", GUILayout.Width(40f)))
                    {
                        SelectPiece(data);
                    }
                    close = GUILayout.Button("×", GUILayout.Width(22f));
                }
                if (data != null && !string.IsNullOrEmpty(data.Description))
                {
                    EditorGUILayout.LabelField(data.Description, EditorStyles.wordWrappedMiniLabel);
                }
                EditorGUILayout.Space();
                if (stat != null)
                {
                    EditorGUILayout.LabelField($"선택률 {Percent(stat.PickRate)} · 승률 {Percent(stat.WinRate)} · 표본 {stat.Picks}판");
                    EditorGUILayout.LabelField($"승률 차 {SignedPercent(stat.Lift)} ±{Percent(stat.Margin)} (안 놓았을 때 {Percent(stat.WinRateWithout)}, {stat.GamesWithout}판)");
                    EditorGUILayout.LabelField($"피해 비중 {Percent(stat.DamageShare)}");
                }
                else
                {
                    EditorGUILayout.LabelField("지금 거른 기록에서는 놓인 적이 없습니다.", EditorStyles.miniLabel);
                }
                EditorGUILayout.LabelField($"상대로 만났을 때 우리 승률 {Percent(detail.EnemyWinRate)} ({detail.EnemyGames}판)");
                EditorGUILayout.Space();
                DrawDetailRounds();
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("같이 많이 쓴 기물 (누르면 그 기물로)", EditorStyles.boldLabel);
                foreach (PartnerStat partner in detail.Partners)
                {
                    if (GUILayout.Button($"{NameOf(partner.Id)} · {partner.Games}판 · 승률 {Percent(partner.WinRate)}", EditorStyles.miniButton))
                    {
                        Select(partner.Id);
                    }
                }
                EditorGUILayout.EndScrollView();
            }
            if (close)
            {
                selectedId = "";
                detail = null;
            }
        }

        /// <summary>고른 기물의 판별 선택률(파랑)·승률(주황) 꺾은선을 그린다.</summary>
        private void DrawDetailRounds()
        {
            EditorGUILayout.LabelField("판별 (파랑 = 선택률, 주황 = 승률)", EditorStyles.boldLabel);
            List<Vector2> picks = new List<Vector2>();
            List<Vector2> wins = new List<Vector2>();
            int maxRound = 1;
            foreach (int round in detail.RoundGames.Keys)
            {
                maxRound = Mathf.Max(maxRound, round);
            }
            foreach (RoundStat round in detail.ByRound)
            {
                detail.RoundGames.TryGetValue(round.Round, out int games);
                picks.Add(new Vector2(round.Round, games > 0 ? (float)round.Games / games : 0f));
                wins.Add(new Vector2(round.Round, round.WinRate));
            }
            Rect area = GUILayoutUtility.GetRect(DETAIL_WIDTH - 30f, 130f);
            Rect chart = new Rect(area.x + 4f, area.y + 4f, area.width - 8f, area.height - 22f);
            StatsChart.Lines(chart, new List<(Color color, List<Vector2> points)> { (new Color(0.45f, 0.7f, 1f), picks), (new Color(1f, 0.6f, 0.25f), wins) }, maxRound);
            GUI.Label(new Rect(chart.x, chart.yMax + 2f, chart.width, 16f), $"판 1 ~ {maxRound} →", EditorStyles.miniLabel);
        }

        /// <summary>배치 탭: 왼쪽에 런 목록, 오른쪽에 고른 런의 마지막 배치를 그린다.</summary>
        private void DrawLayouts()
        {
            if (source == EDataSource.Server)
            {
                EditorGUILayout.HelpBox("배치는 시뮬 기록에만 있습니다. 출처를 시뮬로 바꿔 주세요.", MessageType.Info);
                return;
            }
            if (runs.Count == 0)
            {
                EditorGUILayout.HelpBox("이 기록에는 런 배치가 없습니다 (배치 저장을 넣기 전에 돌린 시뮬이거나 아직 끝난 런이 없음).", MessageType.Info);
                return;
            }
            List<RunRow> shown = runs.FindAll(run => (!filter.ClearedOnly || run.Cleared) && (filter.Version == "" || run.Version == filter.Version)
                && (filter.Faction == "" || run.Faction == filter.Faction));
            shown.Sort((a, b) => a.Cleared != b.Cleared ? b.Cleared.CompareTo(a.Cleared) : a.Hearts != b.Hearts ? b.Hearts.CompareTo(a.Hearts) : a.Rounds.CompareTo(b.Rounds));
            int cleared = runs.FindAll(run => run.Cleared).Count;
            using (new EditorGUILayout.HorizontalScope())
            {
                filter.ClearedOnly = GUILayout.Toggle(filter.ClearedOnly, "클리어만", EditorStyles.miniButton, GUILayout.Width(70f));
                GUILayout.Label($"런 {runs.Count}개 · 클리어 {cleared}개 ({Percent(runs.Count > 0 ? (float)cleared / runs.Count : 0f)}) · 보이는 것 {shown.Count}개", EditorStyles.miniLabel);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                runScroll = EditorGUILayout.BeginScrollView(runScroll, GUILayout.Width(RUN_LIST_WIDTH));
                foreach (RunRow run in shown)
                {
                    Color old = GUI.backgroundColor;
                    GUI.backgroundColor = run == selectedRun ? new Color(0.45f, 0.65f, 1f) : old;
                    string style = StyleName(run.Style);
                    if (GUILayout.Button($"{(run.Cleared ? "★ " : "")}{FactionName(run.Faction)} · {style} · {run.Rounds}판 · 하트 {run.Hearts} · 트로피 {run.Trophies}", EditorStyles.miniButton))
                    {
                        SelectRun(run);
                    }
                    GUI.backgroundColor = old;
                }
                EditorGUILayout.EndScrollView();
                Rect area = GUILayoutUtility.GetRect(0f, 0f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                if (selectedRun == null || selectedLayout == null)
                {
                    GUI.Label(area, "왼쪽에서 런을 고르세요.", EditorStyles.centeredGreyMiniLabel);
                    return;
                }
                string hovered = LayoutView.Draw(area, selectedRun.GridSize, selectedRun.Chassis, selectedLayout.Parts, pieces);
                if (hovered == null)
                {
                    return;
                }
                pieces.TryGetValue(hovered, out WagonPartData data);
                selectedDamage.TryGetValue(hovered, out double damage);
                string text = $"{NameOf(hovered)}\n{(data != null ? GradeStyle.GetName(data.Grade) : "")} · 마지막 판 피해 {damage:0}\n누르면 기물 탭에서 상세";
                Vector2 mouse = Event.current.mousePosition;
                GUI.Box(new Rect(mouse.x + 12f, mouse.y + 12f, 220f, 52f), text, EditorStyles.helpBox);
                if (Event.current.type == EventType.MouseDown)
                {
                    Select(hovered);
                    tab = TAB_PIECES;
                    Event.current.Use();
                }
            }
        }

        /// <summary>배치 탭에서 볼 런을 고르고 배치와 마지막 판 피해를 읽는다.</summary>
        /// <param name="run">고른 런, 없으면 null</param>
        private void SelectRun(RunRow run)
        {
            selectedRun = run;
            selectedLayout = run != null ? JsonUtility.FromJson<WagonSnapshot>(run.Layout) : null;
            selectedDamage = run != null ? DuelStats.LastDamage(Rows, run.PlayerId) : new Dictionary<string, double>();
        }

        /// <summary>서버면 마지막 기록 뒤의 새 기록을 받고, 시뮬이면 파일을 다시 읽는다.</summary>
        private void HandleRefreshClicked()
        {
            if (source != EDataSource.Server)
            {
                LoadSim();
                return;
            }
            status = "받는 중…";
            cache.Fetch(HandleFetched);
        }

        /// <summary>받은 결과를 알리고 다시 집계한다.</summary>
        /// <param name="added">새로 받은 수, 실패면 -1</param>
        private void HandleFetched(int added)
        {
            status = added < 0 ? "받기 실패 (콘솔의 [Pvp] 경고 확인)" : $"새 기록 {added}판 · 전체 {cache.Rows.Count}판 · {DateTime.Now:HH:mm} 받음";
            dirty = true;
            Repaint();
        }

        /// <summary>거른 기록으로 모든 통계를 다시 구한다.</summary>
        private void Recalculate()
        {
            filtered = DuelStats.Filter(Rows, filter);
            pieceStats = DuelStats.ByPiece(filtered);
            factionStat = DuelStats.ByFaction(filtered);
            roundStats = DuelStats.ByRound(filtered);
            SortPieces();
            detail = selectedId != "" ? DuelStats.Detail(filtered, selectedId) : null;
            dirty = false;
        }

        /// <summary>기물 표를 그린다 (머리글을 누르면 정렬, 줄을 누르면 에셋 선택).</summary>
        private void DrawPieces()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < COLUMNS.Length; i++)
                {
                    string arrow = sortColumn == i ? (sortDescending ? " ▼" : " ▲") : "";
                    if (GUILayout.Button(COLUMNS[i] + arrow, EditorStyles.miniButton, GUILayout.Width(WIDTHS[i])) && i > 0)
                    {
                        sortDescending = sortColumn != i || !sortDescending;
                        sortColumn = i;
                        SortPieces();
                    }
                }
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (PieceStat stat in shownStats)
            {
                Rect row = GUILayoutUtility.GetRect(0f, ROW_HEIGHT, GUILayout.ExpandWidth(true));
                if (stat.Id == selectedId)
                {
                    EditorGUI.DrawRect(row, new Color(0.25f, 0.45f, 0.8f, 0.3f));
                }
                pieces.TryGetValue(stat.Id, out WagonPartData data);
                Color old = GUI.color;
                GUI.color = stat.Picks < filter.MinSamples ? new Color(1f, 1f, 1f, 0.4f) : old;
                float x = row.x;
                if (data != null && data.Icon != null)
                {
                    LayoutView.DrawSprite(new Rect(x + 2f, row.y + 2f, ROW_HEIGHT - 4f, ROW_HEIGHT - 4f), data.Icon);
                }
                x += WIDTHS[0];
                x = Cell(row, x, 1, data != null ? data.DisplayName : stat.Id);
                x = Cell(row, x, 2, data != null ? FactionName(data.Faction.ToString()) : "?");
                x = Cell(row, x, 3, data != null ? GradeStyle.GetName(data.Grade) : "?");
                x = Cell(row, x, 4, Percent(stat.PickRate));
                x = Cell(row, x, 5, Percent(stat.WinRate));
                Color rowColor = GUI.color;
                GUI.color = stat.Margin > Mathf.Abs(stat.Lift) ? new Color(rowColor.r, rowColor.g, rowColor.b, rowColor.a * 0.45f) : rowColor;   // 오차가 더 크면 아직 모름
                x = Cell(row, x, 6, SignedPercent(stat.Lift));
                x = Cell(row, x, 7, "±" + Percent(stat.Margin));
                GUI.color = rowColor;
                x = Cell(row, x, 8, Percent(stat.DamageShare));
                Cell(row, x, 9, stat.Picks.ToString());
                GUI.color = old;
                if (Event.current.type == EventType.MouseDown && row.Contains(Event.current.mousePosition))
                {
                    Select(stat.Id);
                    Event.current.Use();
                }
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>선택률(가로)·승률(세로) 산점도를 그린다 (표본이 적은 기물은 뺀다).</summary>
        private void DrawScatter()
        {
            List<PieceStat> shown = shownStats.FindAll(stat => stat.Picks >= filter.MinSamples);
            Rect area = GUILayoutUtility.GetRect(0f, 0f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            Rect chart = new Rect(area.x + CHART_MARGIN, area.y + 20f, area.width - CHART_MARGIN * 2f, area.height - CHART_MARGIN - 20f);
            if (shown.Count == 0)
            {
                GUI.Label(chart, $"표본이 {filter.MinSamples}판 이상인 기물이 없습니다.");
                return;
            }
            List<Vector2> points = new List<Vector2>();
            List<Color> colors = new List<Color>();
            float maxPick = 0f;
            float pickSum = 0f;
            foreach (PieceStat stat in shown)
            {
                points.Add(new Vector2(stat.PickRate, stat.WinRate));
                pieces.TryGetValue(stat.Id, out WagonPartData data);
                colors.Add(data != null ? GradeStyle.GetColor(data.Grade) : Color.white);
                maxPick = Mathf.Max(maxPick, stat.PickRate);
                pickSum += stat.PickRate;
            }
            float maxX = Mathf.Max(0.01f, maxPick * 1.1f);
            int hovered = StatsChart.Scatter(chart, points, colors, pickSum / shown.Count, 0.5f, maxX);

            GUI.Label(new Rect(chart.x, chart.yMax + 4f, chart.width, 18f), $"선택률 (0 ~ {Percent(maxX)}) →   가로 기준선 = 승률 50%, 세로 기준선 = 평균 선택률", EditorStyles.miniLabel);
            GUI.Label(new Rect(area.x, chart.y - 18f, 200f, 18f), "↑ 놓았을 때 승률", EditorStyles.miniLabel);
            GUI.Label(new Rect(chart.xMax - 170f, chart.y + 4f, 170f, 18f), "많이 쓰고 잘 이김 (너무 셈?)", EditorStyles.miniBoldLabel);
            GUI.Label(new Rect(chart.x + 4f, chart.y + 4f, 170f, 18f), "숨은 강자", EditorStyles.miniBoldLabel);
            GUI.Label(new Rect(chart.xMax - 170f, chart.yMax - 20f, 170f, 18f), "많이 쓰는데 짐 (함정)", EditorStyles.miniBoldLabel);
            GUI.Label(new Rect(chart.x + 4f, chart.yMax - 20f, 170f, 18f), "약함", EditorStyles.miniBoldLabel);

            if (hovered >= 0)
            {
                PieceStat stat = shown[hovered];
                pieces.TryGetValue(stat.Id, out WagonPartData data);
                string text = $"{(data != null ? data.DisplayName : stat.Id)}\n선택률 {Percent(stat.PickRate)} · 승률 {Percent(stat.WinRate)}\n승률 차 {SignedPercent(stat.Lift)} ±{Percent(stat.Margin)}\n피해 비중 {Percent(stat.DamageShare)} · 표본 {stat.Picks}";
                Vector2 mouse = Event.current.mousePosition;
                GUI.Box(new Rect(mouse.x + 12f, mouse.y + 12f, 210f, 68f), text, EditorStyles.helpBox);
                if (Event.current.type == EventType.MouseDown)
                {
                    Select(stat.Id);
                    Event.current.Use();
                }
            }
        }

        /// <summary>종족별 승률과 종족 대 종족 승률 표를 그린다.</summary>
        private void DrawFactions()
        {
            List<string> factions = factionStat.Factions;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("종족별 승률", EditorStyles.boldLabel);
            foreach (string faction in factions)
            {
                (int games, int wins) total = factionStat.Of(faction);
                if (total.games > 0)
                {
                    EditorGUILayout.LabelField(FactionName(faction), $"{Percent((float)total.wins / total.games)}  ({total.games}판)");
                }
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("종족 대 종족 (줄 = 우리, 칸 = 상대, 우리 승률)", EditorStyles.boldLabel);
            const float cell = 90f;
            GUIStyle cellStyle = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter };
            cellStyle.normal.textColor = Color.white;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("", GUILayout.Width(cell));
                foreach (string enemy in factions)
                {
                    GUILayout.Label(FactionName(enemy), EditorStyles.centeredGreyMiniLabel, GUILayout.Width(cell));
                }
            }
            foreach (string mine in factions)
            {
                if (factionStat.Of(mine).games == 0)
                {
                    continue;
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(FactionName(mine), GUILayout.Width(cell));
                    foreach (string enemy in factions)
                    {
                        (int games, int wins) pair = factionStat.Versus(mine, enemy);
                        Rect rect = GUILayoutUtility.GetRect(cell, 22f, GUILayout.Width(cell));
                        if (pair.games == 0)
                        {
                            GUI.Label(rect, "-", EditorStyles.centeredGreyMiniLabel);
                            continue;
                        }
                        float rate = (float)pair.wins / pair.games;
                        EditorGUI.DrawRect(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f), WinColor(rate, pair.games));
                        GUI.Label(rect, $"{Percent(rate)} ({pair.games})", cellStyle);
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>판 번호별 종족 승률 꺾은선과 범례를 그린다.</summary>
        private void DrawRounds()
        {
            List<string> factions = new List<string>();
            int maxRound = 1;
            foreach (RoundStat stat in roundStats)
            {
                if (!factions.Contains(stat.Faction))
                {
                    factions.Add(stat.Faction);
                }
                maxRound = Mathf.Max(maxRound, stat.Round);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < factions.Count; i++)
                {
                    Color old = GUI.contentColor;
                    GUI.contentColor = factionColors[i % factionColors.Length];
                    GUILayout.Label("■ " + FactionName(factions[i]), GUILayout.ExpandWidth(false));
                    GUI.contentColor = old;
                }
            }
            List<(Color color, List<Vector2> points)> series = new List<(Color color, List<Vector2> points)>();
            for (int i = 0; i < factions.Count; i++)
            {
                List<Vector2> points = new List<Vector2>();
                foreach (RoundStat stat in roundStats)
                {
                    if (stat.Faction == factions[i])
                    {
                        points.Add(new Vector2(stat.Round, stat.WinRate));
                    }
                }
                series.Add((factionColors[i % factionColors.Length], points));
            }
            Rect area = GUILayoutUtility.GetRect(0f, 0f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            Rect chart = new Rect(area.x + CHART_MARGIN, area.y + 10f, area.width - CHART_MARGIN * 2f, area.height - CHART_MARGIN - 10f);
            StatsChart.Lines(chart, series, maxRound);
            GUI.Label(new Rect(chart.x, chart.yMax + 4f, chart.width, 18f), $"판 1 ~ {maxRound} →   세로 = 승률 (기준선 50%)", EditorStyles.miniLabel);
        }

        /// <summary>표 한 칸에 글을 쓰고 다음 칸 x를 준다.</summary>
        /// <param name="row">줄 영역</param>
        /// <param name="x">칸 왼쪽</param>
        /// <param name="column">칸 번호</param>
        /// <param name="text">글</param>
        /// <returns>다음 칸 왼쪽</returns>
        private static float Cell(Rect row, float x, int column, string text)
        {
            GUI.Label(new Rect(x + 4f, row.y, WIDTHS[column] - 4f, row.height), text);
            return x + WIDTHS[column];
        }

        /// <summary>기물 표를 고른 칸 기준으로 정렬한다.</summary>
        private void SortPieces()
        {
            Comparison<PieceStat> compare;
            switch (sortColumn)
            {
                case 1:
                    compare = (a, b) => string.CompareOrdinal(NameOf(a.Id), NameOf(b.Id));
                    break;
                case 2:
                    compare = (a, b) => string.CompareOrdinal(FactionOf(a.Id), FactionOf(b.Id));
                    break;
                case 3:
                    compare = (a, b) => GradeOf(a.Id).CompareTo(GradeOf(b.Id));
                    break;
                case 5:
                    compare = (a, b) => a.WinRate.CompareTo(b.WinRate);
                    break;
                case 6:
                    compare = (a, b) => a.Lift.CompareTo(b.Lift);
                    break;
                case 7:
                    compare = (a, b) => a.Margin.CompareTo(b.Margin);
                    break;
                case 8:
                    compare = (a, b) => a.DamageShare.CompareTo(b.DamageShare);
                    break;
                case 9:
                    compare = (a, b) => a.Picks.CompareTo(b.Picks);
                    break;
                default:
                    compare = (a, b) => a.PickRate.CompareTo(b.PickRate);
                    break;
            }
            pieceStats.Sort((a, b) => sortDescending ? compare(b, a) : compare(a, b));
            shownStats = pieceStats.FindAll(ShowsPiece);
        }

        /// <summary>기물 에셋과 종족 이름을 읽는다.</summary>
        private void LoadAssets()
        {
            pieces.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData"))
            {
                WagonPartData data = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data != null && !string.IsNullOrEmpty(data.Id))
                {
                    pieces[data.Id] = data;
                }
            }
            factionNames.Clear();
            factionNames[EFaction.Common.ToString()] = COMMON_NAME;
            foreach (string guid in AssetDatabase.FindAssets("t:FactionData"))
            {
                FactionData data = AssetDatabase.LoadAssetAtPath<FactionData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data != null)
                {
                    factionNames[data.Faction.ToString()] = data.DisplayName;
                }
            }
        }

        /// <summary>글자 고르기 칸을 그린다 (맨 앞은 "전체" = 빈 글자).</summary>
        /// <param name="label">이름</param>
        /// <param name="current">지금 값</param>
        /// <param name="options">고를 값들</param>
        /// <param name="width">폭</param>
        /// <returns>고른 값</returns>
        private string Popup(string label, string current, List<string> options, float width)
        {
            List<string> names = new List<string> { "전체" };
            foreach (string option in options)
            {
                names.Add(label == "종족" ? FactionName(option) : option);
            }
            EditorGUIUtility.labelWidth = 30f;
            int index = EditorGUILayout.Popup(label, Mathf.Max(0, options.IndexOf(current) + 1), names.ToArray(), GUILayout.Width(width));
            EditorGUIUtility.labelWidth = 0f;
            return index == 0 ? "" : options[index - 1];
        }

        /// <summary>기록에 나온 버전들을 준다.</summary>
        /// <returns>버전 목록</returns>
        private List<string> Versions()
        {
            List<string> versions = new List<string>();
            foreach (DuelRow row in Rows)
            {
                if (!versions.Contains(row.Version))
                {
                    versions.Add(row.Version);
                }
            }
            return versions;
        }

        /// <summary>기록에 나온 우리 종족들을 준다.</summary>
        /// <returns>종족 목록</returns>
        private List<string> Factions()
        {
            List<string> factions = new List<string>();
            foreach (DuelRow row in Rows)
            {
                if (!factions.Contains(row.Faction))
                {
                    factions.Add(row.Faction);
                }
            }
            factions.Sort(string.CompareOrdinal);
            return factions;
        }

        /// <summary>기물 에셋을 선택하고 프로젝트 창에서 보여 준다.</summary>
        /// <param name="data">기물, 없으면 아무것도 안 함</param>
        private static void SelectPiece(WagonPartData data)
        {
            if (data == null)
            {
                return;
            }
            Selection.activeObject = data;
            EditorGUIUtility.PingObject(data);
        }

        /// <summary>승률을 칸 색으로 바꾼다 (낮으면 빨강, 높으면 초록, 표본이 적으면 옅게).</summary>
        /// <param name="rate">승률</param>
        /// <param name="games">판 수</param>
        /// <returns>색</returns>
        private Color WinColor(float rate, int games)
        {
            Color color = Color.Lerp(new Color(0.75f, 0.2f, 0.2f), new Color(0.2f, 0.65f, 0.25f), Mathf.InverseLerp(0.35f, 0.65f, rate));
            color.a = games >= filter.MinSamples ? 0.8f : 0.3f;
            return color;
        }

        /// <summary>런 탭: 종족·성향별 성적, 성향끼리 맞붙은 승률, 판마다 버틴 비율, 판별 평균 경제를 그린다.</summary>
        private void DrawRunBalance()
        {
            if (source == EDataSource.Server)
            {
                EditorGUILayout.HelpBox("런 기록은 시뮬에만 있습니다. 출처를 시뮬로 바꿔 주세요.", MessageType.Info);
                return;
            }
            if (runs.Count == 0)
            {
                EditorGUILayout.HelpBox("이 기록에는 끝난 런이 없습니다.", MessageType.Info);
                return;
            }
            List<string> styles = new List<string>();
            foreach (RunRow run in runs)
            {
                if (!styles.Contains(run.Style))
                {
                    styles.Add(run.Style);
                }
            }
            if (styles.Count > 1)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("성향", GUILayout.Width(40f));
                    if (GUILayout.Toggle(runStyle == "", "전체", EditorStyles.miniButton, GUILayout.Width(64f)))
                    {
                        runStyle = "";
                    }
                    foreach (string style in styles)
                    {
                        if (GUILayout.Toggle(runStyle == style, StyleName(style), EditorStyles.miniButton, GUILayout.Width(64f)))
                        {
                            runStyle = style;
                        }
                    }
                    GUILayout.FlexibleSpace();
                }
            }
            List<RunRow> shownRuns = runs.FindAll(run => (filter.Version == "" || run.Version == filter.Version) && (filter.Faction == "" || run.Faction == filter.Faction)
                && (runStyle == "" || run.Style == runStyle));
            List<RoundRow> shownRounds = rounds.FindAll(row => (filter.Faction == "" || row.Faction == filter.Faction) && (runStyle == "" || row.Style == runStyle)
                && row.Round >= filter.MinRound && row.Round <= filter.MaxRound);
            balanceScroll = EditorGUILayout.BeginScrollView(balanceScroll);
            EditorGUILayout.LabelField($"종족별 (런 {shownRuns.Count}개)", EditorStyles.boldLabel);
            DrawGroupTable("종족", RunBalance.ByGroup(shownRuns, run => run.Faction), FactionName, RunBalance.Summarize("전체", shownRuns));
            if (styles.Count > 1)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("성향별 (버전·종족 거르기만 적용)", EditorStyles.boldLabel);
                List<RunRow> byVersion = runs.FindAll(run => (filter.Version == "" || run.Version == filter.Version) && (filter.Faction == "" || run.Faction == filter.Faction));
                DrawGroupTable("성향", RunBalance.ByGroup(byVersion, run => run.Style), StyleName, null);
                EditorGUILayout.LabelField("성향끼리 맞붙은 승률 (봇 사다리: 새 봇이 50%를 넘어야 나아진 것)", EditorStyles.boldLabel);
                foreach (StyleMatchup pair in RunBalance.HeadToHead(Rows, runs))
                {
                    EditorGUILayout.LabelField($"{StyleName(pair.Style)} → {StyleName(pair.Opponent)} : 승률 {Percent(pair.WinRate)} ({pair.Games}판)");
                }
            }
            EditorGUILayout.Space();
            DrawSurvival(shownRuns);
            EditorGUILayout.Space();
            DrawEconomy(shownRounds);
            EditorGUILayout.EndScrollView();
        }

        /// <summary>런 묶음 성적 표를 그린다.</summary>
        /// <param name="title">첫 칸 머리글</param>
        /// <param name="groups">묶음마다 성적</param>
        /// <param name="nameOf">묶음 이름을 보여 줄 글로</param>
        /// <param name="total">맨 아래 합계 줄, 없으면 null</param>
        private void DrawGroupTable(string title, List<RunGroupStat> groups, Func<string, string> nameOf, RunGroupStat total)
        {
            DrawTextRow(GROUP_WIDTHS, true, title, "런", "클리어", "클리어율", "평균 트로피", "평균 판");
            foreach (RunGroupStat group in groups)
            {
                DrawTextRow(GROUP_WIDTHS, false, nameOf(group.Name), group.Runs.ToString(), group.Cleared.ToString(), Percent(group.ClearRate), group.AvgTrophies.ToString("0.0"), group.AvgRounds.ToString("0.0"));
            }
            if (total != null)
            {
                DrawTextRow(GROUP_WIDTHS, true, total.Name, total.Runs.ToString(), total.Cleared.ToString(), Percent(total.ClearRate), total.AvgTrophies.ToString("0.0"), total.AvgRounds.ToString("0.0"));
            }
        }

        /// <summary>종족마다 판별로 아직 탈락하지 않은 런 비율 꺾은선과 범례를 그린다.</summary>
        /// <param name="shownRuns">거른 런 기록</param>
        private void DrawSurvival(List<RunRow> shownRuns)
        {
            EditorGUILayout.LabelField("판마다 버틴 비율 (어느 판에서 런이 무너지는지, 클리어는 끝까지 버틴 것)", EditorStyles.boldLabel);
            int maxRound = 1;
            List<string> factions = new List<string>();
            foreach (RunRow run in shownRuns)
            {
                maxRound = Mathf.Max(maxRound, run.Rounds);
                if (!factions.Contains(run.Faction))
                {
                    factions.Add(run.Faction);
                }
            }
            factions.Sort(string.CompareOrdinal);
            List<(Color color, List<Vector2> points)> series = new List<(Color color, List<Vector2> points)>();
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < factions.Count; i++)
                {
                    string faction = factions[i];
                    Color color = factionColors[i % factionColors.Length];
                    series.Add((color, RunBalance.Survival(shownRuns.FindAll(run => run.Faction == faction), maxRound)));
                    Color old = GUI.contentColor;
                    GUI.contentColor = color;
                    GUILayout.Label("■ " + FactionName(faction), GUILayout.ExpandWidth(false));
                    GUI.contentColor = old;
                }
                GUILayout.FlexibleSpace();
            }
            Rect area = GUILayoutUtility.GetRect(0f, BALANCE_CHART_HEIGHT, GUILayout.ExpandWidth(true));
            Rect chart = new Rect(area.x + CHART_MARGIN, area.y + 6f, area.width - CHART_MARGIN * 2f, area.height - 30f);
            StatsChart.Lines(chart, series, maxRound);
            GUI.Label(new Rect(chart.x, chart.yMax + 4f, chart.width, 18f), $"판 1 ~ {maxRound} →   세로 = 아직 하트가 남은 런 비율", EditorStyles.miniLabel);
        }

        /// <summary>판별 평균 경제·배치 표를 그린다 (판 기록이 없는 예전 기록이면 안내만).</summary>
        /// <param name="shownRounds">거른 판 기록</param>
        private void DrawEconomy(List<RoundRow> shownRounds)
        {
            EditorGUILayout.LabelField("판별 평균 (준비를 마친 때, 골드는 준비 시작에 받은 것 포함)", EditorStyles.boldLabel);
            if (shownRounds.Count == 0)
            {
                EditorGUILayout.LabelField("판 기록이 없습니다 (판 기록을 넣기 전에 돌린 시뮬).", EditorStyles.miniLabel);
                return;
            }
            DrawTextRow(ECONOMY_WIDTHS, true, "판", "표본", "시작 골드", "사용", "남김", "다시 뽑기", "판 수", "합체", "빈 칸", "배치 점수", "승률");
            foreach (RoundEconomy row in RunBalance.ByRound(shownRounds))
            {
                DrawTextRow(ECONOMY_WIDTHS, false, row.Round.ToString(), row.Samples.ToString(), row.GoldStart.ToString("0.0"), row.GoldSpent.ToString("0.0"), row.GoldLeft.ToString("0.0"),
                    row.Rerolls.ToString("0.0"), row.Sold.ToString("0.0"), row.Fusions.ToString("0.00"), row.CellsFree.ToString("0.0"), row.BoardScore.ToString("0.0"), Percent(row.WinRate));
            }
        }

        /// <summary>정해진 폭의 칸에 글을 한 줄 그린다.</summary>
        /// <param name="widths">칸 폭</param>
        /// <param name="bold">머리글처럼 굵게</param>
        /// <param name="cells">칸 글</param>
        private static void DrawTextRow(float[] widths, bool bold, params string[] cells)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < cells.Length && i < widths.Length; i++)
                {
                    GUILayout.Label(cells[i], bold ? EditorStyles.boldLabel : EditorStyles.label, GUILayout.Width(widths[i]));
                }
            }
        }

        /// <summary>봇 성향 이름을 한글로 바꾼다.</summary>
        /// <param name="style">EBotStyle 이름</param>
        /// <returns>한글 이름, 모르면 그대로</returns>
        private static string StyleName(string style)
        {
            return Enum.TryParse(style, out EBotStyle parsed) && (int)parsed < STYLES.Length ? STYLES[(int)parsed] : style;
        }

        /// <summary>종족 영어 이름을 한글 이름으로 바꾼다.</summary>
        /// <param name="faction">EFaction 이름</param>
        /// <returns>한글 이름, 모르면 그대로</returns>
        private string FactionName(string faction)
        {
            return factionNames.TryGetValue(faction, out string name) ? name : faction;
        }

        /// <summary>기물 이름 (정렬용).</summary>
        /// <param name="id">기물 id</param>
        /// <returns>이름, 모르면 id</returns>
        private string NameOf(string id)
        {
            return pieces.TryGetValue(id, out WagonPartData data) ? data.DisplayName : id;
        }

        /// <summary>기물 종족 (정렬용).</summary>
        /// <param name="id">기물 id</param>
        /// <returns>종족 이름, 모르면 빈 글자</returns>
        private string FactionOf(string id)
        {
            return pieces.TryGetValue(id, out WagonPartData data) ? data.Faction.ToString() : "";
        }

        /// <summary>기물 등급 (정렬용).</summary>
        /// <param name="id">기물 id</param>
        /// <returns>등급 번호, 모르면 -1</returns>
        private int GradeOf(string id)
        {
            return pieces.TryGetValue(id, out WagonPartData data) ? (int)data.Grade : -1;
        }

        /// <summary>승률 차처럼 부호가 있는 0~1 값을 퍼센트 글자로 바꾼다.</summary>
        /// <param name="value">-1~1 값</param>
        /// <returns>"+3.2%"</returns>
        private static string SignedPercent(float value)
        {
            return (value >= 0f ? "+" : "") + Percent(value);
        }

        /// <summary>0~1 값을 퍼센트 글자로 바꾼다.</summary>
        /// <param name="value">0~1 값</param>
        /// <returns>"55.0%"</returns>
        private static string Percent(float value)
        {
            return (value * 100f).ToString("0.0") + "%";
        }
    }
}
