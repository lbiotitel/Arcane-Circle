using System;
using System.Collections.Generic;
using System.Linq;
using EditorTools;
using Skills;
using UnityEditor;
using UnityEngine;

namespace SkillEditor
{
    // SkillData 에셋을 만들고 편집하며 VFX가 나가는 모습을 미리보기로 확인하는 창
    public class SkillEditorWindow : EditorWindow
    {
        private const string SKILL_FOLDER = "Assets/05_ScriptableObjects/Skills";
        private const string VFX_FOLDER = "Assets/05_ScriptableObjects/Skills/Vfx";
        private const float LIST_WIDTH = 270f;
        private const float PREVIEW_WIDTH = 400f;
        private const float LOOP_PAUSE = 0.5f;   // 반복 재생 사이 쉬는 시간 (초)

        private readonly List<SkillData> skills = new List<SkillData>();
        private Type[] skillTypes;      // 만들 수 있는 SkillData 하위 클래스
        private string[] skillTypeNames;
        private int createTypeIndex;
        private SkillData selected;
        private Editor selectedEditor;
        private Editor vfxEditor;
        private readonly AssetNameField skillNameField = new AssetNameField();
        private readonly AssetNameField vfxNameField = new AssetNameField();
        private SkillPreview preview;
        private Vector2 listScroll;
        private Vector2 inspectorScroll;
        private bool isPlaying = true;
        private double playStartTime;
        private float previewTime;

        #region 창 열고 닫기

        /// <summary>스킬 에디터 창을 연다.</summary>
        [MenuItem("Tools/Arcane Circle/Skill Editor")]
        private static void Open()
        {
            GetWindow<SkillEditorWindow>("Skill Editor");
        }

        /// <summary>미리보기와 스킬 종류 목록을 준비하고 에셋 목록을 읽는다.</summary>
        private void OnEnable()
        {
            preview = new SkillPreview();
            skillTypes = TypeCache.GetTypesDerivedFrom<SkillData>().Where(type => !type.IsAbstract).OrderBy(type => type.Name).ToArray();
            skillTypeNames = skillTypes.Select(type => type.Name).ToArray();
            playStartTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += OnEditorUpdate;
            RefreshSkills();
        }

        /// <summary>업데이트 구독, 미리보기, 인스펙터 에디터를 정리한다.</summary>
        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            preview?.Dispose();
            preview = null;
            if (selectedEditor != null)
            {
                DestroyImmediate(selectedEditor);
            }
            if (vfxEditor != null)
            {
                DestroyImmediate(vfxEditor);
            }
        }

        /// <summary>프로젝트 에셋이 바뀌면 목록을 다시 읽는다.</summary>
        private void OnProjectChange()
        {
            RefreshSkills();
            Repaint();
        }

        /// <summary>재생 중이면 미리보기 시간을 진행하고 다시 그린다.</summary>
        private void OnEditorUpdate()
        {
            SkillVfxData vfx = GetSelectedVfx();
            if (!isPlaying || vfx == null)
            {
                return;
            }
            float loopLength = vfx.Duration + LOOP_PAUSE;
            previewTime = (float)((EditorApplication.timeSinceStartup - playStartTime) % loopLength);
            Repaint();
        }

        /// <summary>목록, 속성, 미리보기를 가로로 나란히 그린다.</summary>
        private void OnGUI()
        {
            EditorGUILayout.BeginHorizontal();
            DrawList();
            DrawInspector();
            DrawPreview();
            EditorGUILayout.EndHorizontal();
        }

        #endregion

        #region 그리기

