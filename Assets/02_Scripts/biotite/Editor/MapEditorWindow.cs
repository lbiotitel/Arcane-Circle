using System.Collections.Generic;
using Enemies;
using Maps;
using UnityEditor;
using UnityEngine;

namespace MapEditor
{
    // 던전을 골라 던전 정보(이름·아이콘·지도 위치·선행 던전·지도 규칙)와 그 지도 규칙의 테마(1인칭 미리보기)·생성 규칙·적 목록·보스·층 배율·보물 상자를 편집하고, 적 배치 템플릿을 만들어 위에서 본 배치 그림으로 확인하는 창
    public class MapEditorWindow : EditorWindow
    {
        private const string MAP_FOLDER = "Assets/05_ScriptableObjects/Map";
        private const float LIST_WIDTH = 200f;
        private const float SETTINGS_WIDTH = 380f;
        private const float PREVIEW_HEIGHT = 260f;
        private const float PREVIEW_MARGIN = 1f;   // 배치 범위 둘레 여백 (m)
        private const float DOT_SIZE = 14f;        // 적 점 크기 (px)

        private const float TABLE_FLOOR_WIDTH = 70f;   // 층 배율 표의 층 칸 너비 (px)

        private const int THEME_PREVIEW_ROOMS = 3;     // 테마 미리보기로 지을 방 수

        private readonly List<DungeonData> dungeons = new List<DungeonData>();
        private DungeonData selectedDungeon;
        private SerializedObject dungeonSerialized;

        private MapGenerationData selected;      // 고른 던전의 지도 규칙, 없으면 null
        private SerializedObject serialized;
        private int templateIndex;

        private readonly Dictionary<Object, SerializedObject> assetSerialized = new Dictionary<Object, SerializedObject>();   // 펼쳐 고치는 참조 에셋(적, 층 배율 표)의 직렬화 객체
        private readonly HashSet<EnemyData> expandedEnemies = new HashSet<EnemyData>();
        private bool showFloorTable = true;
        private Vector2 listScroll;
        private Vector2 settingsScroll;
        private Vector2 templateScroll;

        private MapThemePreview themePreview;   // 창이 켜져 있는 동안 쓰는 테마 미리보기 장면
        private float viewDistance = 3f;        // 미리보기 시점이 출발점에서 앞으로 간 거리 (m)
        private bool showThemeFields;           // 테마 데이터를 펼쳐 보이는지

        /// <summary>지도 에디터 창을 연다.</summary>
        [MenuItem("Tools/Arcane Circle/Map Editor")]
        private static void Open()
        {
            GetWindow<MapEditorWindow>("Map Editor");
        }

        /// <summary>던전 목록을 읽고 테마 미리보기 장면을 만든다.</summary>
        private void OnEnable()
        {
            themePreview = new MapThemePreview();
            RefreshDungeons();
        }

        /// <summary>테마 미리보기 장면을 정리한다.</summary>
        private void OnDisable()
        {
            themePreview?.Dispose();
            themePreview = null;
        }

        /// <summary>프로젝트 에셋이 바뀌면 목록을 다시 읽는다.</summary>
        private void OnProjectChange()
        {
            assetSerialized.Clear();
            RefreshDungeons();
            Repaint();
        }

