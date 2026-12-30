using System;
using System.Collections.Generic;
using EditorTools;
using RunSystem;
using Skills;
using SkillEditor;
using Stats;
using UISystem;
using UnityEditor;
using UnityEngine;
using CastleSystem;
using Object = UnityEngine.Object;

namespace PieceEditor
{
    // 기물을 종류별로 모아 보고, 모형·값을 비교하며 고치고, 새로 만들어 러너 씬에 등록하는 창
    public class PieceEditorWindow : EditorWindow
    {
        private const string DECK_PATH = "Assets/03_Prefabs/Castle/Chassis/Deck.prefab";   // 모형을 비운 판자의 미리보기
        private const string PIECE_FOLDER = "Assets/05_ScriptableObjects/Pieces";
        private const string DUMMY_PATH = "Assets/03_Prefabs/Castle/Common/TrainingDummy.prefab";   // 탄·폭발 미리보기에서 맞는 허수아비

        private const int MAX_SHAPE = 4;          // 몸이 차지할 수 있는 칸의 한 변
        private const int STAR_REACH = 2;         // 몸 바깥으로 별을 그릴 수 있는 칸 수
        private const int LEFT_BUTTON = 0;
        private const int RIGHT_BUTTON = 1;

        private const float LIST_RATIO = 0.42f;   // 창 너비에서 목록이 차지하는 비율
        private const float CELL_WIDTH = 92f;
        private const float CELL_HEIGHT = 112f;
        private const float PREVIEW_SIZE = 220f;
        private const float SHAPE_CELL = 22f;
        private const float SHAPE_GAP = 2f;       // 칸 모양 격자의 칸 사이 간격
        private const float VALUE_COLUMN = 120f;
        private const float VFX_PREVIEW_HEIGHT = 200f;
        private const float VFX_DISTANCE = 3f;   // 미리보기에서 적까지 거리, 탄이 작아서 가깝게 본다
        private const string BLAST_TYPE = "BlastEffect";   // 능력 폭발 효과의 클래스 이름
        private const float UNIT_PREVIEW_SIZE = 96f;

        private static readonly string[] unitClipKeys = { "Idle", "Walk", "Attack" };   // 병사 클립 이름 끝
        private static readonly string[] unitClipNames = { "대기", "걷기", "공격" };

        private static readonly EPieceKind[] kinds = (EPieceKind[])Enum.GetValues(typeof(EPieceKind));   // 거르기·정렬에 쓰는 기물 종류 순서
        private static readonly EFaction[] races =      // 거르기·정렬에 쓰는 종족 순서 (기물 시트와 같음)
        {
            EFaction.Human, EFaction.Dwarf, EFaction.Elf, EFaction.Orc, EFaction.Pirate, EFaction.Undead, EFaction.Demon, EFaction.Common,
        };
        private static readonly Color bodyAreaColor = new Color(0.17f, 0.17f, 0.17f);   // 몸을 그릴 수 있는 빈 칸
        private static readonly Color starAreaColor = new Color(0.12f, 0.12f, 0.12f);   // 별만 그릴 수 있는 바깥 칸

        private static readonly HashSet<string> handledFields = new HashSet<string>      // 따로 그리거나 기물에 쓰지 않는 필드
        {
            "m_Script", "id", "displayName", "price", "faction", "kind", "tags", "icon", "color", "shape", "stars",
            "grade", "description", "prefab", "passives",
        };

        private readonly List<PieceData> pieces = new List<PieceData>();
        private readonly List<FactionData> factions = new List<FactionData>();
        private readonly Dictionary<string, int> idCounts = new Dictionary<string, int>();   // id마다 쓰는 기물 수

        private int raceFilter;     // 0 = 모든 종족, 그 뒤는 races 번호 + 1
        private int typeFilter;     // 0 = 모든 종류, 그 뒤는 kinds 번호 + 1
        private string search = string.Empty;

        private PieceData selected;
        private SerializedObject serialized;
        private readonly AssetNameField nameField = new AssetNameField();
        private PieceModelPreview preview;
        private SkillPreview vfxPreview;   // 포탑의 탄·폭발 미리보기
        private double vfxStartTime;
        private int shotCount = 1;   // 미리보기 연사 수
        private int unitClip = 2;    // 소환 병사 미리보기에서 보는 동작 (unitClipKeys 번호)
        private bool showBlast;      // 미리보기에서 능력 폭발도 보일지
        private readonly LinkedDataDrawer linkedData = new LinkedDataDrawer();   // 공격·연출 데이터를 펼쳐 고치는 칸

        private Vector2 listScroll;
        private Vector2 detailScroll;