        /// <summary>새로 만들기 메뉴와 SkillData 에셋 목록을 그린다.</summary>
        private void DrawList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(LIST_WIDTH));
            EditorGUILayout.BeginHorizontal();
            createTypeIndex = EditorGUILayout.Popup(createTypeIndex, skillTypeNames);
            using (new EditorGUI.DisabledScope(skillTypes.Length == 0))
            {
                if (GUILayout.Button("새로 만들기", GUILayout.Width(80f)))
                {
                    CreateSkill(skillTypes[createTypeIndex]);
                }
            }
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
            foreach (SkillData skill in skills)
            {
                if (skill == null)
                {
                    continue;
                }
                bool isSelected = skill == selected;
                if (GUILayout.Toggle(isSelected, $"{skill.name} ({skill.GetType().Name})", EditorStyles.toolbarButton) && !isSelected)
                {
                    Select(skill);
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        /// <summary>선택한 스킬과 연결된 VFX 데이터를 기본 인스펙터로 그린다.</summary>
        private void DrawInspector()
        {
            EditorGUILayout.BeginVertical();
            if (selected == null)
            {
                EditorGUILayout.HelpBox("왼쪽에서 스킬을 고르거나 새로 만드세요.", MessageType.Info);
                EditorGUILayout.EndVertical();
                return;
            }
            EditorGUILayout.LabelField(selected.GetType().Name, EditorStyles.boldLabel);
            skillNameField.Draw(selected);
            inspectorScroll = EditorGUILayout.BeginScrollView(inspectorScroll);
            Editor.CreateCachedEditor(selected, null, ref selectedEditor);
            selectedEditor.OnInspectorGUI();
            if (selected is ActiveSkillData active)
            {
                EditorGUILayout.Space();
                DrawVfxInspector(active);
            }
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("Project에서 보기"))
            {
                EditorGUIUtility.PingObject(selected);
            }
            EditorGUILayout.EndVertical();
        }

        /// <summary>VFX 데이터를 그 자리에서 편집하게 그리고, 없으면 새로 만드는 버튼을 그린다.</summary>
        /// <param name="active">VFX를 가진 스킬</param>
        private void DrawVfxInspector(ActiveSkillData active)
        {
            EditorGUILayout.LabelField("VFX", EditorStyles.boldLabel);
            if (active.Vfx == null)
            {
                if (GUILayout.Button("VFX 데이터 새로 만들기"))
                {
                    CreateVfx(active);
                }
                return;
            }
            vfxNameField.Draw(active.Vfx);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            Editor.CreateCachedEditor(active.Vfx, null, ref vfxEditor);
            vfxEditor.OnInspectorGUI();
            EditorGUILayout.EndVertical();
        }

        /// <summary>VFX 미리보기와 재생 조작을 그린다.</summary>
        private void DrawPreview()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(PREVIEW_WIDTH));
            SkillVfxData vfx = GetSelectedVfx();
            Rect rect = GUILayoutUtility.GetRect(PREVIEW_WIDTH, PREVIEW_WIDTH * 0.75f, GUILayout.ExpandWidth(false));
            preview.Draw(rect, vfx, previewTime);
            if (vfx == null)
            {
                GUI.Label(rect, "시전 스킬에 VFX 데이터를 넣으면 나가는 모습이 보입니다.", EditorStyles.centeredGreyMiniLabel);
                EditorGUILayout.EndVertical();
                return;
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(isPlaying ? "■ 정지" : "▶ 재생", GUILayout.Width(70f)))
            {
                isPlaying = !isPlaying;
                playStartTime = EditorApplication.timeSinceStartup - previewTime;
            }
            EditorGUI.BeginChangeCheck();
            float time = EditorGUILayout.Slider(previewTime, 0f, vfx.Duration);
            if (EditorGUI.EndChangeCheck())
            {
                isPlaying = false;
                previewTime = time;
            }
            EditorGUILayout.EndHorizontal();
            preview.TargetDistance = Mathf.Max(1f, EditorGUILayout.FloatField("적까지 거리", preview.TargetDistance));
            EditorGUILayout.EndVertical();
        }

        /// <summary>선택한 스킬의 VFX 데이터를 돌려준다.</summary>
        /// <returns>VFX 데이터, 패시브거나 비어 있으면 null</returns>
        private SkillVfxData GetSelectedVfx()
        {
            return selected is ActiveSkillData active ? active.Vfx : null;
        }

        #endregion

        #region 에셋

        /// <summary>프로젝트의 모든 SkillData 에셋을 이름순으로 읽는다.</summary>
        private void RefreshSkills()
        {
            skills.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(SkillData)))
            {
                SkillData skill = AssetDatabase.LoadAssetAtPath<SkillData>(AssetDatabase.GUIDToAssetPath(guid));
                if (skill != null)
                {
                    skills.Add(skill);
                }
            }
            skills.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        /// <summary>type 종류의 새 SkillData 에셋을 스킬 폴더에 만들고 선택한다.</summary>
        /// <param name="type">만들 SkillData 하위 클래스</param>
        private void CreateSkill(Type type)
        {
            EnsureFolder(SKILL_FOLDER);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{SKILL_FOLDER}/New{type.Name}.asset");
            ScriptableObject asset = CreateInstance(type);
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            RefreshSkills();
            Select((SkillData)asset);
        }

        /// <summary>스킬 이름으로 VFX 에셋을 만들어 스킬의 vfx 필드에 넣는다.</summary>
        /// <param name="active">VFX를 넣을 스킬</param>
        private void CreateVfx(ActiveSkillData active)
        {
            EnsureFolder(VFX_FOLDER);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{VFX_FOLDER}/{active.name}_Vfx.asset");
            SkillVfxData vfx = CreateInstance<SkillVfxData>();
            AssetDatabase.CreateAsset(vfx, path);
            SerializedObject serialized = new SerializedObject(active);
            serialized.FindProperty("vfx").objectReferenceValue = vfx;
            serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        /// <summary>확인을 받은 뒤 선택한 스킬 에셋을 삭제하고 선택을 비운다.</summary>
        private void DeleteSelected()
        {
            string path = AssetDatabase.GetAssetPath(selected);
            if (!EditorUtility.DisplayDialog("스킬 삭제", $"{selected.name}을(를) 삭제할까요?\n{path}\n(연결된 VFX 데이터는 남습니다)", "삭제", "취소"))
            {
                return;
            }
            Select(null);
            AssetDatabase.DeleteAsset(path);
            RefreshSkills();
        }

        /// <summary>편집할 스킬을 바꾸고 미리보기를 처음부터 재생한다.</summary>
        /// <param name="skill">선택할 스킬</param>
        private void Select(SkillData skill)
        {
            selected = skill;
            inspectorScroll = Vector2.zero;
            playStartTime = EditorApplication.timeSinceStartup;
            previewTime = 0f;
            GUI.FocusControl(null);
        }

        /// <summary>경로의 폴더가 없으면 상위부터 차례로 만든다.</summary>
        /// <param name="folder">만들 폴더 경로 (Assets/로 시작)</param>
        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }
            int slash = folder.LastIndexOf('/');
            string parent = folder.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }

        #endregion
    }
}