        /// <summary>목록, 설정, 템플릿을 가로로 나란히 그린다.</summary>
        private void OnGUI()
        {
            EditorGUILayout.BeginHorizontal();
            DrawList();
            if (selectedDungeon == null) EditorGUILayout.HelpBox("왼쪽에서 던전을 고르세요.", MessageType.Info);
            else
            {
                serialized?.Update();
                DrawSettings();
                if (selected != null)
                {
                    EditorGUILayout.BeginVertical();
                    DrawThemePreview();
                    DrawTemplates();
                    EditorGUILayout.EndVertical();
                }
                serialized?.ApplyModifiedProperties();
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>던전 에셋 목록을 이름(없으면 파일명)으로 그린다.</summary>
        private void DrawList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(LIST_WIDTH));
            EditorGUILayout.LabelField("던전", EditorStyles.boldLabel);
            listScroll = EditorGUILayout.BeginScrollView(listScroll, EditorStyles.helpBox);
            foreach (DungeonData dungeon in dungeons)
            {
                if (dungeon == null) continue;
                bool isSelected = dungeon == selectedDungeon;
                string label = string.IsNullOrEmpty(dungeon.DisplayName) ? dungeon.name : $"{dungeon.DisplayName} ({dungeon.name})";
                if (GUILayout.Toggle(isSelected, label, EditorStyles.toolbarButton) && !isSelected) Select(dungeon);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        /// <summary>던전 정보를 그리고 지도 규칙이 바뀌면 다시 고른다. 지도 규칙이 있으면 생성 규칙·적·층 배율·템플릿 생성 설정을 이어 그린다.</summary>
        private void DrawSettings()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(SETTINGS_WIDTH));
            settingsScroll = EditorGUILayout.BeginScrollView(settingsScroll);
            DrawDungeon();
            if (selected == null)
            {
                EditorGUILayout.HelpBox("지도 규칙(Map Data)을 연결하면 아래 설정과 템플릿을 편집할 수 있습니다.", MessageType.Info);
                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
                return;
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("테마", EditorStyles.boldLabel);
            DrawProperties("theme");
            DrawThemeFields();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"지도 생성 규칙 ({selected.name})", EditorStyles.boldLabel);
            DrawProperties("floorCount", "columnCount", "pathCount", "weights", "fixedFloors");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("적", EditorStyles.boldLabel);
            DrawProperties("enemies", "boss");
            DrawEnemyDetails();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("보물 상자", EditorStyles.boldLabel);
            DrawProperties("treasureLoot", "treasureGold", "ambushChance");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("층 배율", EditorStyles.boldLabel);
            DrawProperties("floorScaling");
            DrawFloorScaling();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("템플릿 생성 설정", EditorStyles.boldLabel);
            DrawProperties("waveTiers", "area", "minSpacing");
            if (selected.WaveTiers.Count == 0) EditorGUILayout.HelpBox("층 구간을 채워야 템플릿을 만들 수 있습니다.", MessageType.Info);
            if (GUILayout.Button("템플릿 생성 (층 구간별, 기존 템플릿을 덮어씀)")) GenerateTemplates();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        /// <summary>던전 정보 필드를 그리고, 지도 규칙이 바뀌었으면 편집 대상을 바꾼다.</summary>
        private void DrawDungeon()
        {
            EditorGUILayout.LabelField("던전", EditorStyles.boldLabel);
            dungeonSerialized.Update();
            foreach (string propertyName in new[] { "id", "displayName", "icon", "mapPosition", "requiredDungeon", "mapData" })
            {
                EditorGUILayout.PropertyField(dungeonSerialized.FindProperty(propertyName), true);
            }
            if (dungeonSerialized.ApplyModifiedProperties() && selectedDungeon.MapData != selected) SelectMap(selectedDungeon.MapData);
        }

        /// <summary>적 목록과 보스의 적 데이터를 접었다 펴서 바로 고치게 그린다.</summary>
        private void DrawEnemyDetails()
        {
            List<EnemyData> shown = new List<EnemyData>();
            foreach (EnemyData enemy in selected.Enemies)
            {
                if (enemy != null && !shown.Contains(enemy)) shown.Add(enemy);
            }
            if (selected.Boss != null && !shown.Contains(selected.Boss)) shown.Add(selected.Boss);
            if (shown.Count == 0) return;
            EditorGUILayout.LabelField("적 데이터 (다른 지도와 함께 쓰는 에셋)", EditorStyles.miniLabel);
            foreach (EnemyData enemy in shown)
            {
                bool expanded = expandedEnemies.Contains(enemy);
                string title = $"{(enemy == selected.Boss ? "[보스] " : "")}{enemy.DisplayName} ({enemy.Id})  체력 {enemy.BaseHp:0.#}";
                bool next = EditorGUILayout.Foldout(expanded, title, true);
                if (next && !expanded) expandedEnemies.Add(enemy);
                else if (!next && expanded) expandedEnemies.Remove(enemy);
                if (!next) continue;
                EditorGUI.indentLevel++;
                DrawAssetFields(enemy);
                EditorGUI.indentLevel--;
            }
        }

        /// <summary>고른 층 배율 표의 줄을 바로 고치게 그리고, 지도 층마다 실제로 쓰이는 배율 표를 보인다.</summary>
        private void DrawFloorScaling()
        {
            FloorScalingData scaling = serialized.FindProperty("floorScaling").objectReferenceValue as FloorScalingData;
            if (scaling == null)
            {
                EditorGUILayout.HelpBox("층 배율 표가 없어 모든 층이 배율 ×1입니다.", MessageType.Info);
                return;
            }
            EditorGUI.indentLevel++;
            DrawAssetFields(scaling);
            EditorGUI.indentLevel--;
            showFloorTable = EditorGUILayout.Foldout(showFloorTable, $"층별 적용 배율 ({selected.FloorCount}층)", true);
            if (showFloorTable) DrawFloorTable(scaling);
        }

        /// <summary>지도 층마다 체력·정수·공격력 배율과 일반 적 체력 범위(배율 적용)를 표로 그린다.</summary>
        /// <param name="scaling">층 배율 표</param>
        private void DrawFloorTable(FloorScalingData scaling)
        {
            double minHp = double.MaxValue;
            double maxHp = 0d;
            foreach (EnemyData enemy in selected.Enemies)
            {
                if (enemy == null) continue;
                minHp = System.Math.Min(minHp, enemy.BaseHp);
                maxHp = System.Math.Max(maxHp, enemy.BaseHp);
            }
            DrawTableRow(EditorStyles.miniBoldLabel, "층", "체력 ×", "정수 ×", "공격력 ×", "일반 적 체력");
            for (int floor = 0; floor < selected.FloorCount; floor++)
            {
                FloorScale scale = scaling.Get(floor);
                string floorLabel = floor == selected.FloorCount - 1 ? $"{floor} 보스" : floor.ToString();
                if (floor >= scaling.Floors.Count) floorLabel += " *";
                string hp = maxHp > 0d ? $"{minHp * scale.Hp:0.#} ~ {maxHp * scale.Hp:0.#}" : "-";
                DrawTableRow(EditorStyles.miniLabel, floorLabel, $"{scale.Hp:0.00}", $"{scale.Essence:0.00}", $"{scale.Attack:0.00}", hp);
            }
            if (scaling.Floors.Count < selected.FloorCount) EditorGUILayout.LabelField("* 표보다 깊은 층이라 마지막 줄을 씀", EditorStyles.miniLabel);
        }

        /// <summary>층 칸 하나와 나머지 칸을 같은 너비로 나눠 표 한 줄을 그린다.</summary>
        /// <param name="style">글자 모양</param>
        /// <param name="floor">층 칸 글자</param>
        /// <param name="cells">나머지 칸 글자</param>
        private void DrawTableRow(GUIStyle style, string floor, params string[] cells)
        {
            Rect line = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight - 2f);
            GUI.Label(new Rect(line.x, line.y, TABLE_FLOOR_WIDTH, line.height), floor, style);
            float cellWidth = (line.width - TABLE_FLOOR_WIDTH) / cells.Length;
            for (int i = 0; i < cells.Length; i++) GUI.Label(new Rect(line.x + TABLE_FLOOR_WIDTH + cellWidth * i, line.y, cellWidth, line.height), cells[i], style);
        }