        #region 창 열고 닫기

        /// <summary>기물 에디터 창을 연다.</summary>
        [MenuItem("Tools/Arcane Circle/Piece Editor")]
        private static void Open()
        {
            GetWindow<PieceEditorWindow>("Piece Editor").minSize = new Vector2(900f, 480f);
        }

        /// <summary>미리보기를 만들고 기물을 읽는다.</summary>
        private void OnEnable()
        {
            preview = new PieceModelPreview();
            vfxPreview = new SkillPreview { TargetDistance = VFX_DISTANCE };
            vfxStartTime = EditorApplication.timeSinceStartup;
            Undo.undoRedoPerformed += HandleUndo;
            EditorApplication.update += HandleEditorUpdate;
            Refresh();
            Select(selected);   // 재컴파일 뒤에도 고른 기물을 이어서 편집
        }

        /// <summary>미리보기를 정리하고 구독을 푼다.</summary>
        private void OnDisable()
        {
            Undo.undoRedoPerformed -= HandleUndo;
            EditorApplication.update -= HandleEditorUpdate;
            preview.Dispose();
            vfxPreview.Dispose();
        }

        /// <summary>포탑이나 막사를 골랐으면 미리보기가 움직이도록 다시 그린다.</summary>
        private void HandleEditorUpdate()
        {
            if (GetVfx() != null || selected is BarracksPieceData) Repaint();
        }

        /// <summary>프로젝트 에셋이 바뀌면 기물을 다시 읽는다.</summary>
        private void OnProjectChange()
        {
            Refresh();
            Repaint();
        }

