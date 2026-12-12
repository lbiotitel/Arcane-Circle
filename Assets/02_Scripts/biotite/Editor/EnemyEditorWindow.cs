using System.Collections.Generic;
using EditorTools;
using Enemies;
using Items;
using UnityEditor;
using UnityEngine;

namespace EnemyEditor
{
    // 적 데이터의 스탯·평타·스킬과 부산물 드롭 테이블을 편집하고, 아이콘 시트에서 전리품을 만드는 창
    public class EnemyEditorWindow : EditorWindow
    {
        private const string ENEMY_FOLDER = "Assets/05_ScriptableObjects/Enemies";
        private const string LOOT_FOLDER = "Assets/05_ScriptableObjects/Loot";
        private const string ICON_SHEET = "Assets/06_Art/Sprites/PixelIcons16.png";
        private const float LIST_WIDTH = 220f;
        private const float LOOT_WIDTH = 360f;
        private const float PREVIEW_SIZE = 160f;
        private const float ROW_ICON_SIZE = 32f;
        private const float GRID_CELL = 20f;
        private const int GRID_COLUMNS = 16;

        private readonly List<EnemyData> enemies = new List<EnemyData>();
        private EnemyData selected;
        private SerializedObject serialized;
        private readonly AssetNameField enemyNameField = new AssetNameField();
        private Vector2 listScroll;
        private Vector2 detailScroll;

        private int selectedRow = -1;   // 드롭 테이블에서 고른 줄, 아이콘 지정과 전리품 편집 대상
        private Editor lootEditor;
        private readonly AssetNameField lootNameField = new AssetNameField();
        private Vector2 lootScroll;

        private readonly List<Sprite> icons = new List<Sprite>();   // 아이콘 시트의 칸, 이름 번호 순
        private Vector2 gridScroll;

        /// <summary>적 에디터 창을 연다.</summary>
        [MenuItem("Tools/Arcane Circle/Enemy Editor")]
        private static void Open()
        {
            GetWindow<EnemyEditorWindow>("Enemy Editor");
        }

        /// <summary>적 목록과 아이콘 시트를 읽는다.</summary>
        private void OnEnable()
        {
            RefreshEnemies();
            LoadIcons();
        }

        /// <summary>전리품 인스펙터 에디터를 정리한다.</summary>
        private void OnDisable()
        {
            if (lootEditor != null) DestroyImmediate(lootEditor);
        }

        /// <summary>프로젝트 에셋이 바뀌면 적 목록을 다시 읽는다.</summary>
        private void OnProjectChange()
        {
            RefreshEnemies();
            Repaint();
        }

        /// <summary>Idle 미리보기가 움직이도록 주기적으로 다시 그린다.</summary>
        private void OnInspectorUpdate()
        {
            if (selected != null && selected.Animator != null) Repaint();
        }