        /// <summary>테마가 없으면 이 지도용 테마를 만드는 버튼을, 있으면 펼쳐 고치는 칸을 그린다. 고치면 미리보기를 다시 짓는다.</summary>
        private void DrawThemeFields()
        {
            if (selected.Theme == null)
            {
                EditorGUILayout.HelpBox("테마가 없으면 전투에 들어가도 방을 짓지 않습니다.", MessageType.Warning);
                if (GUILayout.Button("이 지도용 테마 새로 만들기")) CreateTheme();
                return;
            }
            showThemeFields = EditorGUILayout.Foldout(showThemeFields, $"테마 데이터 ({selected.Theme.name})", true);
            if (!showThemeFields) return;
            EditorGUI.indentLevel++;
            if (DrawAssetFields(selected.Theme)) themePreview.Rebuild(selected.Theme, THEME_PREVIEW_ROOMS);
            EditorGUI.indentLevel--;
        }

        /// <summary>지도 이름으로 테마 에셋을 만들어(다른 테마가 있으면 그 값을 복사해 시작) 이 지도에 연결한다.</summary>
        private void CreateTheme()
        {
            string path = AssetDatabase.GenerateUniqueAssetPath($"{MAP_FOLDER}/{selected.name.Replace("_MapGen", string.Empty)}_Theme.asset");
            string[] existing = AssetDatabase.FindAssets("t:" + nameof(MapThemeData), new[] { MAP_FOLDER });
            if (existing.Length > 0) AssetDatabase.CopyAsset(AssetDatabase.GUIDToAssetPath(existing[0]), path);
            else AssetDatabase.CreateAsset(CreateInstance<MapThemeData>(), path);
            serialized.FindProperty("theme").objectReferenceValue = AssetDatabase.LoadAssetAtPath<MapThemeData>(path);
            serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            showThemeFields = true;
        }