        /// <summary>거르기 줄 아래에 목록과 상세를 나란히 그린다.</summary>
        private void OnGUI()
        {
            DrawFilters();
            EditorGUILayout.BeginHorizontal();
            DrawList();
            if (selected == null) EditorGUILayout.HelpBox("왼쪽에서 기물을 고르거나 새로 만드세요.", MessageType.Info);
            else DrawDetail();
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>실행 취소로 값이 바뀌면 id 수를 다시 세고 다시 그린다.</summary>
        private void HandleUndo()
        {
            CountIds();
            Repaint();
        }

        #endregion

        #region 목록

        /// <summary>종족 버튼 줄과 종류·검색칸을 그린다.</summary>
        private void DrawFilters()
        {
            string[] raceNames = new string[races.Length + 1];
            raceNames[0] = "전체";
            for (int i = 0; i < races.Length; i++) raceNames[i + 1] = EquipmentText.FactionName(races[i]);
            int picked = GUILayout.Toolbar(raceFilter, raceNames);
            if (picked != raceFilter) listScroll = Vector2.zero;   // 종족을 바꾸면 목록 맨 위부터 보인다
            raceFilter = picked;
            EditorGUILayout.BeginHorizontal();
            string[] options = new string[kinds.Length + 1];
            options[0] = "모든 종류";
            for (int i = 0; i < kinds.Length; i++) options[i + 1] = EquipmentText.KindName(kinds[i]);
            typeFilter = EditorGUILayout.Popup(typeFilter, options, GUILayout.Width(110f));
            search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>만들기·복제·삭제 버튼, 기물 격자, 종류별 개수를 그린다.</summary>
        private void DrawList()
        {
            float width = position.width * LIST_RATIO;
            EditorGUILayout.BeginVertical(GUILayout.Width(width));
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("새 기물")) ShowCreateMenu();
            using (new EditorGUI.DisabledScope(selected == null))
            {
                if (GUILayout.Button("복제", GUILayout.Width(50f))) DuplicateSelected();
                if (GUILayout.Button("삭제", GUILayout.Width(50f)))
                {
                    DeleteSelected();
                    GUIUtility.ExitGUI();   // 지운 에셋을 이번 GUI 패스에서 더 그리지 않게
                }
            }
            EditorGUILayout.EndHorizontal();

            List<PieceData> visible = pieces.FindAll(IsVisible);
            int columns = Mathf.Max(1, Mathf.FloorToInt((width - 24f) / CELL_WIDTH));
            int rows = Mathf.CeilToInt(visible.Count / (float)columns);
            listScroll = EditorGUILayout.BeginScrollView(listScroll, EditorStyles.helpBox);
            Rect grid = GUILayoutUtility.GetRect(columns * CELL_WIDTH, rows * CELL_HEIGHT, GUILayout.ExpandWidth(false));
            for (int i = 0; i < visible.Count; i++)
            {
                Rect cell = new Rect(grid.x + i % columns * CELL_WIDTH, grid.y + i / columns * CELL_HEIGHT, CELL_WIDTH - 4f, CELL_HEIGHT - 4f);
                DrawCell(cell, visible[i]);
            }
            EditorGUILayout.EndScrollView();
            DrawCounts();
            EditorGUILayout.EndVertical();
        }

        /// <summary>스프라이트를 비율을 지켜 영역 가운데에 그린다.</summary>
        /// <param name="rect">그릴 영역</param>
        /// <param name="sprite">그릴 스프라이트</param>
        private static void DrawSprite(Rect rect, Sprite sprite)
        {
            if (sprite == null) return;
            Rect source = sprite.textureRect;
            Texture2D texture = sprite.texture;
            float scale = Mathf.Min(rect.width / source.width, rect.height / source.height);
            Vector2 size = source.size * scale;
            Rect fit = new Rect(rect.center - size * 0.5f, size);
            Rect uv = new Rect(source.x / texture.width, source.y / texture.height, source.width / texture.width, source.height / texture.height);
            GUI.DrawTextureWithTexCoords(fit, texture, uv);
        }

        /// <summary>기물 한 칸(등급·종족 색 띠, 그림, 이름, 종족·등급·가격, 경고)을 그리고 누르면 고른다.</summary>
        /// <param name="cell">그릴 영역</param>
        /// <param name="piece">기물</param>
        private void DrawCell(Rect cell, PieceData piece)
        {
            EditorGUI.DrawRect(cell, piece == selected ? new Color(0.25f, 0.42f, 0.6f) : new Color(0.17f, 0.17f, 0.17f));
            EditorGUI.DrawRect(new Rect(cell.x, cell.y, cell.width, 4f), GradeStyle.GetColor(piece.Grade));
            EditorGUI.DrawRect(new Rect(cell.x, cell.y + 4f, 4f, cell.height - 4f), FactionStyle.GetColor(piece.Faction));
            DrawSprite(new Rect(cell.x + 10f, cell.y + 8f, cell.width - 20f, 64f), piece.Icon);
            GUI.Label(new Rect(cell.x, cell.y + 72f, cell.width, 18f), piece.DisplayName, EditorStyles.centeredGreyMiniLabel);
            GUI.Label(new Rect(cell.x, cell.y + 88f, cell.width, 18f), $"{EquipmentText.FactionName(piece.Faction)} · {GradeStyle.GetName(piece.Grade)} · {piece.Price}G", EditorStyles.centeredGreyMiniLabel);
            List<string> issues = GetIssues(piece);
            if (SharesAttack(piece)) issues.Add("다른 기물과 같은 공격 데이터를 씀");
            string tooltip = string.Join("\n", issues);
            if (issues.Count > 0) GUI.Label(new Rect(cell.xMax - 22f, cell.y + 6f, 20f, 20f), EditorGUIUtility.IconContent("console.warnicon.sml"));
            if (GUI.Button(cell, new GUIContent(string.Empty, tooltip), GUIStyle.none)) Select(piece);
        }

        /// <summary>고른 종족의 기물 수와 종류별 개수를 그린다.</summary>
        private void DrawCounts()
        {
            List<PieceData> counted = pieces.FindAll(IsRaceShown);
            string detail = string.Empty;
            foreach (EPieceKind kind in kinds) detail += $"   {EquipmentText.KindName(kind)} {counted.FindAll(piece => piece.Kind == kind).Count}";
            EditorGUILayout.LabelField($"{(raceFilter > 0 ? EquipmentText.FactionName(races[raceFilter - 1]) : "전체")} 기물 {counted.Count}개{detail}", EditorStyles.boldLabel);
        }

        /// <summary>거르기 조건에 맞는 기물인지 확인한다.</summary>
        /// <param name="piece">볼 기물</param>
        /// <returns>보일지</returns>
        private bool IsVisible(PieceData piece)
        {
            if (piece == null || !IsRaceShown(piece)) return false;
            if (typeFilter > 0 && piece.Kind != kinds[typeFilter - 1]) return false;
            return string.IsNullOrEmpty(search) || Matches(piece.DisplayName) || Matches(piece.Id);
        }

        /// <summary>고른 종족의 기물인지 확인한다.</summary>
        /// <param name="piece">볼 기물</param>
        /// <returns>모든 종족을 보거나 종족이 같은지</returns>
        private bool IsRaceShown(PieceData piece)
        {
            return piece != null && (raceFilter == 0 || piece.Faction == races[raceFilter - 1]);
        }

        /// <summary>글에 검색어가 들어 있는지 대소문자 없이 확인한다.</summary>
        /// <param name="text">볼 글</param>
        /// <returns>들어 있는지</returns>
        private bool Matches(string text)
        {
            return text != null && text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        #endregion

        #region 상세

        /// <summary>고른 기물의 모형, 설명, 값, 경고, 편집칸을 그린다.</summary>
        private void DrawDetail()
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
            DrawVfxPreview();
            DrawUnitPreview();
            DrawIssues();
            DrawValueTable();
            DrawFields();
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("Project에서 보기")) EditorGUIUtility.PingObject(selected);
            EditorGUILayout.EndVertical();
            if (serialized.ApplyModifiedProperties()) CountIds();
        }

