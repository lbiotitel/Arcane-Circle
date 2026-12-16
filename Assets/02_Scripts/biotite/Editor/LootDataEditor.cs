using System.Collections.Generic;
using Items;
using UnityEditor;
using UnityEngine;

namespace ItemEditor
{
    // 전리품 인스펙터: 가로·세로를 넣으면 그만큼 칸을 모두 체크하고, 칸을 눌러 끄고 켜며 가방 모양을 만든다
    [CustomEditor(typeof(LootData))]
    public class LootDataEditor : Editor
    {
        private const int MAX_SIZE = 6;           // 가로·세로 상한 (가방 가로 칸 수)
        private const float CELL_SIZE = 26f;      // 편집 칸 한 변 (px)
        private static readonly Color ON_COLOR = new Color(0.95f, 0.75f, 0.35f);
        private static readonly Color OFF_COLOR = new Color(0.25f, 0.25f, 0.28f);

        private int width = 1;    // 편집 격자 가로 칸 수
        private int height = 1;   // 편집 격자 세로 칸 수

        /// <summary>지금 모양을 감싸는 크기로 격자 크기를 시작한다.</summary>
        private void OnEnable()
        {
            Vector2Int size = ((LootData)target).Size;
            width = Mathf.Clamp(size.x, 1, MAX_SIZE);
            height = Mathf.Clamp(size.y, 1, MAX_SIZE);
        }

        /// <summary>모양을 뺀 기본 필드를 그리고 크기 입력과 모양 격자를 그린다.</summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", "shape");
            EditorGUILayout.Space();
            SerializedProperty shape = serializedObject.FindProperty("shape");
            DrawSizeFields(shape);
            DrawShapeGrid(shape);
            serializedObject.ApplyModifiedProperties();
        }

        /// <summary>가로·세로 입력을 그리고, 값이 바뀌면 그 크기의 칸을 모두 체크한다.</summary>
        /// <param name="shape">모양 칸 목록 필드</param>
        private void DrawSizeFields(SerializedProperty shape)
        {
            EditorGUILayout.LabelField("가방 모양", EditorStyles.boldLabel);
            int newWidth = Mathf.Clamp(EditorGUILayout.IntField("가로", width), 1, MAX_SIZE);
            int newHeight = Mathf.Clamp(EditorGUILayout.IntField("세로", height), 1, MAX_SIZE);
            if (newWidth == width && newHeight == height) return;
            width = newWidth;
            height = newHeight;
            FillRect(shape);
        }

        /// <summary>모양을 가로×세로 전체 칸으로 채운다.</summary>
        /// <param name="shape">모양 칸 목록 필드</param>
        private void FillRect(SerializedProperty shape)
        {
            shape.arraySize = width * height;
            int index = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++) shape.GetArrayElementAtIndex(index++).vector2IntValue = new Vector2Int(x, y);
            }
        }

        /// <summary>가로×세로 격자를 그리고 칸을 누르면 모양에 넣거나 뺀다.</summary>
        /// <param name="shape">모양 칸 목록 필드</param>
        private void DrawShapeGrid(SerializedProperty shape)
        {
            HashSet<Vector2Int> cells = new HashSet<Vector2Int>();
            for (int i = 0; i < shape.arraySize; i++) cells.Add(shape.GetArrayElementAtIndex(i).vector2IntValue);
            EditorGUILayout.LabelField($"{cells.Count}칸 · 칸을 눌러 끄고 켜기", EditorStyles.miniLabel);
            Rect area = GUILayoutUtility.GetRect(width * CELL_SIZE, height * CELL_SIZE, GUILayout.ExpandWidth(false));
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    Rect rect = new Rect(area.x + x * CELL_SIZE, area.y + y * CELL_SIZE, CELL_SIZE - 2f, CELL_SIZE - 2f);
                    EditorGUI.DrawRect(rect, cells.Contains(cell) ? ON_COLOR : OFF_COLOR);
                    if (Event.current.type != EventType.MouseDown || !rect.Contains(Event.current.mousePosition)) continue;
                    Toggle(shape, cells, cell);
                    Event.current.Use();
                }
            }
        }

        /// <summary>칸이 모양에 있으면 빼고(한 칸만 남았으면 그대로) 없으면 넣는다.</summary>
        /// <param name="shape">모양 칸 목록 필드</param>
        /// <param name="cells">지금 모양 칸</param>
        /// <param name="cell">누른 칸</param>
        private static void Toggle(SerializedProperty shape, HashSet<Vector2Int> cells, Vector2Int cell)
        {
            if (cells.Contains(cell))
            {
                if (cells.Count <= 1) return;
                for (int i = 0; i < shape.arraySize; i++)
                {
                    if (shape.GetArrayElementAtIndex(i).vector2IntValue != cell) continue;
                    shape.DeleteArrayElementAtIndex(i);
                    break;
                }
                return;
            }
            shape.arraySize++;
            shape.GetArrayElementAtIndex(shape.arraySize - 1).vector2IntValue = cell;
        }
    }
}