        /// <summary>참조 에셋의 보이는 필드를 모두 그리고 고친 값을 그 에셋에 반영한다.</summary>
        /// <param name="asset">그릴 에셋</param>
        /// <returns>값이 바뀌었는지</returns>
        private bool DrawAssetFields(Object asset)
        {
            if (!assetSerialized.TryGetValue(asset, out SerializedObject assetObject) || assetObject.targetObject == null)
            {
                assetObject = new SerializedObject(asset);
                assetSerialized[asset] = assetObject;
            }
            assetObject.Update();
            SerializedProperty property = assetObject.GetIterator();
            for (bool enterChildren = true; property.NextVisible(enterChildren); enterChildren = false)
            {
                if (property.propertyPath != "m_Script") EditorGUILayout.PropertyField(property, true);
            }
            return assetObject.ApplyModifiedProperties();
        }

        /// <summary>지도의 테마로 지은 방을 길 위 1인칭 시점으로 그린다. 테마가 바뀌면 다시 짓고, 버튼으로 고친 값을 반영한다.</summary>
        private void DrawThemePreview()
        {
            EditorGUILayout.LabelField("테마 미리보기", EditorStyles.boldLabel);
            if (selected.Theme == null)
            {
                EditorGUILayout.HelpBox("테마를 연결하면 방 모습을 볼 수 있습니다.", MessageType.Info);
                return;
            }
            if (themePreview.Theme != selected.Theme) themePreview.Rebuild(selected.Theme, THEME_PREVIEW_ROOMS);
            EditorGUILayout.BeginHorizontal();
            viewDistance = EditorGUILayout.Slider("시점 위치 (m)", viewDistance, 0f, Mathf.Max(0f, themePreview.Length - 1f));
            if (GUILayout.Button("다시 짓기", GUILayout.Width(80f))) themePreview.Rebuild(selected.Theme, THEME_PREVIEW_ROOMS);
            EditorGUILayout.EndHorizontal();
            themePreview.Draw(GUILayoutUtility.GetRect(10f, PREVIEW_HEIGHT, GUILayout.ExpandWidth(true)), viewDistance);
            EditorGUILayout.Space();
        }