        /// <summary>공격력·병사 수·스탯·능력·패시브 값을 표로 그린다.</summary>
        private void DrawValueTable()
        {
            if (selected.IsPlank) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("값", EditorStyles.boldLabel);
            if (selected is TurretPieceData turret)
            {
                StatBlock block = turret.TurretStats;
                DrawRow("공격력", $"{block.GetBaseValue(EStatType.Attack):0.##}");
                DrawRow("초당 피해 (치명타 제외)", $"{block.GetBaseValue(EStatType.Attack) * block.GetBaseValue(EStatType.AttackSpeed):0.##}");
            }
            if (selected is BarracksPieceData barracks) DrawRow("한 번에 나오는 병사 수", $"{barracks.SquadSize}");
            if (selected is BarracksPieceData { UnitData: UnitData unitData }) foreach (StatModifier stat in unitData.StatModifiers) EditorGUILayout.LabelField($"병사 {EquipmentText.Line(stat)}", EditorStyles.wordWrappedLabel);
            foreach (StatModifier stat in selected.Stats) EditorGUILayout.LabelField(EquipmentText.Line(stat), EditorStyles.wordWrappedLabel);
            foreach (TriggerAbility ability in selected.AllAbilities) EditorGUILayout.LabelField($"능력: {AbilityText.Line(ability)}", EditorStyles.wordWrappedLabel);
            foreach (PassiveAbility passive in selected.AllPassives) foreach (PassiveEffect effect in passive.Effects) if (effect != null) EditorGUILayout.LabelField($"{passive.Header()}: {passive.Describe(effect, 1d)}", EditorStyles.wordWrappedLabel);
        }

