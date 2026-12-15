using System;
using System.Collections.Generic;
using EditorTools;
using EnemyEditor;
using RunSystem;
using Stats;
using UISystem;
using UnityEditor;
using UnityEngine;
using WagonSystem;
using Object = UnityEngine.Object;

namespace CardEditor
{
    // 카드를 종족·종류별로 모아 보고, 모형·레벨별 값을 비교하며 고치고, 새로 만들어 종족 목록과 러너 씬에 등록하는 창
    public class CardEditorWindow : EditorWindow
    {
        private const string CARD_FOLDER = "Assets/05_ScriptableObjects/Cards";

        private const int MAX_LEVEL = WagonLayout.MAX_LEVEL;
        private const double LEVEL_STEP = 0.5d;   // PlacedPart.LevelScale과 같은 레벨당 증가율
        private const int MAX_SHAPE = 4;          // 칸 모양 편집 격자의 한 변

        private const float LIST_RATIO = 0.42f;   // 창 너비에서 목록이 차지하는 비율
        private const float CELL_WIDTH = 92f;
        private const float CELL_HEIGHT = 112f;
        private const float PREVIEW_SIZE = 220f;
        private const float SHAPE_CELL = 22f;
        private const float LEVEL_COLUMN = 62f;

        private static readonly string[] typeNames = { "성", "건물", "유닛", "마법" };   // EquipmentText.CardTypeName과 같은 이름
        private static readonly int[] typeGoals = { 1, 5, 2, 2 };                        // 종족마다 채울 장수 (기획서 15장)
        private static readonly HashSet<string> handledFields = new HashSet<string>      // 따로 그리거나 카드에 쓰지 않는 필드
        {
            "m_Script", "id", "displayName", "price", "faction", "kind", "icon", "color", "shape",
            "grade", "description", "prefab", "holdPosition", "holdRotation",
        };

        private readonly List<WagonPartData> cards = new List<WagonPartData>();
        private readonly List<FactionData> factions = new List<FactionData>();
        private readonly Dictionary<string, int> idCounts = new Dictionary<string, int>();   // id마다 쓰는 카드 수
        private readonly HashSet<Object> sceneCards = new HashSet<Object>();                 // 열린 러너 씬의 카드 목록, 그릴 때마다 새로 읽는다

        private string[] tabNames;
        private int tab;            // 0 = 전체, 그 뒤는 EFaction 번호 + 1
        private int typeFilter;     // 0 = 모든 종류, 그 뒤는 typeNames 번호 + 1
        private string search = string.Empty;

        private WagonPartData selected;
        private SerializedObject serialized;
        private int level = 1;
        private readonly AssetNameField nameField = new AssetNameField();
        private CardModelPreview preview;
        private readonly LinkedDataDrawer linkedData = new LinkedDataDrawer();   // 공격·연출 데이터를 펼쳐 고치는 칸

        private Vector2 listScroll;
        private Vector2 detailScroll;

        /// <summary>카드 에디터 창을 연다.</summary>
        [MenuItem("Tools/Arcane Circle/Card Editor")]
        private static void Open()
        {
            GetWindow<CardEditorWindow>("Card Editor").minSize = new Vector2(900f, 480f);
        }

        /// <summary>미리보기와 탭 이름을 만들고 카드를 읽는다.</summary>
        private void OnEnable()
        {
            preview = new CardModelPreview();
            List<string> names = new List<string> { "전체" };
            foreach (EFaction faction in Enum.GetValues(typeof(EFaction))) names.Add(EquipmentText.FactionName(faction));
            tabNames = names.ToArray();
            Undo.undoRedoPerformed += HandleUndo;
            Refresh();
            Select(selected);   // 재컴파일 뒤에도 고른 카드를 이어서 편집
        }

        /// <summary>미리보기를 정리하고 구독을 푼다.</summary>
        private void OnDisable()
        {
            Undo.undoRedoPerformed -= HandleUndo;
            preview.Dispose();
        }

        /// <summary>프로젝트 에셋이 바뀌면 카드를 다시 읽는다.</summary>
        private void OnProjectChange()
        {
            Refresh();
            Repaint();
        }

