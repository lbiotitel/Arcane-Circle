using System;
using System.Collections.Generic;
using Pvp;
using RunSystem;
using Sim;
using UISystem;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace PvpStats
{
    // 개발자용 PvP 통계 창: 서버(유저) 또는 시뮬레이션 대결 기록으로 기물 선택률·승률, 산점도, 종족·판별 승률을 보여 주고 시뮬레이션을 돌린다
    public class PvpStatsWindow : EditorWindow
    {
        private const float ROW_HEIGHT = 28f;
        private const float CHART_MARGIN = 40f;
        private const string COMMON_NAME = "공용";   // 공용은 종족 에셋이 없어 이름을 따로 둔다
        private static readonly string[] TABS = { "기물", "산점도", "종족", "판" };
        private static readonly string[] SOURCES = { "서버 (유저)", "시뮬 (무작위)", "시뮬 (등급 우선)" };
        private static readonly EFaction[] PLAYABLE = { EFaction.Orc, EFaction.Elf, EFaction.Demon, EFaction.Dwarf, EFaction.Human, EFaction.Pirate, EFaction.Undead };
        private static readonly string[] COLUMNS = { "", "이름", "종족", "등급", "선택률", "승률", "피해 비중", "표본" };
        private static readonly float[] WIDTHS = { 32f, 170f, 70f, 60f, 70f, 70f, 80f, 60f };
        private static readonly Color[] factionColors =
        {
            new Color(0.95f, 0.45f, 0.35f), new Color(0.45f, 0.75f, 0.95f), new Color(0.55f, 0.9f, 0.45f), new Color(0.95f, 0.8f, 0.3f),
            new Color(0.8f, 0.5f, 0.95f), new Color(0.4f, 0.9f, 0.85f), new Color(0.95f, 0.6f, 0.8f), new Color(0.75f, 0.75f, 0.75f)
        };

        private readonly DuelCache cache = new DuelCache();
        [SerializeField] private SimSettings simSettings = new SimSettings();   // Play로 도메인이 다시 올라와도 남는다
        [SerializeField] private EDataSource source;
        [SerializeField] private bool simFoldout = true;
        private List<DuelRow> simRows = new List<DuelRow>();
        private readonly StatsFilter filter = new StatsFilter();
        private readonly Dictionary<string, WagonPartData> pieces = new Dictionary<string, WagonPartData>();
        private readonly Dictionary<string, string> factionNames = new Dictionary<string, string>();   // EFaction 이름 → 한글 이름

        private List<DuelRow> filtered = new List<DuelRow>();
        private List<PieceStat> pieceStats = new List<PieceStat>();
        private FactionStat factionStat = new FactionStat();
        private List<RoundStat> roundStats = new List<RoundStat>();
        private bool dirty = true;
        private int tab;
        private int sortColumn = 4;
        private bool sortDescending = true;
        private Vector2 scroll;
        private string status = "";

        private List<DuelRow> Rows => source == EDataSource.Server ? cache.Rows : simRows;   // 지금 고른 출처의 기록
        private EBotStyle SimStyle => source == EDataSource.SimRandom ? EBotStyle.Random : EBotStyle.Grade;

        // 통계를 볼 기록 출처
        private enum EDataSource
        {
            Server,      // 서버에 쌓인 유저 기록
            SimRandom,   // 무작위 봇 시뮬레이션
            SimGrade,    // 등급 우선 봇 시뮬레이션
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
            cache.Load();
            LoadAssets();
            status = cache.Rows.Count > 0 ? $"저장된 기록 {cache.Rows.Count}판" : "새로고침을 눌러 기록을 받으세요";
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

        /// <summary>시뮬레이션이 도는 동안 진행 막대를 다시 그린다.</summary>
        private void Update()
        {
            if (SimRunner.IsRunning)
            {
                Repaint();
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
            if (source != EDataSource.Server)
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
                case 0:
                    DrawPieces();
                    break;
                case 1:
                    DrawScatter();
                    break;
                case 2:
                    DrawFactions();
                    break;
                default:
                    DrawRounds();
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
            }
            else
            {
                LoadSim();
            }
            dirty = true;
        }

        /// <summary>고른 성향의 시뮬레이션 기록 파일을 읽는다.</summary>
        private void LoadSim()
        {
            simRows = SimStore.Load(SimStyle);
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
                using (new EditorGUILayout.HorizontalScope())
                {
                    foreach (EFaction faction in PLAYABLE)
                    {
                        bool on = simSettings.Factions.Contains(faction);
                        if (GUILayout.Toggle(on, FactionName(faction.ToString()), EditorStyles.miniButton, GUILayout.Width(56f)) != on)
                        {
                            if (on)
                            {
                                simSettings.Factions.Remove(faction);
                            }
                            else
                            {
                                simSettings.Factions.Add(faction);
                            }
                        }
                    }
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUIUtility.labelWidth = 90f;
                    simSettings.RunsPerFaction = Mathf.Clamp(EditorGUILayout.IntField("종족마다 런 수", simSettings.RunsPerFaction, GUILayout.Width(150f)), 1, 1000);
                    EditorGUIUtility.labelWidth = 0f;
                    GUILayout.Label($"= {simSettings.TotalRuns}런", EditorStyles.miniLabel);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("기록 지우기", GUILayout.Width(80f)) && EditorUtility.DisplayDialog("시뮬 기록 지우기", $"{SOURCES[(int)source]} 기록 {simRows.Count}판을 지울까요?", "지우기", "취소"))
                    {
                        SimStore.Clear(SimStyle);
                        LoadSim();
                    }
                    if (GUILayout.Button("시작", GUILayout.Width(60f)))
                    {
                        simSettings.Style = SimStyle;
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
            foreach (PieceStat stat in pieceStats)
            {
                Rect row = GUILayoutUtility.GetRect(0f, ROW_HEIGHT, GUILayout.ExpandWidth(true));
                pieces.TryGetValue(stat.Id, out WagonPartData data);
                Color old = GUI.color;
                GUI.color = stat.Picks < filter.MinSamples ? new Color(1f, 1f, 1f, 0.4f) : old;
                float x = row.x;
                if (data != null && data.Icon != null)
                {
                    DrawSprite(new Rect(x + 2f, row.y + 2f, ROW_HEIGHT - 4f, ROW_HEIGHT - 4f), data.Icon);
                }
                x += WIDTHS[0];
                x = Cell(row, x, 1, data != null ? data.DisplayName : stat.Id);
                x = Cell(row, x, 2, data != null ? FactionName(data.Faction.ToString()) : "?");
                x = Cell(row, x, 3, data != null ? GradeStyle.GetName(data.Grade) : "?");
                x = Cell(row, x, 4, Percent(stat.PickRate));
                x = Cell(row, x, 5, Percent(stat.WinRate));
                x = Cell(row, x, 6, Percent(stat.DamageShare));
                Cell(row, x, 7, stat.Picks.ToString());
                GUI.color = old;
                if (Event.current.type == EventType.MouseDown && row.Contains(Event.current.mousePosition))
                {
                    SelectPiece(data);
                }
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>선택률(가로)·승률(세로) 산점도를 그린다 (표본이 적은 기물은 뺀다).</summary>
        private void DrawScatter()
        {
            List<PieceStat> shown = pieceStats.FindAll(stat => stat.Picks >= filter.MinSamples);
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
                string text = $"{(data != null ? data.DisplayName : stat.Id)}\n선택률 {Percent(stat.PickRate)} · 승률 {Percent(stat.WinRate)}\n피해 비중 {Percent(stat.DamageShare)} · 표본 {stat.Picks}";
                Vector2 mouse = Event.current.mousePosition;
                GUI.Box(new Rect(mouse.x + 12f, mouse.y + 12f, 200f, 52f), text, EditorStyles.helpBox);
                if (Event.current.type == EventType.MouseDown)
                {
                    SelectPiece(data);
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
                    compare = (a, b) => a.DamageShare.CompareTo(b.DamageShare);
                    break;
                case 7:
                    compare = (a, b) => a.Picks.CompareTo(b.Picks);
                    break;
                default:
                    compare = (a, b) => a.PickRate.CompareTo(b.PickRate);
                    break;
            }
            pieceStats.Sort((a, b) => sortDescending ? compare(b, a) : compare(a, b));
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

        /// <summary>스프라이트 한 장을 칸에 그린다.</summary>
        /// <param name="rect">그릴 곳</param>
        /// <param name="sprite">스프라이트</param>
        private static void DrawSprite(Rect rect, Sprite sprite)
        {
            Rect uv = sprite.textureRect;
            Texture texture = sprite.texture;
            GUI.DrawTextureWithTexCoords(rect, texture, new Rect(uv.x / texture.width, uv.y / texture.height, uv.width / texture.width, uv.height / texture.height));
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

        /// <summary>0~1 값을 퍼센트 글자로 바꾼다.</summary>
        /// <param name="value">0~1 값</param>
        /// <returns>"55.0%"</returns>
        private static string Percent(float value)
        {
            return (value * 100f).ToString("0.0") + "%";
        }
    }
}