        /// <summary>목록, 적 상세, 드롭 테이블을 가로로 나란히 그린다.</summary>
        private void OnGUI()
        {
            EditorGUILayout.BeginHorizontal();
            DrawList();
            if (selected == null)
            {
                EditorGUILayout.HelpBox("왼쪽에서 적을 고르거나 새로 만드세요.", MessageType.Info);
            }
            else
            {
                serialized.Update();
                DrawDetail();
                DrawLoot();
                serialized.ApplyModifiedProperties();
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>새로 만들기·삭제 버튼과 적 데이터 목록을 그린다.</summary>
        private void DrawList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(LIST_WIDTH));
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("새 적")) CreateEnemy();
            using (new EditorGUI.DisabledScope(selected == null))
            {
                if (GUILayout.Button("삭제", GUILayout.Width(50f)))
                {
                    DeleteSelected();
                    GUIUtility.ExitGUI();   // 지운 에셋을 이번 GUI 패스에서 더 그리지 않게
                }
            }
            EditorGUILayout.EndHorizontal();
            listScroll = EditorGUILayout.BeginScrollView(listScroll, EditorStyles.helpBox);
            foreach (EnemyData enemy in enemies)
            {
                if (enemy == null) continue;
                bool isSelected = enemy == selected;
                string label = $"{enemy.name}  ({enemy.LootTable.Drops.Count}종 드롭)";
                if (GUILayout.Toggle(isSelected, label, EditorStyles.toolbarButton) && !isSelected) Select(enemy);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        /// <summary>Idle 미리보기, 이름, 기본 정보·스탯·평타·스킬·정수를 그린다.</summary>
        private void DrawDetail()
        {
            EditorGUILayout.BeginVertical();
            enemyNameField.Draw(selected);
            Rect previewRect = GUILayoutUtility.GetRect(PREVIEW_SIZE, PREVIEW_SIZE, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(previewRect, new Color(0.15f, 0.15f, 0.15f));
            if (selected.Animator != null) EnemyDataEditor.DrawAnimated(previewRect, selected.Animator);
            else GUI.Label(previewRect, "애니메이터를 넣으면 Idle이 보입니다.", EditorStyles.centeredGreyMiniLabel);
            detailScroll = EditorGUILayout.BeginScrollView(detailScroll);
            EditorGUILayout.LabelField("기본 정보", EditorStyles.boldLabel);
            DrawProperties("id", "displayName", "animator");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("스탯", EditorStyles.boldLabel);
            DrawProperties("statBlock");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("공격", EditorStyles.boldLabel);
            DrawProperties("basicAttack", "skills");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("정수", EditorStyles.boldLabel);
            DrawProperties("essenceMultiplier");
            EditorGUILayout.LabelField("처치당 기본 정수", NumberFormatter.ToKorean(selected.EssenceReward));
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("Project에서 보기")) EditorGUIUtility.PingObject(selected);
            EditorGUILayout.EndVertical();
        }

        /// <summary>드롭 테이블, 기대값, 고른 전리품 편집칸, 아이콘 격자를 그린다.</summary>
        private void DrawLoot()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(LOOT_WIDTH));
            lootScroll = EditorGUILayout.BeginScrollView(lootScroll);
            EditorGUILayout.LabelField("부산물 드롭 테이블", EditorStyles.boldLabel);
            SerializedProperty drops = serialized.FindProperty("lootTable.drops");
            for (int i = 0; i < drops.arraySize; i++)
            {
                if (!DrawDropRow(drops, i)) break;
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ 줄 추가")) AddRow(drops, null);
            if (GUILayout.Button("+ 새 전리품")) AddRow(drops, CreateLoot());
            EditorGUILayout.EndHorizontal();
            DrawExpectation(drops);
            EditorGUILayout.Space();
            DrawSelectedLoot(drops);
            EditorGUILayout.EndScrollView();
            DrawIconGrid(GetSelectedLoot(drops));
            EditorGUILayout.EndVertical();
        }

        /// <summary>드롭 테이블 한 줄(아이콘, 전리품, 확률, 개수, 삭제)을 그린다.</summary>
        /// <param name="drops">드롭 목록 속성</param>
        /// <param name="index">그릴 줄 번호</param>
        /// <returns>계속 그려도 되는지 (줄을 지웠으면 false)</returns>
        private bool DrawDropRow(SerializedProperty drops, int index)
        {
            SerializedProperty row = drops.GetArrayElementAtIndex(index);
            SerializedProperty lootProperty = row.FindPropertyRelative("loot");
            SerializedProperty chance = row.FindPropertyRelative("chance");
            SerializedProperty countRange = row.FindPropertyRelative("countRange");
            LootData loot = lootProperty.objectReferenceValue as LootData;
            Color background = GUI.backgroundColor;
            if (index == selectedRow) GUI.backgroundColor = new Color(0.5f, 0.8f, 1f);
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            GUI.backgroundColor = background;
            Rect iconRect = GUILayoutUtility.GetRect(ROW_ICON_SIZE, ROW_ICON_SIZE, GUILayout.Width(ROW_ICON_SIZE), GUILayout.Height(ROW_ICON_SIZE));
            EditorGUI.DrawRect(iconRect, new Color(0.15f, 0.15f, 0.15f));
            if (loot != null) EnemyDataEditor.DrawSprite(iconRect, loot.Icon);
            if (GUI.Button(iconRect, GUIContent.none, GUIStyle.none)) SelectRow(index);
            EditorGUILayout.BeginVertical();
            EditorGUILayout.PropertyField(lootProperty, GUIContent.none);
            EditorGUILayout.BeginHorizontal();
            chance.floatValue = EditorGUILayout.Slider(chance.floatValue * 100f, 0f, 100f) / 100f;
            EditorGUILayout.LabelField("%", GUILayout.Width(14f));
            Vector2Int range = countRange.vector2IntValue;
            int min = Mathf.Max(0, EditorGUILayout.IntField(range.x, GUILayout.Width(28f)));
            EditorGUILayout.LabelField("~", GUILayout.Width(12f));
            int max = Mathf.Max(min, EditorGUILayout.IntField(range.y, GUILayout.Width(28f)));
            countRange.vector2IntValue = new Vector2Int(min, max);
            EditorGUILayout.LabelField("개", GUILayout.Width(14f));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            bool removed = GUILayout.Button("X", GUILayout.Width(22f), GUILayout.Height(ROW_ICON_SIZE));
            EditorGUILayout.EndHorizontal();
            if (!removed) return true;
            drops.DeleteArrayElementAtIndex(index);
            if (selectedRow >= drops.arraySize) SelectRow(drops.arraySize - 1);
            return false;
        }