        /// <summary>씬이 바뀌면 씬 등록 경고를 다시 그린다.</summary>
        private void OnHierarchyChange()
        {
            Repaint();
        }

        /// <summary>거르기 줄 아래에 목록과 상세를 나란히 그린다.</summary>
        private void OnGUI()
        {
            DrawFilters();
            RunnerController runner = FindRunner();
            ReadSceneCards(runner);
            EditorGUILayout.BeginHorizontal();
            DrawList(runner);
            if (selected == null) EditorGUILayout.HelpBox("왼쪽에서 카드를 고르거나 새로 만드세요.", MessageType.Info);
            else DrawDetail(runner);
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>종족 탭, 종류, 검색칸을 그린다.</summary>
        private void DrawFilters()
        {
            tab = GUILayout.Toolbar(tab, tabNames);
            EditorGUILayout.BeginHorizontal();
            string[] options = new string[typeNames.Length + 1];
            options[0] = "모든 종류";
            typeNames.CopyTo(options, 1);
            typeFilter = EditorGUILayout.Popup(typeFilter, options, GUILayout.Width(110f));
            search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>만들기·복제·삭제 버튼, 카드 격자, 종족별 장수를 그린다.</summary>
        /// <param name="runner">열린 씬의 러너, 없으면 null</param>
        private void DrawList(RunnerController runner)
        {
            float width = position.width * LIST_RATIO;
            EditorGUILayout.BeginVertical(GUILayout.Width(width));
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("새 카드")) ShowCreateMenu();
            using (new EditorGUI.DisabledScope(selected == null))
            {
                if (GUILayout.Button("복제", GUILayout.Width(50f))) DuplicateSelected();
                if (GUILayout.Button("삭제", GUILayout.Width(50f)))
                {
                    DeleteSelected(runner);
                    GUIUtility.ExitGUI();   // 지운 에셋을 이번 GUI 패스에서 더 그리지 않게
                }
            }
            EditorGUILayout.EndHorizontal();

            List<WagonPartData> visible = cards.FindAll(IsVisible);
            int columns = Mathf.Max(1, Mathf.FloorToInt((width - 24f) / CELL_WIDTH));
            int rows = Mathf.CeilToInt(visible.Count / (float)columns);
            listScroll = EditorGUILayout.BeginScrollView(listScroll, EditorStyles.helpBox);
            Rect grid = GUILayoutUtility.GetRect(columns * CELL_WIDTH, rows * CELL_HEIGHT, GUILayout.ExpandWidth(false));
            for (int i = 0; i < visible.Count; i++)
            {
                Rect cell = new Rect(grid.x + i % columns * CELL_WIDTH, grid.y + i / columns * CELL_HEIGHT, CELL_WIDTH - 4f, CELL_HEIGHT - 4f);
                DrawCell(cell, visible[i], runner);
            }
            EditorGUILayout.EndScrollView();
            DrawCounts();
            EditorGUILayout.EndVertical();
        }

        /// <summary>카드 한 칸(종족 색 띠, 그림, 이름, 가격, 경고)을 그리고 누르면 고른다.</summary>
        /// <param name="cell">그릴 영역</param>
        /// <param name="card">카드</param>
        /// <param name="runner">열린 씬의 러너, 없으면 null</param>
        private void DrawCell(Rect cell, WagonPartData card, RunnerController runner)
        {
            EditorGUI.DrawRect(cell, card == selected ? new Color(0.25f, 0.42f, 0.6f) : new Color(0.17f, 0.17f, 0.17f));
            EditorGUI.DrawRect(new Rect(cell.x, cell.y, cell.width, 4f), FactionStyle.GetColor(card.Faction));
            EnemyDataEditor.DrawSprite(new Rect(cell.x + 10f, cell.y + 8f, cell.width - 20f, 64f), card.Icon);
            GUI.Label(new Rect(cell.x, cell.y + 72f, cell.width, 18f), card.DisplayName, EditorStyles.centeredGreyMiniLabel);
            GUI.Label(new Rect(cell.x, cell.y + 88f, cell.width, 18f), $"{EquipmentText.CardTypeName(card.Kind)} · {card.Price}G", EditorStyles.centeredGreyMiniLabel);
            List<string> issues = GetIssues(card);
            if (!IsInFactionList(card)) issues.Add("종족 목록에 없음");
            if (runner != null && !sceneCards.Contains(card)) issues.Add("러너 씬 카드 목록에 없음");
            if (SharesAttack(card)) issues.Add("다른 카드와 같은 공격 데이터를 씀");
            string tooltip = string.Join("\n", issues);
            if (issues.Count > 0) GUI.Label(new Rect(cell.xMax - 22f, cell.y + 6f, 20f, 20f), EditorGUIUtility.IconContent("console.warnicon.sml"));
            if (GUI.Button(cell, new GUIContent(string.Empty, tooltip), GUIStyle.none)) Select(card);
        }

        /// <summary>고른 종족의 카드 장수를 목표와 함께 그린다.</summary>
        private void DrawCounts()
        {
            if (tab == 0)
            {
                EditorGUILayout.LabelField($"카드 {cards.Count}장", EditorStyles.boldLabel);
                return;
            }
            List<WagonPartData> owned = cards.FindAll(card => (int)card.Faction == tab - 1);
            if ((EFaction)(tab - 1) == EFaction.Common)
            {
                EditorGUILayout.LabelField($"공용 {owned.Count}/10", EditorStyles.boldLabel);
                return;
            }
            string detail = string.Empty;
            for (int i = 0; i < typeNames.Length; i++)
            {
                int count = owned.FindAll(card => EquipmentText.CardTypeName(card.Kind) == typeNames[i]).Count;
                detail += $"   {typeNames[i]} {count}/{typeGoals[i]}";
            }
            EditorGUILayout.LabelField($"{tabNames[tab]} {owned.Count}/10{detail}", EditorStyles.boldLabel);
        }

        /// <summary>고른 카드의 모형, 설명, 레벨별 값, 경고, 편집칸을 그린다.</summary>
        /// <param name="runner">열린 씬의 러너, 없으면 null</param>
        private void DrawDetail(RunnerController runner)
        {
            serialized.Update();
            EditorGUILayout.BeginVertical();
            nameField.Draw(selected);
            detailScroll = EditorGUILayout.BeginScrollView(detailScroll);
            EditorGUILayout.BeginHorizontal();
            DrawModel();
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField($"{selected.DisplayName}  {selected.Price}G", EditorStyles.largeLabel);
            EditorGUILayout.LabelField(EquipmentText.PartSummary(selected), EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
            DrawIssues(runner);
            DrawLevelTable();
            DrawFields();
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("Project에서 보기")) EditorGUIUtility.PingObject(selected);
            EditorGUILayout.EndVertical();
            if (serialized.ApplyModifiedProperties()) CountIds();
        }

        /// <summary>레벨 모형과 레벨 고르기 줄을 그린다.</summary>
        private void DrawModel()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(PREVIEW_SIZE));
            Rect rect = GUILayoutUtility.GetRect(PREVIEW_SIZE, PREVIEW_SIZE, GUILayout.ExpandWidth(false));
            GameObject model = selected.GetModel(level);
            if (model != null)
            {
                preview.Draw(rect, model);
            }
            else
            {
                EditorGUI.DrawRect(rect, new Color(0.22f, 0.22f, 0.25f));
                GUI.Label(rect, "모형 없음", EditorStyles.centeredGreyMiniLabel);
            }
            string[] levels = new string[MAX_LEVEL];
            for (int i = 0; i < MAX_LEVEL; i++) levels[i] = $"Lv{i + 1}";
            level = GUILayout.Toolbar(level - 1, levels) + 1;
            EditorGUILayout.EndVertical();
        }

