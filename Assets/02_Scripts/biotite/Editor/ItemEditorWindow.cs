using System;
using System.Collections.Generic;
using System.Linq;
using EditorTools;
using Items;
using UnityEditor;
using UnityEngine;

namespace ItemEditor
{
    // ItemData 에셋을 만들고 속성과 든 모습을 편집하며 1인칭 미리보기로 확인하는 창
    public class ItemEditorWindow : EditorWindow
    {
        private const string ITEM_FOLDER = "Assets/05_ScriptableObjects/Items";
        private const float LIST_WIDTH = 270f;
        private const float PREVIEW_WIDTH = 360f;

        private readonly List<ItemData> items = new List<ItemData>();
        private Type[] itemTypes;      // 만들 수 있는 ItemData 하위 클래스
        private string[] itemTypeNames;
        private int createTypeIndex;
        private ItemData selected;
        private Editor selectedEditor;
        private readonly AssetNameField nameField = new AssetNameField();
        private ItemPreview preview;
        private Vector2 listScroll;
        private Vector2 inspectorScroll;

        /// <summary>아이템 에디터 창을 연다.</summary>
        [MenuItem("Tools/Arcane Circle/Item Editor")]
        private static void Open()
        {
            GetWindow<ItemEditorWindow>("Item Editor");
        }

        /// <summary>미리보기와 아이템 종류 목록을 준비하고 에셋 목록을 읽는다.</summary>
        private void OnEnable()
        {
            preview = new ItemPreview();
            itemTypes = TypeCache.GetTypesDerivedFrom<ItemData>().Where(type => !type.IsAbstract).OrderBy(type => type.Name).ToArray();
            itemTypeNames = itemTypes.Select(type => type.Name).ToArray();
            RefreshItems();
        }

        /// <summary>미리보기와 인스펙터 에디터를 정리한다.</summary>
        private void OnDisable()
        {
            preview?.Dispose();
            preview = null;
            if (selectedEditor != null)
            {
                DestroyImmediate(selectedEditor);
            }
        }

        /// <summary>프로젝트 에셋이 바뀌면 목록을 다시 읽는다.</summary>
        private void OnProjectChange()
        {
            RefreshItems();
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

        /// <summary>새로 만들기 메뉴와 ItemData 에셋 목록을 그린다.</summary>
        private void DrawList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(LIST_WIDTH));
            EditorGUILayout.BeginHorizontal();
            createTypeIndex = EditorGUILayout.Popup(createTypeIndex, itemTypeNames);
            using (new EditorGUI.DisabledScope(itemTypes.Length == 0))
            {
                if (GUILayout.Button("새로 만들기", GUILayout.Width(80f)))
                {
                    CreateItem(itemTypes[createTypeIndex]);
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
            foreach (ItemData item in items)
            {
                if (item == null)
                {
                    continue;
                }
                bool isSelected = item == selected;
                if (GUILayout.Toggle(isSelected, $"{item.name} ({item.GetType().Name})", EditorStyles.toolbarButton) && !isSelected)
                {
                    Select(item);
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        /// <summary>선택한 에셋을 기본 인스펙터로 그려 하위 클래스 필드까지 편집한다.</summary>
        private void DrawInspector()
        {
            EditorGUILayout.BeginVertical();
            if (selected == null)
            {
                EditorGUILayout.HelpBox("왼쪽에서 아이템을 고르거나 새로 만드세요.", MessageType.Info);
            }
            else
            {
                EditorGUILayout.LabelField(selected.GetType().Name, EditorStyles.boldLabel);
                nameField.Draw(selected);
                inspectorScroll = EditorGUILayout.BeginScrollView(inspectorScroll);
                Editor.CreateCachedEditor(selected, null, ref selectedEditor);
                selectedEditor.OnInspectorGUI();
                EditorGUILayout.EndScrollView();
                if (GUILayout.Button("Project에서 보기"))
                {
                    EditorGUIUtility.PingObject(selected);
                }
            }
            EditorGUILayout.EndVertical();
        }

        /// <summary>1인칭 미리보기와 HoldPoint 위치 설정을 그린다.</summary>
        private void DrawPreview()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(PREVIEW_WIDTH));
            Rect rect = GUILayoutUtility.GetRect(PREVIEW_WIDTH, PREVIEW_WIDTH * 0.75f, GUILayout.ExpandWidth(false));
            preview.Draw(rect, selected);
            if (selected == null || selected.Prefab == null)
            {
                GUI.Label(rect, "프리팹을 넣으면 들었을 때의 모습이 보입니다.", EditorStyles.centeredGreyMiniLabel);
            }
            preview.HoldPoint = EditorGUILayout.Vector3Field("HoldPoint (카메라 기준)", preview.HoldPoint);
            if (GUILayout.Button("HoldPoint 기본값"))
            {
                preview.HoldPoint = ItemPreview.DefaultHoldPoint;
            }
            EditorGUILayout.EndVertical();
        }

        /// <summary>폴더 안의 모든 ItemData 에셋을 이름순으로 읽는다.</summary>
        private void RefreshItems()
        {
            items.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(ItemData)))
            {
                ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null)
                {
                    items.Add(item);
                }
            }
            items.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        /// <summary>type 종류의 새 ItemData 에셋을 아이템 폴더에 만들고 선택한다.</summary>
        /// <param name="type">만들 ItemData 하위 클래스</param>
        private void CreateItem(Type type)
        {
            EnsureFolder(ITEM_FOLDER);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{ITEM_FOLDER}/New{type.Name}.asset");
            ScriptableObject asset = CreateInstance(type);
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            RefreshItems();
            Select((ItemData)asset);
        }

        /// <summary>확인을 받은 뒤 선택한 아이템 에셋을 삭제하고 선택을 비운다.</summary>
        private void DeleteSelected()
        {
            string path = AssetDatabase.GetAssetPath(selected);
            if (!EditorUtility.DisplayDialog("아이템 삭제", $"{selected.name}을(를) 삭제할까요?\n{path}", "삭제", "취소"))
            {
                return;
            }
            Select(null);
            AssetDatabase.DeleteAsset(path);
            RefreshItems();
        }

        /// <summary>편집할 아이템을 바꾼다.</summary>
        /// <param name="item">선택할 아이템</param>
        private void Select(ItemData item)
        {
            selected = item;
            inspectorScroll = Vector2.zero;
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
    }
}