        /// <summary>템플릿 고르기, 위에서 본 배치 그림, 색 범례, 고른 템플릿의 자리 편집을 그린다.</summary>
        private void DrawTemplates()
        {
            EditorGUILayout.BeginVertical();
            SerializedProperty templates = serialized.FindProperty("templates");
            EditorGUILayout.LabelField($"템플릿 ({templates.arraySize}개)", EditorStyles.boldLabel);
            if (templates.arraySize == 0)
            {
                EditorGUILayout.HelpBox("템플릿이 없습니다. 왼쪽에서 생성하세요.", MessageType.Info);
                EditorGUILayout.EndVertical();
                return;
            }
            templateIndex = Mathf.Clamp(templateIndex, 0, templates.arraySize - 1);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("◀", GUILayout.Width(30f))) templateIndex = Mathf.Max(0, templateIndex - 1);
            templateIndex = EditorGUILayout.IntSlider(templateIndex, 0, templates.arraySize - 1);
            if (GUILayout.Button("▶", GUILayout.Width(30f))) templateIndex = Mathf.Min(templates.arraySize - 1, templateIndex + 1);
            EditorGUILayout.EndHorizontal();
            EnemyTemplate template = selected.Templates[templateIndex];
            DrawPreview(GUILayoutUtility.GetRect(10f, PREVIEW_HEIGHT, GUILayout.ExpandWidth(true)), template);
            DrawLegend(template);
            templateScroll = EditorGUILayout.BeginScrollView(templateScroll);
            EditorGUILayout.PropertyField(templates.GetArrayElementAtIndex(templateIndex).FindPropertyRelative("slots"), new GUIContent($"템플릿 {templateIndex} · 층 {template.MinFloor + 1}~{template.MaxFloor + 1} 자리 ({template.Slots.Count}마리)"), true);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        /// <summary>배치 범위를 위에서 본 그림으로 그린다: 아래쪽이 플레이어 쪽, 적은 종류별 색 점과 목록 번호.</summary>
        /// <param name="rect">그릴 영역</param>
        /// <param name="template">그릴 템플릿</param>
        private void DrawPreview(Rect rect, EnemyTemplate template)
        {
            EditorGUI.DrawRect(rect, new Color(0.12f, 0.16f, 0.12f));
            Vector2 area = selected.Area;
            float width = area.x + PREVIEW_MARGIN * 2f;
            float depth = area.y + PREVIEW_MARGIN * 2f;
            float scale = Mathf.Min(rect.width / width, rect.height / depth);
            Vector2 origin = new Vector2(rect.center.x, rect.center.y + depth * scale * 0.5f - PREVIEW_MARGIN * scale);   // 스포너 위치 (z = 0)
            Rect areaRect = new Rect(origin.x - area.x * 0.5f * scale, origin.y - area.y * scale, area.x * scale, area.y * scale);
            EditorGUI.DrawRect(areaRect, new Color(0.2f, 0.28f, 0.2f));
            EditorGUI.DrawRect(new Rect(rect.x, origin.y, rect.width, 1f), new Color(1f, 1f, 1f, 0.3f));
            GUI.Label(new Rect(rect.x + 4f, origin.y + 2f, rect.width, 18f), "▼ 플레이어 쪽 (스포너 기준 z = 0)", EditorStyles.miniLabel);
            for (int i = 0; i < template.Slots.Count; i++)
            {
                EnemyTemplate.Slot slot = template.Slots[i];
                Vector2 point = origin + new Vector2(slot.Position.x, -slot.Position.z) * scale;
                Rect dot = new Rect(point.x - DOT_SIZE * 0.5f, point.y - DOT_SIZE * 0.5f, DOT_SIZE, DOT_SIZE);
                EditorGUI.DrawRect(dot, GetEnemyColor(slot.EnemyId));
                GUI.Label(new Rect(dot.xMax + 2f, dot.y, 40f, DOT_SIZE), i.ToString(), EditorStyles.whiteMiniLabel);
            }
        }

