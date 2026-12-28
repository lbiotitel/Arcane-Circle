using System.Collections.Generic;
using EditorTools;
using RunSystem;
using UnityEditor;
using UnityEngine;

namespace RunEditor
{
    // 러너 맵 규칙(만남 간격·대결·적 예산·보상·지역)과 맵 테마(바닥·길·소품·안개)를 탭으로 나눠 만들고 고치며 미리 본다
    public class RunEditorWindow : EditorWindow
    {
        private const string MAP_FOLDER = "Assets/05_ScriptableObjects/Run";
        private const string THEME_FOLDER = "Assets/05_ScriptableObjects/Run/Themes";
        private const float THEME_PREVIEW_HEIGHT = 180f;
        private const float THUMB_SIZE = 32f;
        private static readonly string[] tabNames = { "맵 규칙", "맵 테마" };
        private const float LIST_WIDTH = 200f;
        private const int PREVIEW_ROUNDS = RunRecord.MAX_HEARTS + RunRecord.GOAL_TROPHIES - 1;   // 미리보기 표의 판 수 (가장 긴 도전)
        private const float TABLE_DAY_WIDTH = 40f;

        private int tab;   // 0 = 맵 규칙, 1 = 맵 테마
        private Vector2 listScroll;
        private Vector2 detailScroll;
        private readonly AssetNameField nameField = new AssetNameField();

        private readonly List<RunMapData> maps = new List<RunMapData>();
        private RunMapData selected;
        private SerializedObject serialized;

        private readonly List<MapThemeData> themes = new List<MapThemeData>();
        private MapThemeData selectedTheme;
        private SerializedObject serializedTheme;
        private int previewSeed;   // 테마 배치 미리보기 난수 씨앗, "다시 뽑기"로 바꾼다

        private readonly Dictionary<string, float> fillRates = new Dictionary<string, float>();   // 곡선별 "판마다 ×" 입력값

        #region 창 열기

        /// <summary>Run Editor 창을 연다.</summary>
        [MenuItem("Tools/Arcane Circle/Run Editor")]
        private static void Open()
        {
            GetWindow<RunEditorWindow>("Run Editor");
        }

        /// <summary>맵·테마 에셋 목록을 읽는다.</summary>
        private void OnEnable()
        {
            RefreshAssets();
        }

        /// <summary>에셋이 바뀌면 목록을 다시 읽는다.</summary>
        private void OnProjectChange()
        {
            RefreshAssets();
            Repaint();
        }

        /// <summary>위 탭과, 고른 탭의 왼쪽 목록·오른쪽 편집 칸을 그린다.</summary>
        private void OnGUI()
        {
            tab = GUILayout.Toolbar(tab, tabNames);
            EditorGUILayout.BeginHorizontal();
            if (tab == 0)
            {
                RunMapData clicked = DrawList(maps, selected, "맵", m => m.name, () => CreateAsset(MAP_FOLDER, selected, "NewRunMap", Select), () => DeleteAsset(selected, () => Select(null)));
                if (clicked != null) Select(clicked);
                if (selected == null) EditorGUILayout.HelpBox("왼쪽에서 맵을 고르거나 새로 만드세요.", MessageType.Info);
                else DrawDetail();
            }
            else
            {
                MapThemeData clicked = DrawList(themes, selectedTheme, "테마", t => $"{t.name}  ({t.PropGroups.Count}묶음)", () => CreateAsset(THEME_FOLDER, selectedTheme, "NewMapTheme", SelectTheme), () => DeleteAsset(selectedTheme, () => SelectTheme(null)));
                if (clicked != null) SelectTheme(clicked);
                if (selectedTheme == null) EditorGUILayout.HelpBox("왼쪽에서 테마를 고르거나 새로 만드세요.", MessageType.Info);
                else DrawThemeDetail();
            }
            EditorGUILayout.EndHorizontal();
        }

        #endregion

        #region 목록과 테마

        /// <summary>새로 만들기(고른 게 있으면 복제)·삭제 버튼과 에셋 목록을 그린다.</summary>
        /// <param name="items">에셋 목록</param>
        /// <param name="current">고른 에셋</param>
        /// <param name="kind">버튼에 쓸 종류 이름</param>
        /// <param name="label">목록 줄 글자</param>
        /// <param name="create">만들기·복제 동작</param>
        /// <param name="delete">삭제 동작</param>
        /// <returns>이번에 새로 누른 에셋, 없으면 null</returns>
        private T DrawList<T>(List<T> items, T current, string kind, System.Func<T, string> label, System.Action create, System.Action delete) where T : Object
        {
            T clicked = null;
            EditorGUILayout.BeginVertical(GUILayout.Width(LIST_WIDTH));
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(current != null ? "복제" : $"새 {kind}")) create();
            using (new EditorGUI.DisabledScope(current == null))
            {
                if (GUILayout.Button("삭제", GUILayout.Width(50f)))
                {
                    delete();
                    GUIUtility.ExitGUI();   // 지운 에셋을 이번 GUI 패스에서 더 그리지 않게
                }
            }
            EditorGUILayout.EndHorizontal();
            listScroll = EditorGUILayout.BeginScrollView(listScroll, EditorStyles.helpBox);
            foreach (T item in items)
            {
                if (item == null) continue;
                bool isSelected = item == current;
                if (GUILayout.Toggle(isSelected, label(item), EditorStyles.toolbarButton) && !isSelected) clicked = item;
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            return clicked;
        }