        /// <summary>표 한 줄을 그린다.</summary>
        /// <param name="label">줄 이름</param>
        /// <param name="value">값 글</param>
        private static void DrawRow(string label, string value)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, GUILayout.MinWidth(120f));
            EditorGUILayout.LabelField(value, GUILayout.Width(VALUE_COLUMN));
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>기본 정보, 칸 모양, 나머지 필드(스탯·보너스·종류별 값)를 그린다.</summary>
        private void DrawFields()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("기본 정보", EditorStyles.boldLabel);
            foreach (string field in new[] { "id", "displayName", "faction", "grade", "price", "kind", "tags", "icon", "color", "hp" }) EditorGUILayout.PropertyField(serialized.FindProperty(field));
            EditorGUILayout.Space();
            DrawShape();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("효과", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serialized.FindProperty("passives"), new GUIContent("패시브 (늘 걸려 있음)"));
            SerializedProperty property = serialized.GetIterator();
            for (bool enter = true; property.NextVisible(enter); enter = false)
            {
                if (property.name == "stats" && selected is BarracksPieceData) continue;   // 막사의 스탯은 병사 데이터에서 고친다
                if (!handledFields.Contains(property.name)) linkedData.Draw(property, selected);
            }
        }

        /// <summary>왼쪽 클릭으로 몸, 오른쪽 클릭으로 별을 켜고 끄는 격자를 그린다.</summary>
        private void DrawShape()
        {
            EditorGUILayout.LabelField("칸 모양과 별 (위가 성 앞, 왼쪽 클릭 = 몸, 오른쪽 클릭 = 별)", EditorStyles.boldLabel);
            SerializedProperty shape = serialized.FindProperty("shape");
            SerializedProperty stars = serialized.FindProperty("stars");
            int side = MAX_SHAPE + STAR_REACH * 2;
            Rect area = GUILayoutUtility.GetRect(side * SHAPE_CELL, side * SHAPE_CELL, GUILayout.ExpandWidth(false));
            for (int i = 0; i < side * side; i++)
            {
                Vector2Int spot = new Vector2Int(i % side, i / side);
                Vector2Int cell = spot - Vector2Int.one * STAR_REACH;
                bool isBodyArea = cell.x >= 0 && cell.y >= 0 && cell.x < MAX_SHAPE && cell.y < MAX_SHAPE;
                Rect rect = new Rect(area.x + spot.x * SHAPE_CELL, area.y + spot.y * SHAPE_CELL, SHAPE_CELL - SHAPE_GAP, SHAPE_CELL - SHAPE_GAP);
                EditorGUI.DrawRect(rect, IndexOfCell(shape, cell) >= 0 ? GradeStyle.GetColor(selected.Grade) : isBodyArea ? bodyAreaColor : starAreaColor);
                if (IndexOfCell(stars, cell) >= 0) GUI.Label(rect, "★", EditorStyles.centeredGreyMiniLabel);
                Event input = Event.current;
                if (input.type != EventType.MouseDown || !rect.Contains(input.mousePosition)) continue;
                if (input.button == LEFT_BUTTON && isBodyArea) ToggleBody(shape, stars, cell);
                else if (input.button == RIGHT_BUTTON && IndexOfCell(shape, cell) < 0) ToggleCell(stars, cell);
                else continue;
                GUI.changed = true;
                input.Use();
            }
        }

        /// <summary>몸 칸을 켜고 끈다 (마지막 한 칸은 못 끄고, 켠 칸의 별은 지운다).</summary>
        /// <param name="shape">몸 칸 목록</param>
        /// <param name="stars">별 칸 목록</param>
        /// <param name="cell">누른 칸</param>
        private static void ToggleBody(SerializedProperty shape, SerializedProperty stars, Vector2Int cell)
        {
            if (shape.arraySize == 1 && IndexOfCell(shape, cell) >= 0) return;
            ToggleCell(shape, cell);
            if (IndexOfCell(stars, cell) >= 0) ToggleCell(stars, cell);
        }

        /// <summary>칸이 목록에 있으면 빼고 없으면 넣는다.</summary>
        /// <param name="cells">칸 목록</param>
        /// <param name="cell">누른 칸</param>
        private static void ToggleCell(SerializedProperty cells, Vector2Int cell)
        {
            int index = IndexOfCell(cells, cell);
            if (index >= 0)
            {
                cells.DeleteArrayElementAtIndex(index);
                return;
            }
            cells.arraySize++;
            cells.GetArrayElementAtIndex(cells.arraySize - 1).vector2IntValue = cell;
        }

        /// <summary>칸 목록에서 그 칸의 번호를 찾는다.</summary>
        /// <param name="cells">칸 목록 속성</param>
        /// <param name="cell">찾을 칸</param>
        /// <returns>번호, 없으면 -1</returns>
        private static int IndexOfCell(SerializedProperty cells, Vector2Int cell)
        {
            for (int i = 0; i < cells.arraySize; i++)
                if (cells.GetArrayElementAtIndex(i).vector2IntValue == cell) return i;
            return -1;
        }

        #endregion

        #region 미리보기

        /// <summary>기물 모형을 그린다.</summary>
        private void DrawModel()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(PREVIEW_SIZE));
            Rect rect = GUILayoutUtility.GetRect(PREVIEW_SIZE, PREVIEW_SIZE, GUILayout.ExpandWidth(false));
            GameObject model = selected.Model;
            bool usesDeck = model == null && selected.IsPlank;   // 이런 판자는 종족 성의 바닥으로 깔린다
            if (usesDeck) model = AssetDatabase.LoadAssetAtPath<GameObject>(DECK_PATH);
            if (model != null)
            {
                preview.Draw(rect, model);
                if (usesDeck) GUI.Label(rect, "종족 성의 바닥 모형을 씁니다", EditorStyles.centeredGreyMiniLabel);
            }
            else
            {
                EditorGUI.DrawRect(rect, new Color(0.22f, 0.22f, 0.25f));
                GUI.Label(rect, "모형 없음", EditorStyles.centeredGreyMiniLabel);
            }
            EditorGUILayout.EndVertical();
        }

        /// <summary>포탑이면 탄이 날아가 터지는 모습을 반복해서 그린다.</summary>
        private void DrawVfxPreview()
        {
            SkillVfxData vfx = GetVfx();
            if (vfx == null) return;
            EditorGUILayout.LabelField("탄·폭발 미리보기", EditorStyles.boldLabel);
            Rect rect = GUILayoutUtility.GetRect(PREVIEW_SIZE, VFX_PREVIEW_HEIGHT, GUILayout.ExpandWidth(true));
            bool hasBlast = FindBlast(out GameObject blastPrefab, out float blastScale, out float blastRadius);
            EditorGUILayout.BeginHorizontal();
            shotCount = EditorGUILayout.IntSlider("연사 수", shotCount, 1, 10);
            if (hasBlast) showBlast = EditorGUILayout.ToggleLeft("능력 폭발 보기", showBlast, GUILayout.Width(110f));
            EditorGUILayout.EndHorizontal();
            vfxPreview.ShotCount = shotCount;
            vfxPreview.SetBlast(hasBlast && showBlast ? blastPrefab : null, blastScale, blastRadius);
            vfxPreview.SetActors(selected.Model, AssetDatabase.LoadAssetAtPath<GameObject>(DUMMY_PATH));
            float time = (float)((EditorApplication.timeSinceStartup - vfxStartTime) % vfxPreview.GetLoopLength(vfx));
            vfxPreview.Draw(rect, vfx, time);
        }

        /// <summary>막사를 골랐으면 소환 병사의 움직이는 그림과 정보를 그린다.</summary>
        private void DrawUnitPreview()
        {
            if (!(selected is BarracksPieceData { UnitData: UnitData unit } barracks)) return;
            EditorGUILayout.LabelField("소환 병사", EditorStyles.boldLabel);
            RuntimeAnimatorController controller = unit.Animator;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(UNIT_PREVIEW_SIZE * 2f));
            Rect rect = GUILayoutUtility.GetRect(UNIT_PREVIEW_SIZE * 2f, UNIT_PREVIEW_SIZE, GUILayout.ExpandWidth(false));
            EditorGUI.DrawRect(rect, new Color(0.22f, 0.22f, 0.25f));
            AnimationClip clip = null;
            if (controller != null)
            {
                foreach (AnimationClip candidate in controller.animationClips)
                {
                    if (candidate.name.EndsWith(unitClipKeys[unitClip], StringComparison.Ordinal)) clip = candidate;
                }
            }
            Sprite sprite = clip != null ? GetFrame(clip, (float)(EditorApplication.timeSinceStartup % Mathf.Max(clip.length, 0.01f))) : null;
            if (sprite != null) DrawSprite(rect, sprite);
            else GUI.Label(rect, "병사 그림 없음", EditorStyles.centeredGreyMiniLabel);
            unitClip = GUILayout.Toolbar(unitClip, unitClipNames);
            EditorGUILayout.EndVertical();
            string move = unit.Move == EUnitMove.Ground ? "걷는 병사" : "나는 병사";
            string info = $"{(controller != null ? controller.name : "-")}\n{move} · {barracks.SquadSize}명\n"
                + $"사거리 {unit.Range:0.#}m\n"
                + $"크기 ×{unit.Scale:0.##} · 체력 {unit.Stats.GetBaseValue(Stats.EStatType.MaxHp):0.#}";
            EditorGUILayout.LabelField(info, EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>스프라이트 클립에서 그 시간에 보이는 프레임을 찾는다.</summary>
        /// <param name="clip">스프라이트 클립</param>
        /// <param name="time">클립 안 시간 (초)</param>
        /// <returns>프레임 스프라이트, 없으면 null</returns>
        private static Sprite GetFrame(AnimationClip clip, float time)
        {
            EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            if (bindings.Length == 0) return null;
            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
            Sprite frame = null;
            foreach (ObjectReferenceKeyframe key in keys)
            {
                if (key.time <= time || frame == null) frame = key.value as Sprite;
            }
            return frame;
        }

        /// <summary>고른 기물의 능력 중 첫 폭발 효과의 VFX·크기·반경을 찾는다.</summary>
        /// <param name="prefab">폭발 VFX 프리팹</param>
        /// <param name="scale">VFX 크기 배율</param>
        /// <param name="radius">폭발 반경 (m)</param>
        /// <returns>폭발 효과가 있는지</returns>
        private bool FindBlast(out GameObject prefab, out float scale, out float radius)
        {
            if (FindBlast(serialized, "abilities", out prefab, out scale, out radius)) return true;
            if (!(selected is BarracksPieceData { UnitData: UnitData unit })) return false;
            foreach (SkillData skill in unit.Skills)
            {
                using SerializedObject skillSerialized = new SerializedObject(skill);
                if (FindBlast(skillSerialized, "ability", out prefab, out scale, out radius)) return true;
            }
            return false;
        }

        /// <summary>기물이나 스킬 데이터의 능력 중 첫 폭발 효과를 찾는다.</summary>
        /// <param name="source">능력을 가진 데이터</param>
        /// <param name="field">능력을 담은 칸 이름</param>
        /// <param name="prefab">폭발 VFX 프리팹</param>
        /// <param name="scale">VFX 크기 배율</param>
        /// <param name="radius">폭발 반경 (m)</param>
        /// <returns>폭발 효과가 있는지</returns>
        private static bool FindBlast(SerializedObject source, string field, out GameObject prefab, out float scale, out float radius)
        {
            prefab = null;
            scale = 1f;
            radius = 0f;
            SerializedProperty property = source.FindProperty(field);
            SerializedProperty end = property.GetEndProperty();
            for (bool enter = true; property.Next(enter) && !SerializedProperty.EqualContents(property, end); enter = true)
            {
                if (property.propertyType != SerializedPropertyType.ManagedReference || !property.managedReferenceFullTypename.EndsWith(BLAST_TYPE, StringComparison.Ordinal)) continue;
                prefab = property.FindPropertyRelative("vfxPrefab").objectReferenceValue as GameObject;
                scale = property.FindPropertyRelative("vfxScale").floatValue;
                radius = property.FindPropertyRelative("radius").floatValue;
                return prefab != null;
            }
            return false;
        }

        /// <summary>고른 기물이 포탑이면 쏘는 공격의 VFX 데이터를 찾는다.</summary>
        /// <returns>VFX 데이터, 포탑이 아니거나 없으면 null</returns>
        private SkillVfxData GetVfx()
        {
            if (!(selected is TurretPieceData turret) || turret.Attack == null) return null;
            return turret.Attack.Vfx;
        }

        #endregion

        #region 문제 찾기

        /// <summary>데이터 경고와 빠진 등록을 채우는 버튼을 그린다.</summary>
        private void DrawIssues()
        {
            foreach (string issue in GetIssues(selected)) EditorGUILayout.HelpBox(issue, MessageType.Warning);
            if (SharesAttack(selected) && DrawFixRow("다른 기물과 같은 공격 데이터를 씁니다.", "나누기", false))
            {
                PieceDataCopier.OwnAll(selected);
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

        /// <summary>기물 데이터 자체의 문제를 모은다 (등록 여부는 빼고).</summary>
        /// <param name="piece">볼 기물</param>
        /// <returns>문제 글 목록</returns>
        private List<string> GetIssues(PieceData piece)
        {
            List<string> issues = new List<string>();
            if (string.IsNullOrEmpty(piece.Id)) issues.Add("id가 비어 있습니다.");
            else if (idCounts.TryGetValue(piece.Id, out int count) && count > 1) issues.Add($"id '{piece.Id}'를 {count}개가 함께 씁니다.");
            if (piece.Icon == null) issues.Add("그림이 없습니다.");
            bool needsModel = !piece.IsPlank;
            if (needsModel && piece.Model == null) issues.Add("모형이 없어 임시 도형으로 보입니다.");
            if (piece is TurretPieceData turret && turret.Attack == null) issues.Add("쏠 공격(attack)이 없습니다.");
            if (piece is BarracksPieceData { UnitData: null }) issues.Add("내보낼 병사(unitData)가 없습니다.");
            return issues;
        }

        /// <summary>다른 기물과 같은 공격 데이터를 쓰는지 확인한다.</summary>
        /// <param name="piece">볼 기물</param>
        /// <returns>함께 쓰는지</returns>
        private bool SharesAttack(PieceData piece)
        {
            Object attack = GetAttack(piece);
            return attack != null && pieces.Exists(other => other != piece && GetAttack(other) == attack);
        }

        /// <summary>포탑·성은 평타, 막사는 병사 평타를 꺼낸다.</summary>
        /// <param name="piece">볼 기물</param>
        /// <returns>공격 데이터, 없으면 null</returns>
        private static Object GetAttack(PieceData piece)
        {
            if (piece is TurretPieceData turret) return turret.Attack;
            return piece is BarracksPieceData { UnitData: UnitData unit } ? unit.Attack : null;
        }

        #endregion

        #region 만들고 지우기

        /// <summary>만들 기물 종류를 고르는 메뉴를 띄운다.</summary>
        private void ShowCreateMenu()
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("건물"), false, () => CreatePiece<PieceData>(EPieceKind.Support));
            menu.AddItem(new GUIContent("포탑"), false, () => CreatePiece<TurretPieceData>(EPieceKind.Turret));
            menu.AddItem(new GUIContent("막사"), false, () => CreatePiece<BarracksPieceData>(EPieceKind.Barracks));
            menu.ShowAsContext();
        }

        /// <summary>공용으로 새 기물 에셋을 만들어 등록하고 고른다.</summary>
        /// <param name="kind">기물 종류</param>
        private void CreatePiece<T>(EPieceKind kind) where T : PieceData
        {
            T piece = CreateInstance<T>();
            SerializedObject created = new SerializedObject(piece);
            created.FindProperty("displayName").stringValue = "새 기물";
            created.FindProperty("kind").intValue = (int)kind;
            SerializedProperty turretStats = created.FindProperty("turretStats.stats");
            if (turretStats != null)
            {
                AddStat(turretStats, EStatType.Attack, 2d);
                AddStat(turretStats, EStatType.AttackSpeed, 1d);
                AddStat(turretStats, EStatType.AttackRange, 16d);
            }
            created.ApplyModifiedPropertiesWithoutUndo();
            AddAsset(piece, "Part_New");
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

        /// <summary>고른 기물을 id만 비운 새 기물로 복제한다.</summary>
        private void DuplicateSelected()
        {
            PieceData copy = Instantiate(selected);
            SerializedObject copied = new SerializedObject(copy);
            copied.FindProperty("id").stringValue = string.Empty;
            copied.ApplyModifiedPropertiesWithoutUndo();
            AddAsset(copy, selected.name);
        }

        /// <summary>기물을 에셋으로 저장하고 고른다.</summary>
        /// <param name="piece">저장할 기물</param>
        /// <param name="assetName">에셋 이름 (겹치면 번호가 붙음)</param>
        private void AddAsset(PieceData piece, string assetName)
        {
            AssetDatabase.CreateAsset(piece, AssetDatabase.GenerateUniqueAssetPath($"{PIECE_FOLDER}/{assetName}.asset"));
            if (piece is BarracksPieceData { UnitData: null } barracks) PieceDataCopier.CreateUnit(barracks);
            PieceDataCopier.OwnAll(piece);   // 복제한 기물이 원본의 공격·연출을 함께 쓰지 않게
            Refresh();
            Select(piece);
        }

        /// <summary>확인을 받은 뒤 등록을 풀고 고른 기물과 그 기물만 쓰는 공격·연출을 지운다.</summary>
        private void DeleteSelected()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("기물 삭제", "플레이를 끝낸 뒤 지워 주세요.", "확인");
                return;
            }
            if (factions.Exists(faction => new List<PieceData>(faction.Starters).Contains(selected)))
            {
                EditorUtility.DisplayDialog("기물 삭제", "종족의 시작 기물입니다. 종족 데이터에서 먼저 빼 주세요.", "확인");
                return;
            }
            List<string> paths = PieceDataCopier.FindOwned(selected);
            paths.Insert(0, AssetDatabase.GetAssetPath(selected));
            if (!EditorUtility.DisplayDialog("기물 삭제", $"{selected.DisplayName}을(를) 삭제할까요?\n아래 에셋을 모두 지우며 되돌릴 수 없습니다.\n\n{string.Join("\n", paths)}", "삭제", "취소")) return;
            Select(null);
            List<string> failed = new List<string>();
            if (!AssetDatabase.DeleteAssets(paths.ToArray(), failed)) Debug.LogError("지우지 못한 에셋: " + string.Join(", ", failed));
            AssetDatabase.SaveAssets();
            Refresh();
        }

        #endregion

        #region 에셋 읽기

        /// <summary>기물과 종족 데이터를 다시 읽고 종족·종류·등급·가격순으로 놓는다.</summary>
        private void Refresh()
        {
            LoadAll(pieces);
            LoadAll(factions);
            pieces.Sort((a, b) =>
            {
                int order = Array.IndexOf(races, a.Faction).CompareTo(Array.IndexOf(races, b.Faction));
                if (order == 0) order = TypeIndex(a).CompareTo(TypeIndex(b));
                if (order == 0) order = a.Grade.CompareTo(b.Grade);
                if (order == 0) order = a.Price.CompareTo(b.Price);
                return order != 0 ? order : string.CompareOrdinal(a.name, b.name);
            });
            CountIds();
        }

        /// <summary>기물 종류의 보일 순서를 구한다.</summary>
        /// <param name="piece">기물</param>
        /// <returns>kinds 번호</returns>
        private static int TypeIndex(PieceData piece)
        {
            return Array.IndexOf(kinds, piece.Kind);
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

        /// <summary>id마다 쓰는 기물 수를 다시 센다.</summary>
        private void CountIds()
        {
            idCounts.Clear();
            foreach (PieceData piece in pieces)
            {
                if (piece == null || string.IsNullOrEmpty(piece.Id)) continue;
                idCounts.TryGetValue(piece.Id, out int count);
                idCounts[piece.Id] = count + 1;
            }
        }

        /// <summary>편집할 기물을 바꾼다.</summary>
        /// <param name="piece">고를 기물, 없으면 null</param>
        private void Select(PieceData piece)
        {
            selected = piece;
            serialized = piece != null ? new SerializedObject(piece) : null;
            linkedData.Clear();
            detailScroll = Vector2.zero;
            GUI.FocusControl(null);
        }

        #endregion
    }
}