        /// <summary>처치 1회당 기대 개수와 기대 판매가를 보인다.</summary>
        /// <param name="drops">드롭 목록 속성</param>
        private void DrawExpectation(SerializedProperty drops)
        {
            float count = 0f;
            float price = 0f;
            for (int i = 0; i < drops.arraySize; i++)
            {
                SerializedProperty row = drops.GetArrayElementAtIndex(i);
                LootData loot = row.FindPropertyRelative("loot").objectReferenceValue as LootData;
                if (loot == null) continue;
                Vector2Int range = row.FindPropertyRelative("countRange").vector2IntValue;
                float expected = row.FindPropertyRelative("chance").floatValue * (range.x + range.y) * 0.5f;
                count += expected;
                price += expected * loot.Price;
            }
            EditorGUILayout.LabelField($"처치당 기대: {count:0.##}개, {price:0.#}G", EditorStyles.miniBoldLabel);
        }

        /// <summary>고른 줄의 전리품 이름과 속성을 바로 고치게 그린다.</summary>
        /// <param name="drops">드롭 목록 속성</param>
        private void DrawSelectedLoot(SerializedProperty drops)
        {
            LootData loot = GetSelectedLoot(drops);
            if (loot == null)
            {
                EditorGUILayout.HelpBox("줄의 아이콘을 클릭하면 그 전리품을 고치고, 아래 격자에서 아이콘을 지정할 수 있습니다.", MessageType.Info);
                return;
            }
            EditorGUILayout.LabelField($"전리품: {loot.DisplayName}", EditorStyles.boldLabel);
            lootNameField.Draw(loot);
            Editor.CreateCachedEditor(loot, null, ref lootEditor);
            lootEditor.OnInspectorGUI();
        }

        /// <summary>아이콘 시트를 격자로 그리고, 클릭한 칸을 고른 전리품의 아이콘으로 지정한다.</summary>
        /// <param name="loot">아이콘을 받을 전리품, 없으면 보기만 한다</param>
        private void DrawIconGrid(LootData loot)
        {
            EditorGUILayout.LabelField(loot != null ? $"아이콘 클릭 → {loot.DisplayName}에 지정" : "아이콘 시트 (줄을 고르면 지정 가능)", EditorStyles.miniBoldLabel);
            int rows = Mathf.CeilToInt(icons.Count / (float)GRID_COLUMNS);
            gridScroll = EditorGUILayout.BeginScrollView(gridScroll, GUILayout.Height(240f));
            Rect grid = GUILayoutUtility.GetRect(GRID_COLUMNS * GRID_CELL, rows * GRID_CELL, GUILayout.ExpandWidth(false));
            for (int i = 0; i < icons.Count; i++)
            {
                Rect cell = new Rect(grid.x + i % GRID_COLUMNS * GRID_CELL, grid.y + i / GRID_COLUMNS * GRID_CELL, GRID_CELL, GRID_CELL);
                if (loot != null && icons[i] == loot.Icon) EditorGUI.DrawRect(cell, new Color(1f, 0.8f, 0.2f, 0.6f));
                EnemyDataEditor.DrawSprite(new Rect(cell.x + 2f, cell.y + 2f, GRID_CELL - 4f, GRID_CELL - 4f), icons[i]);
                if (loot != null && GUI.Button(cell, new GUIContent(string.Empty, icons[i].name), GUIStyle.none)) AssignIcon(loot, icons[i]);
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>속성 이름들을 차례로 그린다.</summary>
        /// <param name="names">그릴 직렬화 필드 이름</param>
        private void DrawProperties(params string[] names)
        {
            foreach (string name in names)
            {
                SerializedProperty property = serialized.FindProperty(name);
                if (property != null) EditorGUILayout.PropertyField(property, true);
            }
        }

        /// <summary>드롭 테이블 끝에 줄을 더하고 그 줄을 고른다.</summary>
        /// <param name="drops">드롭 목록 속성</param>
        /// <param name="loot">줄에 넣을 전리품, null이면 빈 줄</param>
        private void AddRow(SerializedProperty drops, LootData loot)
        {
            int index = drops.arraySize;
            drops.InsertArrayElementAtIndex(index);
            SerializedProperty row = drops.GetArrayElementAtIndex(index);
            row.FindPropertyRelative("loot").objectReferenceValue = loot;
            row.FindPropertyRelative("chance").floatValue = 0.3f;
            row.FindPropertyRelative("countRange").vector2IntValue = new Vector2Int(1, 1);
            SelectRow(index);
        }

        /// <summary>고른 줄의 전리품을 돌려준다.</summary>
        /// <param name="drops">드롭 목록 속성</param>
        /// <returns>전리품, 고른 줄이 없거나 비었으면 null</returns>
        private LootData GetSelectedLoot(SerializedProperty drops)
        {
            if (selectedRow < 0 || selectedRow >= drops.arraySize) return null;
            return drops.GetArrayElementAtIndex(selectedRow).FindPropertyRelative("loot").objectReferenceValue as LootData;
        }

        /// <summary>전리품의 아이콘을 바꾼다 (실행 취소 가능).</summary>
        /// <param name="loot">바꿀 전리품</param>
        /// <param name="icon">새 아이콘</param>
        private void AssignIcon(LootData loot, Sprite icon)
        {
            SerializedObject lootSerialized = new SerializedObject(loot);
            lootSerialized.FindProperty("icon").objectReferenceValue = icon;
            lootSerialized.ApplyModifiedProperties();
        }

        /// <summary>아이콘 시트의 스프라이트를 이름 끝 번호 순으로 읽는다.</summary>
        private void LoadIcons()
        {
            icons.Clear();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ICON_SHEET))
            {
                if (asset is Sprite sprite) icons.Add(sprite);
            }
            icons.Sort((a, b) => IconNumber(a).CompareTo(IconNumber(b)));
        }