        /// <summary>데이터 경고와 빠진 등록을 채우는 버튼을 그린다.</summary>
        /// <param name="runner">열린 씬의 러너, 없으면 null</param>
        private void DrawIssues(RunnerController runner)
        {
            foreach (string issue in GetIssues(selected)) EditorGUILayout.HelpBox(issue, MessageType.Warning);
            if (!IsInFactionList(selected) && DrawFixRow("종족 목록에 없어 종족 선택 화면에 보이지 않습니다.", "등록", false)) RegisterFaction(selected);
            if (runner == null) EditorGUILayout.HelpBox("RunScene을 열면 러너 카드 목록에 들어 있는지도 확인합니다.", MessageType.None);
            else if (!sceneCards.Contains(selected) && DrawFixRow("러너 씬의 카드 목록에 없어 게임에 나오지 않습니다.", "등록", Application.isPlaying)) AddToList(runner, "allCards", selected);
            if (SharesAttack(selected) && DrawFixRow("다른 카드와 같은 공격 데이터를 씁니다.", "나누기", false))
            {
                CardDataCopier.OwnAll(selected);
                GUIUtility.ExitGUI();   // 연결이 바뀌었으니 이번 GUI 패스를 끝낸다
            }
        }

        /// <summary>경고 글과 고치는 버튼 한 줄을 그린다.</summary>
        /// <param name="message">경고 글</param>
        /// <param name="button">버튼 글</param>
        /// <param name="locked">버튼을 막을지</param>
        /// <returns>버튼을 눌렀는지</returns>
        private static bool DrawFixRow(string message, string button, bool locked)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.HelpBox(message, MessageType.Warning);
            bool clicked;
            using (new EditorGUI.DisabledScope(locked)) clicked = GUILayout.Button(button, GUILayout.Width(60f), GUILayout.Height(38f));
            EditorGUILayout.EndHorizontal();
            return clicked;
        }

        /// <summary>레벨 1~5의 값을 표로 그린다 (마법은 레벨이 없어 건너뛴다).</summary>
        private void DrawLevelTable()
        {
            if (selected.Kind == EWagonPartKind.Spell || selected.Kind == EWagonPartKind.Plank) return;
            EditorGUILayout.Space();
            DrawLevelRow("레벨별 값", lv => $"Lv{lv}", EditorStyles.boldLabel);
            if (selected is TurretCardData turret)
            {
                StatBlock block = turret.TurretStats;
                DrawLevelRow("공격력", lv => $"{block.GetBaseValue(EStatType.Attack) * LevelScale(lv):0.##}", EditorStyles.label);
                DrawLevelRow("초당 피해 (치명타 제외)", lv => $"{block.GetBaseValue(EStatType.Attack) * LevelScale(lv) * block.GetBaseValue(EStatType.AttackSpeed):0.##}", EditorStyles.label);
            }
            if (selected is BarracksCardData barracks)
            {
                DrawLevelRow("한 번에 나오는 병사 수", lv => $"{barracks.SquadSize(lv)}", EditorStyles.label);
                DrawLevelRow("병사 공격력", lv => $"+{(LevelScale(lv) - 1d) * 100d:0}%", EditorStyles.label);
            }
            foreach (EquipmentStat stat in selected.Stats) DrawStatRow(string.Empty, stat);
            foreach (NeighborBonus bonus in selected.NeighborBonuses)
            {
                string line = EquipmentText.BonusLine(bonus);
                DrawStatRow(line.Substring(0, line.IndexOf(EquipmentText.Line(bonus.Stat), StringComparison.Ordinal)), bonus.Stat);
            }
        }

        /// <summary>스탯 한 줄의 레벨별 값을 게임과 같은 문구로 그린다.</summary>
        /// <param name="prefix">이름 앞에 붙일 범위 글, 없으면 빈 문자열</param>
        /// <param name="stat">Lv1 스탯</param>
        private static void DrawStatRow(string prefix, EquipmentStat stat)
        {
            string line = EquipmentText.Line(stat);
            string name = line.Substring(0, line.LastIndexOf(' '));
            DrawLevelRow(prefix + name, lv => EquipmentText.Line(new EquipmentStat(stat.Type, stat.ModType, stat.Value * LevelScale(lv))).Substring(name.Length + 1), EditorStyles.label);
        }

        /// <summary>표 한 줄을 그린다.</summary>
        /// <param name="label">줄 이름</param>
        /// <param name="value">레벨에 맞는 글</param>
        /// <param name="style">글 모양</param>
        private static void DrawLevelRow(string label, Func<int, string> value, GUIStyle style)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, style, GUILayout.MinWidth(120f));
            for (int lv = 1; lv <= MAX_LEVEL; lv++) EditorGUILayout.LabelField(value(lv), style, GUILayout.Width(LEVEL_COLUMN));
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>기본 정보, 칸 모양, 나머지 필드(스탯·보너스·종류별 값)를 그린다.</summary>
        private void DrawFields()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("기본 정보", EditorStyles.boldLabel);
            foreach (string field in new[] { "id", "displayName", "price", "faction", "kind", "icon", "color", "hp" }) EditorGUILayout.PropertyField(serialized.FindProperty(field));
            EditorGUILayout.Space();
            DrawShape();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("효과", EditorStyles.boldLabel);
            SerializedProperty property = serialized.GetIterator();
            for (bool enter = true; property.NextVisible(enter); enter = false)
            {
                if (!handledFields.Contains(property.name)) linkedData.Draw(property, selected);
            }
        }

        /// <summary>차지하는 칸을 눌러 켜고 끄는 격자를 그린다 (마지막 한 칸은 못 끈다).</summary>
        private void DrawShape()
        {
            EditorGUILayout.LabelField("칸 모양 (위가 마차 앞)", EditorStyles.boldLabel);
            SerializedProperty shape = serialized.FindProperty("shape");
            Rect area = GUILayoutUtility.GetRect(MAX_SHAPE * SHAPE_CELL, MAX_SHAPE * SHAPE_CELL, GUILayout.ExpandWidth(false));
            for (int i = 0; i < MAX_SHAPE * MAX_SHAPE; i++)
            {
                Vector2Int cell = new Vector2Int(i % MAX_SHAPE, i / MAX_SHAPE);
                int index = IndexOfCell(shape, cell);
                Rect rect = new Rect(area.x + cell.x * SHAPE_CELL, area.y + cell.y * SHAPE_CELL, SHAPE_CELL - 2f, SHAPE_CELL - 2f);
                EditorGUI.DrawRect(rect, index >= 0 ? FactionStyle.GetColor(selected.Faction) : new Color(0.17f, 0.17f, 0.17f));
                if (!GUI.Button(rect, GUIContent.none, GUIStyle.none)) continue;
                if (index < 0)
                {
                    shape.arraySize++;
                    shape.GetArrayElementAtIndex(shape.arraySize - 1).vector2IntValue = cell;
                }
                else if (shape.arraySize > 1)
                {
                    shape.DeleteArrayElementAtIndex(index);
                }
            }
        }

        /// <summary>칸 목록에서 그 칸의 번호를 찾는다.</summary>
        /// <param name="shape">칸 목록 속성</param>
        /// <param name="cell">찾을 칸</param>
        /// <returns>번호, 없으면 -1</returns>
        private static int IndexOfCell(SerializedProperty shape, Vector2Int cell)
        {
            for (int i = 0; i < shape.arraySize; i++)
                if (shape.GetArrayElementAtIndex(i).vector2IntValue == cell) return i;
            return -1;
        }

        /// <summary>카드 데이터 자체의 문제를 모은다 (등록 여부는 빼고).</summary>
        /// <param name="card">볼 카드</param>
        /// <returns>문제 글 목록</returns>
        private List<string> GetIssues(WagonPartData card)
        {
            List<string> issues = new List<string>();
            if (string.IsNullOrEmpty(card.Id)) issues.Add("id가 비어 있습니다.");
            else if (idCounts.TryGetValue(card.Id, out int count) && count > 1) issues.Add($"id '{card.Id}'를 {count}장이 함께 씁니다.");
            if (card.Icon == null) issues.Add("그림이 없습니다.");
            bool needsModel = card.Kind != EWagonPartKind.Spell && card.Kind != EWagonPartKind.Plank;
            if (needsModel && card.GetModel(1) == null) issues.Add("모형이 없어 임시 도형으로 보입니다.");
            if (card is TurretCardData turret && turret.Attack == null) issues.Add("쏠 공격(attack)이 없습니다.");
            if (card is BarracksCardData barracks && barracks.UnitAttack == null) issues.Add("병사 공격(unitAttack)이 없습니다.");
            return issues;
        }

        /// <summary>다른 카드와 같은 공격 데이터를 쓰는지 확인한다.</summary>
        /// <param name="card">볼 카드</param>
        /// <returns>함께 쓰는지</returns>
        private bool SharesAttack(WagonPartData card)
        {
            Object attack = GetAttack(card);
            return attack != null && cards.Exists(other => other != card && GetAttack(other) == attack);
        }

        /// <summary>포탑·성은 평타, 막사는 병사 평타를 꺼낸다.</summary>
        /// <param name="card">볼 카드</param>
        /// <returns>공격 데이터, 없으면 null</returns>
        private static Object GetAttack(WagonPartData card)
        {
            if (card is TurretCardData turret) return turret.Attack;
            return card is BarracksCardData barracks ? barracks.UnitAttack : null;
        }

        /// <summary>카드가 자기 종족 목록에만 들어 있는지 확인한다 (공용은 목록이 없어 항상 참).</summary>
        /// <param name="card">볼 카드</param>
        /// <returns>제대로 들어 있는지</returns>
        private bool IsInFactionList(WagonPartData card)
        {
            if (card.Faction == EFaction.Common) return true;
            foreach (FactionData faction in factions)
                if (Contains(faction.Cards, card) != (faction.Faction == card.Faction)) return false;
            return true;
        }

        /// <summary>목록에 카드가 있는지 확인한다.</summary>
        /// <param name="list">카드 목록</param>
        /// <param name="card">찾을 카드</param>
        /// <returns>있는지</returns>
        private static bool Contains(IReadOnlyList<WagonPartData> list, WagonPartData card)
        {
            foreach (WagonPartData item in list)
                if (item == card) return true;
            return false;
        }

        /// <summary>열린 씬에서 러너를 찾는다.</summary>
        /// <returns>러너, 러너 씬이 안 열려 있으면 null</returns>
        private static RunnerController FindRunner()
        {
            return FindFirstObjectByType<RunnerController>(FindObjectsInactive.Include);
        }

        /// <summary>러너 씬의 카드 목록을 읽어 둔다.</summary>
        /// <param name="runner">열린 씬의 러너, 없으면 null</param>
        private void ReadSceneCards(RunnerController runner)
        {
            sceneCards.Clear();
            if (runner == null) return;
            SerializedProperty list = new SerializedObject(runner).FindProperty("allCards");
            for (int i = 0; i < list.arraySize; i++) sceneCards.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
        }

        /// <summary>카드 목록 속성에서 카드의 번호를 찾는다.</summary>
        /// <param name="list">카드 목록 속성</param>
        /// <param name="card">찾을 카드</param>
        /// <returns>번호, 없으면 -1</returns>
        private static int IndexOfCard(SerializedProperty list, WagonPartData card)
        {
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == card) return i;
            return -1;
        }

        /// <summary>카드를 자기 종족 목록에 넣고 다른 종족 목록에서는 뺀다.</summary>
        /// <param name="card">등록할 카드</param>
        private void RegisterFaction(WagonPartData card)
        {
            foreach (FactionData faction in factions)
            {
                if (faction.Faction == card.Faction) AddToList(faction, "cards", card);
                else RemoveFromList(faction, "cards", card);
            }
        }

        /// <summary>대상의 카드 목록 끝에 카드를 넣는다 (이미 있으면 그대로).</summary>
        /// <param name="owner">목록을 가진 에셋이나 컴포넌트</param>
        /// <param name="field">목록 필드 이름</param>
        /// <param name="card">넣을 카드</param>
        private static void AddToList(Object owner, string field, WagonPartData card)
        {
            SerializedObject target = new SerializedObject(owner);
            SerializedProperty list = target.FindProperty(field);
            if (IndexOfCard(list, card) >= 0) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = card;
            target.ApplyModifiedProperties();
        }

        /// <summary>대상의 카드 목록에서 카드를 뺀다.</summary>
        /// <param name="owner">목록을 가진 에셋이나 컴포넌트</param>
        /// <param name="field">목록 필드 이름</param>
        /// <param name="card">뺄 카드</param>
        private static void RemoveFromList(Object owner, string field, WagonPartData card)
        {
            SerializedObject target = new SerializedObject(owner);
            SerializedProperty list = target.FindProperty(field);
            int index = IndexOfCard(list, card);
            if (index < 0) return;
            list.GetArrayElementAtIndex(index).objectReferenceValue = null;   // 참조가 남아 있으면 칸이 안 지워질 수 있다
            list.DeleteArrayElementAtIndex(index);
            target.ApplyModifiedProperties();
        }

        /// <summary>만들 카드 종류를 고르는 메뉴를 띄운다.</summary>
        private void ShowCreateMenu()
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("건물"), false, () => CreateCard<WagonPartData>(EWagonPartKind.Support));
            menu.AddItem(new GUIContent("포탑"), false, () => CreateCard<TurretCardData>(EWagonPartKind.Turret));
            menu.AddItem(new GUIContent("성"), false, () => CreateCard<TurretCardData>(EWagonPartKind.Castle));
            menu.AddItem(new GUIContent("막사"), false, () => CreateCard<BarracksCardData>(EWagonPartKind.Barracks));
            menu.AddItem(new GUIContent("마법"), false, () => CreateCard<SpellCardData>(EWagonPartKind.Spell));
            menu.ShowAsContext();
        }

        /// <summary>지금 탭의 종족으로 새 카드 에셋을 만들어 등록하고 고른다.</summary>
        /// <param name="kind">부품 종류</param>
        private void CreateCard<T>(EWagonPartKind kind) where T : WagonPartData
        {
            T card = CreateInstance<T>();
            SerializedObject created = new SerializedObject(card);
            created.FindProperty("displayName").stringValue = "새 카드";
            created.FindProperty("faction").intValue = Mathf.Max(0, tab - 1);
            created.FindProperty("kind").intValue = (int)kind;
            SerializedProperty turretStats = created.FindProperty("turretStats.stats");
            if (turretStats != null)
            {
                AddStat(turretStats, EStatType.Attack, 2d);
                AddStat(turretStats, EStatType.AttackSpeed, 1d);
                AddStat(turretStats, EStatType.AttackRange, 16d);
            }
            created.ApplyModifiedPropertiesWithoutUndo();
            AddAsset(card, "Part_New");
        }

        /// <summary>포탑 기본 스탯 한 줄을 넣는다.</summary>
        /// <param name="stats">스탯 목록 속성</param>
        /// <param name="type">스탯 종류</param>
        /// <param name="value">기본값</param>
        private static void AddStat(SerializedProperty stats, EStatType type, double value)
        {
            stats.arraySize++;
            SerializedProperty entry = stats.GetArrayElementAtIndex(stats.arraySize - 1);
            entry.FindPropertyRelative("type").intValue = (int)type;
            entry.FindPropertyRelative("baseValue").doubleValue = value;
            entry.FindPropertyRelative("min").doubleValue = 0d;
            entry.FindPropertyRelative("max").doubleValue = float.MaxValue;
            entry.FindPropertyRelative("parent").intValue = (int)EStatType.None;
        }

        /// <summary>고른 카드를 id만 비운 새 카드로 복제한다.</summary>
        private void DuplicateSelected()
        {
            WagonPartData copy = Instantiate(selected);
            SerializedObject copied = new SerializedObject(copy);
            copied.FindProperty("id").stringValue = string.Empty;
            copied.ApplyModifiedPropertiesWithoutUndo();
            AddAsset(copy, selected.name);
        }

        /// <summary>카드를 에셋으로 저장하고 종족 목록에 넣은 뒤 고른다.</summary>
        /// <param name="card">저장할 카드</param>
        /// <param name="assetName">에셋 이름 (겹치면 번호가 붙음)</param>
        private void AddAsset(WagonPartData card, string assetName)
        {
            AssetDatabase.CreateAsset(card, AssetDatabase.GenerateUniqueAssetPath($"{CARD_FOLDER}/{assetName}.asset"));
            RegisterFaction(card);
            CardDataCopier.OwnAll(card);   // 복제한 카드가 원본의 공격·연출을 함께 쓰지 않게
            Refresh();
            Select(card);
        }

        /// <summary>확인을 받은 뒤 등록을 풀고 고른 카드와 그 카드만 쓰는 공격·연출을 지운다.</summary>
        /// <param name="runner">열린 씬의 러너, 없으면 null</param>
        private void DeleteSelected(RunnerController runner)
        {
            if (Application.isPlaying || runner == null)
            {
                EditorUtility.DisplayDialog("카드 삭제", "러너 카드 목록에 빈 칸이 남지 않도록, 플레이를 끝내고 RunScene을 연 뒤 지워 주세요.", "확인");
                return;
            }
            List<string> paths = CardDataCopier.FindOwned(selected);
            paths.Insert(0, AssetDatabase.GetAssetPath(selected));
            if (!EditorUtility.DisplayDialog("카드 삭제", $"{selected.DisplayName}을(를) 삭제할까요?\n아래 에셋을 모두 지우며 되돌릴 수 없습니다.\n\n{string.Join("\n", paths)}\n\n러너 씬의 카드 목록에서도 빠지니 씬을 저장해 주세요.", "삭제", "취소")) return;
            foreach (FactionData faction in factions) RemoveFromList(faction, "cards", selected);
            RemoveFromList(runner, "allCards", selected);
            Select(null);
            List<string> failed = new List<string>();
            if (!AssetDatabase.DeleteAssets(paths.ToArray(), failed)) Debug.LogError("지우지 못한 에셋: " + string.Join(", ", failed));
            AssetDatabase.SaveAssets();
            Refresh();
        }

        /// <summary>거르기 조건에 맞는 카드인지 확인한다.</summary>
        /// <param name="card">볼 카드</param>
        /// <returns>보일지</returns>
        private bool IsVisible(WagonPartData card)
        {
            if (card == null) return false;
            if (tab > 0 && (int)card.Faction != tab - 1) return false;
            if (typeFilter > 0 && EquipmentText.CardTypeName(card.Kind) != typeNames[typeFilter - 1]) return false;
            return string.IsNullOrEmpty(search) || Matches(card.DisplayName) || Matches(card.Id);
        }

        /// <summary>글에 검색어가 들어 있는지 대소문자 없이 확인한다.</summary>
        /// <param name="text">볼 글</param>
        /// <returns>들어 있는지</returns>
        private bool Matches(string text)
        {
            return text != null && text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>레벨의 스탯 배율을 구한다.</summary>
        /// <param name="lv">레벨 (1부터)</param>
        /// <returns>배율</returns>
        private static double LevelScale(int lv)
        {
            return 1d + LEVEL_STEP * (lv - 1);
        }

        /// <summary>카드와 종족 데이터를 다시 읽고 종족·종류·가격순으로 놓는다.</summary>
        private void Refresh()
        {
            LoadAll(cards);
            LoadAll(factions);
            cards.Sort((a, b) =>
            {
                int order = a.Faction.CompareTo(b.Faction);
                if (order == 0) order = TypeIndex(a).CompareTo(TypeIndex(b));
                if (order == 0) order = a.Price.CompareTo(b.Price);
                return order != 0 ? order : string.CompareOrdinal(a.name, b.name);
            });
            CountIds();
        }

        /// <summary>카드 종류의 보일 순서를 구한다.</summary>
        /// <param name="card">카드</param>
        /// <returns>typeNames 번호</returns>
        private static int TypeIndex(WagonPartData card)
        {
            return Array.IndexOf(typeNames, EquipmentText.CardTypeName(card.Kind));
        }

        /// <summary>그 형식의 에셋을 모두 읽는다.</summary>
        /// <param name="result">담을 목록 (비우고 채운다)</param>
        private static void LoadAll<T>(List<T> result) where T : Object
        {
            result.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) result.Add(asset);
            }
        }

        /// <summary>id마다 쓰는 카드 수를 다시 센다.</summary>
        private void CountIds()
        {
            idCounts.Clear();
            foreach (WagonPartData card in cards)
            {
                if (card == null || string.IsNullOrEmpty(card.Id)) continue;
                idCounts.TryGetValue(card.Id, out int count);
                idCounts[card.Id] = count + 1;
            }
        }

        /// <summary>실행 취소로 값이 바뀌면 id 수를 다시 세고 다시 그린다.</summary>
        private void HandleUndo()
        {
            CountIds();
            Repaint();
        }

        /// <summary>편집할 카드를 바꾼다.</summary>
        /// <param name="card">고를 카드, 없으면 null</param>
        private void Select(WagonPartData card)
        {
            selected = card;
            serialized = card != null ? new SerializedObject(card) : null;
            linkedData.Clear();
            detailScroll = Vector2.zero;
            GUI.FocusControl(null);
        }
    }
}
