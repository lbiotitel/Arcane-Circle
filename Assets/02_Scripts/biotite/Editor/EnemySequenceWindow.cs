using Enemies;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace EnemyEditor
{
    // EnemySequenceData의 단계 목록을 썸네일·수치 표로 한눈에 보고, 고른 단계를 편집·애니메이션 미리보기 하는 창
    public class EnemySequenceWindow : EditorWindow
    {
        private const float LIST_WIDTH = 560f;
        private const float PREVIEW_WIDTH = 320f;
        private const float ROW_HEIGHT = 44f;
        private const float THUMB_SIZE = 40f;

        private EnemySequenceData sequence;
        private SerializedObject serializedSequence;
        private ReorderableList list;
        private Vector2 listScroll;

        private Editor selectedEditor;   // 고른 단계의 EnemyDataEditor (미리보기 포함)
        private Vector2 inspectorScroll;

        /// <summary>단계 목록 창을 연다.</summary>
        [MenuItem("Tools/Arcane Circle/Enemy Sequence Editor")]
        private static void Open()
        {
            GetWindow<EnemySequenceWindow>("Enemy Sequence");
        }

        /// <summary>프로젝트의 첫 시퀀스를 자동으로 연다.</summary>
        private void OnEnable()
        {
            if (sequence == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:" + nameof(EnemySequenceData));
                if (guids.Length > 0)
                {
                    SetSequence(AssetDatabase.LoadAssetAtPath<EnemySequenceData>(AssetDatabase.GUIDToAssetPath(guids[0])));
                }
            }
            else
            {
                SetSequence(sequence);
            }
        }

        /// <summary>인스펙터 에디터를 정리한다.</summary>
        private void OnDisable()
        {
            DestroySelectedEditor();
        }

        /// <summary>시퀀스 선택 줄과 목록, 속성, 미리보기를 그린다.</summary>
        private void OnGUI()
        {
            DrawToolbar();
            if (serializedSequence == null)
            {
                EditorGUILayout.HelpBox("EnemySequenceData 에셋을 고르세요.", MessageType.Info);
                return;
            }
            serializedSequence.Update();
            EditorGUILayout.BeginHorizontal();
            DrawList();
            DrawInspector();
            DrawPreview();
            EditorGUILayout.EndHorizontal();
            serializedSequence.ApplyModifiedProperties();
        }

        /// <summary>편집할 시퀀스 에셋 필드를 그린다.</summary>
        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            EnemySequenceData picked = (EnemySequenceData)EditorGUILayout.ObjectField(sequence, typeof(EnemySequenceData), false, GUILayout.Width(300f));
            if (picked != sequence)
            {
                SetSequence(picked);
            }
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(sequence == null))
            {
                if (GUILayout.Button("Project에서 보기", EditorStyles.toolbarButton))
                {
                    EditorGUIUtility.PingObject(sequence);
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>단계 표를 그린다 (끌어서 순서 변경, +/-로 추가·삭제).</summary>
        private void DrawList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(LIST_WIDTH));
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            list.DoLayoutList();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        /// <summary>고른 단계의 데이터를 인스펙터로 그린다.</summary>
        private void DrawInspector()
        {
            EditorGUILayout.BeginVertical();
            EnemyData data = SelectedData();
            if (data == null)
            {
                EditorGUILayout.HelpBox("왼쪽에서 데이터가 들어 있는 단계를 고르세요.", MessageType.Info);
            }
            else
            {
                EditorGUILayout.LabelField($"{list.index}단계 · {data.name}", EditorStyles.boldLabel);
                inspectorScroll = EditorGUILayout.BeginScrollView(inspectorScroll);
                Editor.CreateCachedEditor(data, null, ref selectedEditor);
                selectedEditor.OnInspectorGUI();
                EditorGUILayout.EndScrollView();
            }
            EditorGUILayout.EndVertical();
        }

        /// <summary>고른 단계의 Idle 애니메이션을 그린다.</summary>
        private void DrawPreview()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(PREVIEW_WIDTH));
            Rect rect = GUILayoutUtility.GetRect(PREVIEW_WIDTH, PREVIEW_WIDTH, GUILayout.ExpandWidth(false));
            EnemyData data = SelectedData();
            if (data != null && data.Animator != null)
            {
                GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);
                EnemyDataEditor.DrawAnimated(rect, data.Animator);
            }
            else
            {
                GUI.Box(rect, "애니메이터를 넣으면 모습이 보입니다.", EditorStyles.helpBox);
            }
            EditorGUILayout.EndVertical();
        }

        /// <summary>썸네일·미리보기 애니메이션이 돌도록 계속 다시 그린다.</summary>
        private void Update()
        {
            if (serializedSequence != null) Repaint();
        }

        /// <summary>표의 한 줄: 순번, 썸네일, 데이터 필드, 체력·골드·정수.</summary>
        /// <param name="rect">줄 영역</param>
        /// <param name="index">단계 순번</param>
        /// <param name="isActive">선택된 줄인지</param>
        /// <param name="isFocused">포커스가 있는지</param>
        private void DrawRow(Rect rect, int index, bool isActive, bool isFocused)
        {
            SerializedProperty element = list.serializedProperty.GetArrayElementAtIndex(index);
            EnemyData data = element.objectReferenceValue as EnemyData;
            float y = rect.y + 2f;
            EditorGUI.LabelField(new Rect(rect.x, y, 24f, THUMB_SIZE), index.ToString(), EditorStyles.boldLabel);
            Rect thumbRect = new Rect(rect.x + 24f, y, THUMB_SIZE, THUMB_SIZE);
            GUI.Box(thumbRect, GUIContent.none);
            if (data != null) EnemyDataEditor.DrawAnimated(thumbRect, data.Animator);
            float x = thumbRect.xMax + 6f;
            EditorGUI.PropertyField(new Rect(x, y, 170f, EditorGUIUtility.singleLineHeight), element, GUIContent.none);
            if (data == null)
            {
                return;
            }
            EditorGUI.LabelField(new Rect(x, y + 20f, 170f, EditorGUIUtility.singleLineHeight), data.DisplayName, EditorStyles.miniLabel);
            x += 178f;
            DrawStat(new Rect(x, y, 90f, THUMB_SIZE), "체력", data.BaseHp);
            DrawStat(new Rect(x + 94f, y, 80f, THUMB_SIZE), "골드", data.GoldReward);
            DrawStat(new Rect(x + 178f, y, 90f, THUMB_SIZE), "정수", sequence.GetEssenceReward(index));
        }

        /// <summary>이름 위, 값 아래로 수치 하나를 그린다.</summary>
        /// <param name="rect">영역</param>
        /// <param name="label">수치 이름</param>
        /// <param name="value">값</param>
        private static void DrawStat(Rect rect, string label, double value)
        {
            EditorGUI.LabelField(new Rect(rect.x, rect.y, rect.width, 16f), label, EditorStyles.miniLabel);
            EditorGUI.LabelField(new Rect(rect.x, rect.y + 16f, rect.width, 18f), value.ToString(value >= 1e6 ? "0.##E+0" : "N0"), EditorStyles.boldLabel);
        }

        /// <summary>편집할 시퀀스를 바꾸고 표를 새로 만든다.</summary>
        /// <param name="target">편집할 시퀀스, null이면 비움</param>
        private void SetSequence(EnemySequenceData target)
        {
            sequence = target;
            DestroySelectedEditor();
            serializedSequence = target != null ? new SerializedObject(target) : null;
            list = null;
            if (serializedSequence == null)
            {
                return;
            }
            list = new ReorderableList(serializedSequence, serializedSequence.FindProperty("stages"), true, true, true, true)
            {
                elementHeight = ROW_HEIGHT,
                drawHeaderCallback = rect => EditorGUI.LabelField(rect, $"단계 {serializedSequence.FindProperty("stages").arraySize}개 (정수 = 체력 × 0.5 × (1 + 0.5 × 단계) × 배율)"),
                drawElementCallback = DrawRow,
                index = 0,
            };
        }

        /// <summary>표에서 고른 단계의 데이터를 반환한다.</summary>
        /// <returns>고른 데이터, 없으면 null</returns>
        private EnemyData SelectedData()
        {
            if (list == null || list.index < 0 || list.index >= list.serializedProperty.arraySize)
            {
                return null;
            }
            return list.serializedProperty.GetArrayElementAtIndex(list.index).objectReferenceValue as EnemyData;
        }

        /// <summary>인스펙터 에디터를 지운다.</summary>
        private void DestroySelectedEditor()
        {
            if (selectedEditor != null)
            {
                DestroyImmediate(selectedEditor);
            }
            selectedEditor = null;
        }
    }
}