        /// <summary>스프라이트 이름 끝의 번호를 꺼낸다 (예: PixelIcons16_12 → 12).</summary>
        /// <param name="sprite">스프라이트</param>
        /// <returns>번호, 없으면 0</returns>
        private static int IconNumber(Sprite sprite)
        {
            int underscore = sprite.name.LastIndexOf('_');
            return int.TryParse(sprite.name.Substring(underscore + 1), out int number) ? number : 0;
        }

        /// <summary>폴더 안의 모든 EnemyData 에셋을 이름순으로 읽는다.</summary>
        private void RefreshEnemies()
        {
            enemies.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(EnemyData)))
            {
                EnemyData enemy = AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(guid));
                if (enemy != null) enemies.Add(enemy);
            }
            enemies.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        /// <summary>새 적 데이터 에셋을 적 폴더에 만들고 고른다.</summary>
        private void CreateEnemy()
        {
            string path = AssetDatabase.GenerateUniqueAssetPath($"{ENEMY_FOLDER}/NewEnemy.asset");
            EnemyData enemy = CreateInstance<EnemyData>();
            AssetDatabase.CreateAsset(enemy, path);
            AssetDatabase.SaveAssets();
            RefreshEnemies();
            Select(enemy);
        }

        /// <summary>새 전리품 에셋을 전리품 폴더에 만든다.</summary>
        /// <returns>만든 전리품</returns>
        private LootData CreateLoot()
        {
            if (!AssetDatabase.IsValidFolder(LOOT_FOLDER)) AssetDatabase.CreateFolder("Assets/05_ScriptableObjects", "Loot");
            string path = AssetDatabase.GenerateUniqueAssetPath($"{LOOT_FOLDER}/Loot_New.asset");
            LootData loot = CreateInstance<LootData>();
            AssetDatabase.CreateAsset(loot, path);
            AssetDatabase.SaveAssets();
            return loot;
        }

        /// <summary>확인을 받은 뒤 고른 적 에셋을 삭제한다.</summary>
        private void DeleteSelected()
        {
            string path = AssetDatabase.GetAssetPath(selected);
            if (!EditorUtility.DisplayDialog("적 삭제", $"{selected.name}을(를) 삭제할까요?\n{path}", "삭제", "취소")) return;
            Select(null);
            AssetDatabase.DeleteAsset(path);
            RefreshEnemies();
        }

        /// <summary>편집할 적을 바꾸고 드롭 줄 선택을 비운다.</summary>
        /// <param name="enemy">고를 적</param>
        private void Select(EnemyData enemy)
        {
            selected = enemy;
            serialized = enemy != null ? new SerializedObject(enemy) : null;
            detailScroll = Vector2.zero;
            SelectRow(-1);
        }

        /// <summary>드롭 테이블에서 고른 줄을 바꾼다.</summary>
        /// <param name="index">고를 줄 번호, 없으면 -1</param>
        private void SelectRow(int index)
        {
            selectedRow = index;
            GUI.FocusControl(null);
        }
    }
}