        /// <summary>고른 테마의 이름·바닥·길·소품 묶음·안개와 위에서 본 배치 미리보기를 그린다.</summary>
        private void DrawThemeDetail()
        {
            EditorGUILayout.BeginVertical();
            nameField.Draw(selectedTheme);
            serializedTheme.Update();
            detailScroll = EditorGUILayout.BeginScrollView(detailScroll);

            EditorGUILayout.LabelField("배치 미리보기", EditorStyles.boldLabel);
            Rect previewRect = GUILayoutUtility.GetRect(100f, THEME_PREVIEW_HEIGHT, GUILayout.ExpandWidth(true));
            MapThemePreview.Draw(previewRect, selectedTheme, previewSeed);
            if (GUILayout.Button("다시 뽑기", GUILayout.Width(80f))) previewSeed++;
            DrawThemeLegend();
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("바닥", EditorStyles.boldLabel);
            DrawThemeProperties("groundMaterial");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("소품 묶음", EditorStyles.boldLabel);
            DrawThemeProperties("propGroups");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("자연벽", EditorStyles.boldLabel);
            DrawThemeProperties("wallModels");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("분위기", EditorStyles.boldLabel);
            DrawThemeProperties("fogColor");

            serializedTheme.ApplyModifiedProperties();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        /// <summary>소품 묶음마다 점 색·이름·개수와 모형 썸네일을 한 줄씩 그린다.</summary>
        private void DrawThemeLegend()
        {
            for (int g = 0; g < selectedTheme.PropGroups.Count; g++)
            {
                ThemePropGroup group = selectedTheme.PropGroups[g];
                EditorGUILayout.BeginHorizontal();
                Rect swatch = GUILayoutUtility.GetRect(12f, 12f, GUILayout.Width(12f));
                EditorGUI.DrawRect(new Rect(swatch.x, swatch.y + 3f, 10f, 10f), MapThemePreview.GroupColor(g));
                EditorGUILayout.LabelField($"{group.Name}  ×{group.CountPerChunk}", GUILayout.Width(120f));
                foreach (Mesh model in group.Models)
                {
                    Rect thumb = GUILayoutUtility.GetRect(THUMB_SIZE, THUMB_SIZE, GUILayout.Width(THUMB_SIZE));
                    if (model == null) continue;
                    Texture2D texture = AssetPreview.GetAssetPreview(model);
                    if (texture != null) GUI.DrawTexture(thumb, texture, ScaleMode.ScaleToFit);
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        /// <summary>테마의 이름의 필드들을 차례로 그린다.</summary>
        /// <param name="names">필드 이름들</param>
        private void DrawThemeProperties(params string[] names)
        {
            foreach (string name in names) EditorGUILayout.PropertyField(serializedTheme.FindProperty(name), true);
        }

        /// <summary>테마를 고르고 편집용 SerializedObject를 만든다.</summary>
        /// <param name="theme">고를 테마</param>
        private void SelectTheme(MapThemeData theme)
        {
            selectedTheme = theme;
            serializedTheme = theme != null ? new SerializedObject(theme) : null;
            GUI.FocusControl(null);
        }

        #endregion

        #region 지도 상세

        /// <summary>고른 맵의 이름·대결·적 예산·보상·미리보기·지역을 그린다.</summary>
        private void DrawDetail()
        {
            EditorGUILayout.BeginVertical();
            nameField.Draw(selected);
            serialized.Update();
            detailScroll = EditorGUILayout.BeginScrollView(detailScroll);

            EditorGUILayout.LabelField("대결", EditorStyles.boldLabel);
            DrawProperties("laneGap", "hpScale");
            DrawProperties("budgetRate");
            EditorGUILayout.HelpBox("적 예산은 플레이어가 그 판까지 받는 골드에 이 비율을 곱한 값입니다. Enemy Wagon Editor의 자동 채우기에만 씁니다. 실제 적은 저장된 배치에서 뽑습니다.", MessageType.None);
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("골드", EditorStyles.boldLabel);
            DrawCurve("goldByRound", "준비 때 주는 골드 (판)");
            DrawProperties("loseGold");
            EditorGUILayout.PropertyField(serialized.FindProperty("gradeOdds"), new GUIContent("상점 등급·할인 확률 (판)"), true);
            EditorGUILayout.Space();

            serialized.ApplyModifiedProperties();
            EditorGUILayout.LabelField("판별 미리보기", EditorStyles.boldLabel);
            DrawPreviewTable();
            EditorGUILayout.Space();

            serialized.Update();
            EditorGUILayout.LabelField("종족마다의 땅 (테마는 맵 테마 탭에서 만든다)", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serialized.FindProperty("regions"), true);
            serialized.ApplyModifiedProperties();

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        /// <summary>곡선 칸과, 판마다 같은 비율로 곱해지게 판마다 키를 채우는 버튼을 그린다.</summary>
        /// <param name="property">곡선 필드 이름</param>
        /// <param name="label">보여 줄 이름</param>
        private void DrawCurve(string property, string label)
        {
            SerializedProperty curveProperty = serialized.FindProperty(property);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(curveProperty, new GUIContent(label));
            if (!fillRates.TryGetValue(property, out float rate)) rate = 1.2f;
            fillRates[property] = EditorGUILayout.FloatField(rate, GUILayout.Width(45f));
            if (GUILayout.Button("판마다 ×", GUILayout.Width(65f))) curveProperty.animationCurveValue = GrowthCurve(curveProperty.animationCurveValue.Evaluate(1f), fillRates[property]);
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>1판 값에서 시작해 판마다 비율을 곱하는 곡선을 만든다.</summary>
        /// <param name="start">1판 값</param>
        /// <param name="rate">판마다 곱할 비율</param>
        /// <returns>만든 곡선</returns>
        private static AnimationCurve GrowthCurve(float start, float rate)
        {
            AnimationCurve curve = new AnimationCurve();
            for (int round = 1; round <= PREVIEW_ROUNDS; round++) curve.AddKey(round, start * Mathf.Pow(rate, round - 1));
            for (int i = 0; i < curve.length; i++) AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            for (int i = 0; i < curve.length; i++) AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            return curve;
        }

        /// <summary>판마다 적 예산·주는 골드를 표로 그린다.</summary>
        private void DrawPreviewTable()
        {
            GUIStyle style = EditorStyles.miniLabel;
            DrawTableRow(EditorStyles.miniBoldLabel, "판", "적 예산", "주는 골드");
            for (int round = 1; round <= PREVIEW_ROUNDS; round++)
            {
                DrawTableRow(style, round.ToString(), $"{selected.Budget(round):0}", $"{selected.Gold(round):0}");
            }
        }

        /// <summary>표 한 줄을 판 칸과 같은 폭의 칸들로 그린다.</summary>
        /// <param name="style">글자 모양</param>
        /// <param name="round">판 칸 글자</param>
        /// <param name="cells">나머지 칸 글자</param>
        private void DrawTableRow(GUIStyle style, string round, params string[] cells)
        {
            Rect line = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight - 2f);
            GUI.Label(new Rect(line.x, line.y, TABLE_DAY_WIDTH, line.height), round, style);
            float cellWidth = (line.width - TABLE_DAY_WIDTH) / cells.Length;
            for (int i = 0; i < cells.Length; i++) GUI.Label(new Rect(line.x + TABLE_DAY_WIDTH + cellWidth * i, line.y, cellWidth, line.height), cells[i], style);
        }

        /// <summary>이름의 필드들을 차례로 그린다.</summary>
        /// <param name="names">필드 이름들</param>
        private void DrawProperties(params string[] names)
        {
            foreach (string name in names) EditorGUILayout.PropertyField(serialized.FindProperty(name), true);
        }

        /// <summary>맵을 고르고 편집용 SerializedObject를 만든다.</summary>
        /// <param name="map">고를 맵</param>
        private void Select(RunMapData map)
        {
            selected = map;
            serialized = map != null ? new SerializedObject(map) : null;
            GUI.FocusControl(null);
        }

        #endregion

        #region 에셋

        /// <summary>프로젝트의 맵·테마 에셋을 이름 순으로 다시 모은다.</summary>
        private void RefreshAssets()
        {
            Collect(maps);
            Collect(themes);
        }

        /// <summary>한 종류의 에셋을 프로젝트에서 이름 순으로 모은다.</summary>
        /// <param name="list">채울 목록</param>
        private static void Collect<T>(List<T> list) where T : Object
        {
            list.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) list.Add(asset);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        /// <summary>고른 에셋이 있으면 복제하고 없으면 새로 폴더에 만든 뒤 고른다.</summary>
        /// <param name="folder">넣을 폴더</param>
        /// <param name="source">복제할 에셋, null이면 새로</param>
        /// <param name="newName">새로 만들 때 이름</param>
        /// <param name="select">만든 에셋을 고르는 동작</param>
        private void CreateAsset<T>(string folder, T source, string newName, System.Action<T> select) where T : ScriptableObject
        {
            EnsureFolder(folder);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{(source != null ? source.name : newName)}.asset");
            T asset = source != null ? Instantiate(source) : CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            RefreshAssets();
            select(asset);
        }

        /// <summary>확인을 받고 에셋을 지운다.</summary>
        /// <param name="asset">지울 에셋</param>
        /// <param name="clear">지운 뒤 고름을 푸는 동작</param>
        private void DeleteAsset(Object asset, System.Action clear)
        {
            if (!EditorUtility.DisplayDialog("삭제", $"{asset.name}을(를) 지울까요?", "삭제", "취소")) return;
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(asset));
            clear();
            RefreshAssets();
        }

        /// <summary>폴더가 없으면 위에서부터 차례로 만든다.</summary>
        /// <param name="folder">만들 폴더 경로</param>
        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }

        #endregion
    }
}
