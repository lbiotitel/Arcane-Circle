using System.Collections.Generic;
using Enemies;
using Maps;
using UnityEditor;
using UnityEngine;

namespace MapEditor
{
    // 지도 데이터를 골라 생성 규칙·적 목록·보스(적 데이터 포함)·층 배율을 편집하고, 적 배치 템플릿을 만들어 위에서 본 배치 그림으로 확인하는 창
    public class MapEditorWindow : EditorWindow
    {
        private const string MAP_FOLDER = "Assets/05_ScriptableObjects/Map";
        private const float LIST_WIDTH = 200f;
        private const float SETTINGS_WIDTH = 380f;
        private const float PREVIEW_HEIGHT = 260f;
        private const float PREVIEW_MARGIN = 1f;   // 배치 범위 둘레 여백 (m)
        private const float DOT_SIZE = 14f;        // 적 점 크기 (px)

        private const float TABLE_FLOOR_WIDTH = 70f;   // 층 배율 표의 층 칸 너비 (px)

        private readonly List<MapGenerationData> maps = new List<MapGenerationData>();
        private MapGenerationData selected;
        private SerializedObject serialized;
        private int templateIndex;

        private readonly Dictionary<Object, SerializedObject> assetSerialized = new Dictionary<Object, SerializedObject>();   // 펼쳐 고치는 참조 에셋(적, 층 배율 표)의 직렬화 객체
        private readonly HashSet<EnemyData> expandedEnemies = new HashSet<EnemyData>();
        private bool showFloorTable = true;
        private Vector2 listScroll;
        private Vector2 settingsScroll;
        private Vector2 templateScroll;

        /// <summary>지도 에디터 창을 연다.</summary>
        [MenuItem("Tools/Arcane Circle/Map Editor")]
        private static void Open()
        {
            GetWindow<MapEditorWindow>("Map Editor");
        }

        /// <summary>지도 데이터 목록을 읽는다.</summary>
        private void OnEnable()
        {
            RefreshMaps();
        }

        /// <summary>프로젝트 에셋이 바뀌면 목록을 다시 읽는다.</summary>
        private void OnProjectChange()
        {
            assetSerialized.Clear();
            RefreshMaps();
            Repaint();
        }

        /// <summary>목록, 설정, 템플릿을 가로로 나란히 그린다.</summary>
        private void OnGUI()
        {
            EditorGUILayout.BeginHorizontal();
            DrawList();
            if (selected == null) EditorGUILayout.HelpBox("왼쪽에서 지도 데이터를 고르세요.", MessageType.Info);
            else
            {
                serialized.Update();
                DrawSettings();
                DrawTemplates();
                serialized.ApplyModifiedProperties();
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>지도 데이터 에셋 목록을 그린다.</summary>
        private void DrawList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(LIST_WIDTH));
            EditorGUILayout.LabelField("지도 데이터", EditorStyles.boldLabel);
            listScroll = EditorGUILayout.BeginScrollView(listScroll, EditorStyles.helpBox);
            foreach (MapGenerationData map in maps)
            {
                if (map == null) continue;
                bool isSelected = map == selected;
                if (GUILayout.Toggle(isSelected, map.name, EditorStyles.toolbarButton) && !isSelected) Select(map);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        /// <summary>생성 규칙, 적 목록·보스와 적 상세, 층 배율, 템플릿 생성 설정과 생성 버튼을 그린다.</summary>
        private void DrawSettings()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(SETTINGS_WIDTH));
            settingsScroll = EditorGUILayout.BeginScrollView(settingsScroll);
            EditorGUILayout.LabelField("지도 생성 규칙", EditorStyles.boldLabel);
            DrawProperties("floorCount", "columnCount", "pathCount", "weights", "fixedFloors");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("적", EditorStyles.boldLabel);
            DrawProperties("enemies", "boss");
            DrawEnemyDetails();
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

        /// <summary>참조 에셋의 보이는 필드를 모두 그리고 고친 값을 그 에셋에 반영한다.</summary>
        /// <param name="asset">그릴 에셋</param>
        private void DrawAssetFields(Object asset)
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
            assetObject.ApplyModifiedProperties();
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

        /// <summary>지도 데이터를 고르고 편집용 직렬화 객체를 만든다.</summary>
        /// <param name="map">고를 지도 데이터</param>
        private void Select(MapGenerationData map)
        {
            selected = map;
            serialized = new SerializedObject(map);
            assetSerialized.Clear();
            expandedEnemies.Clear();
            templateIndex = 0;
            GUI.FocusControl(null);
        }

        /// <summary>지도 폴더의 지도 데이터를 다시 읽고, 고른 에셋이 사라졌으면 선택을 푼다.</summary>
        private void RefreshMaps()
        {
            maps.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(MapGenerationData), new[] { MAP_FOLDER }))
            {
                maps.Add(AssetDatabase.LoadAssetAtPath<MapGenerationData>(AssetDatabase.GUIDToAssetPath(guid)));
            }
            if (selected != null && !maps.Contains(selected)) selected = null;
            if (selected == null && maps.Count > 0) Select(maps[0]);
        }
    }
}