        /// <summary>템플릿에 나온 적 종류별 색과 마리 수를 그린다. 적 목록에 없는 id는 빨간 경고로 보인다.</summary>
        /// <param name="template">그릴 템플릿</param>
        private void DrawLegend(EnemyTemplate template)
        {
            Dictionary<string, int> counts = new Dictionary<string, int>();
            foreach (EnemyTemplate.Slot slot in template.Slots)
            {
                counts.TryGetValue(slot.EnemyId, out int count);
                counts[slot.EnemyId] = count + 1;
            }
            foreach (KeyValuePair<string, int> pair in counts)
            {
                EnemyData enemy = selected.FindEnemy(pair.Key);
                Rect line = EditorGUILayout.GetControlRect();
                EditorGUI.DrawRect(new Rect(line.x, line.y + 3f, 10f, 10f), GetEnemyColor(pair.Key));
                string label = enemy != null ? $"{enemy.DisplayName} × {pair.Value}  (체력 {enemy.BaseHp:N0})" : $"[적 목록에 없음] {pair.Key} × {pair.Value}";
                EditorGUI.LabelField(new Rect(line.x + 16f, line.y, line.width - 16f, line.height), label);
            }
        }

        /// <summary>적 목록 순서로 색을 정한다. 목록에 없으면 빨강.</summary>
        /// <param name="enemyId">적 id</param>
        /// <returns>점 색</returns>
        private Color GetEnemyColor(string enemyId)
        {
            IReadOnlyList<EnemyData> enemies = selected.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] != null && enemies[i].Id == enemyId) return Color.HSVToRGB((float)i / enemies.Count, 0.6f, 0.95f);
            }
            return Color.red;
        }

        /// <summary>이름으로 찾은 필드를 차례로 그린다.</summary>
        /// <param name="names">필드 이름들</param>
        private void DrawProperties(params string[] names)
        {
            foreach (string propertyName in names) EditorGUILayout.PropertyField(serialized.FindProperty(propertyName), true);
        }

        /// <summary>바뀐 설정을 먼저 반영하고 템플릿을 새로 만들어 저장한다.</summary>
        private void GenerateTemplates()
        {
            serialized.ApplyModifiedProperties();
            Undo.RecordObject(selected, "Generate Enemy Templates");
            selected.SetTemplates(EnemyTemplateGenerator.Generate(selected, new System.Random()));
            EditorUtility.SetDirty(selected);
            AssetDatabase.SaveAssetIfDirty(selected);
            serialized.Update();
            templateIndex = 0;
        }

        /// <summary>던전을 고르고 편집용 직렬화 객체를 만든 뒤 그 던전의 지도 규칙을 고른다.</summary>
        /// <param name="dungeon">고를 던전</param>
        private void Select(DungeonData dungeon)
        {
            selectedDungeon = dungeon;
            dungeonSerialized = new SerializedObject(dungeon);
            SelectMap(dungeon.MapData);
        }

        /// <summary>지도 규칙을 편집 대상으로 정하고 편집용 직렬화 객체를 만든다 (없으면 비운다).</summary>
        /// <param name="map">고를 지도 규칙, 없으면 null</param>
        private void SelectMap(MapGenerationData map)
        {
            selected = map;
            serialized = map != null ? new SerializedObject(map) : null;
            assetSerialized.Clear();
            expandedEnemies.Clear();
            templateIndex = 0;
            GUI.FocusControl(null);
        }

        /// <summary>지도 폴더의 던전을 다시 읽고, 고른 던전이 사라졌으면 선택을 풀며 지도 규칙 연결이 바뀌었으면 다시 고른다.</summary>
        private void RefreshDungeons()
        {
            dungeons.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(DungeonData), new[] { MAP_FOLDER }))
            {
                dungeons.Add(AssetDatabase.LoadAssetAtPath<DungeonData>(AssetDatabase.GUIDToAssetPath(guid)));
            }
            if (selectedDungeon != null && !dungeons.Contains(selectedDungeon)) selectedDungeon = null;
            if (selectedDungeon == null)
            {
                if (dungeons.Count > 0) Select(dungeons[0]);
                else SelectMap(null);
                return;
            }
            if (selectedDungeon.MapData != selected) SelectMap(selectedDungeon.MapData);
        }
    }
}
