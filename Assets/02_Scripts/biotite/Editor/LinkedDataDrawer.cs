using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace PieceEditor
{
    // 칸에 연결된 데이터 에셋을 그 자리에서 펼쳐 고치게 그린다 (데이터 안에 연결된 데이터까지)
    public class LinkedDataDrawer
    {
        private readonly Dictionary<Object, SerializedObject> opened = new Dictionary<Object, SerializedObject>();   // 그리는 중인 데이터 에셋
        private readonly HashSet<string> folded = new HashSet<string>();   // 접어 둔 칸 이름, 기물을 바꿔도 유지

        /// <summary>기물이 바뀌면 열어 둔 데이터를 비운다.</summary>
        public void Clear()
        {
            opened.Clear();
        }

        /// <summary>칸을 그리고, 데이터 에셋이 연결돼 있으면 아래에 그 값을 펼쳐 그린다.</summary>
        /// <param name="property">그릴 칸</param>
        /// <param name="piece">칸을 가진 기물</param>
        public void Draw(SerializedProperty property, WagonPartData piece)
        {
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(property, true);
            bool changed = EditorGUI.EndChangeCheck();
            if (!PieceDataCopier.IsData(property)) return;
            if (changed)
            {
                property.serializedObject.ApplyModifiedProperties();
                PieceDataCopier.OwnAll(piece);   // 다른 곳에서 쓰는 데이터를 골랐으면 복사본으로 바꾼다
                GUIUtility.ExitGUI();          // 칸 수가 달라졌으니 이번 GUI 패스를 끝낸다
            }
            DrawData(property, piece);
        }

        /// <summary>연결된 데이터의 값을 접을 수 있는 상자에 그리고 바로 적용한다.</summary>
        /// <param name="property">데이터가 연결된 칸</param>
        /// <param name="piece">칸을 가진 기물</param>
        private void DrawData(SerializedProperty property, WagonPartData piece)
        {
            Object data = property.objectReferenceValue;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUI.indentLevel++;
            bool open = EditorGUILayout.Foldout(!folded.Contains(property.name), data.name, true, EditorStyles.foldoutHeader);
            if (open) folded.Remove(property.name);
            else folded.Add(property.name);
            if (open)
            {
                if (!opened.TryGetValue(data, out SerializedObject serialized)) opened[data] = serialized = new SerializedObject(data);
                serialized.Update();
                SerializedProperty field = serialized.GetIterator();
                for (bool enter = true; field.NextVisible(enter); enter = false)
                    if (field.name != "m_Script") Draw(field, piece);
                serialized.ApplyModifiedProperties();
            }
            EditorGUI.indentLevel--;
            EditorGUILayout.EndVertical();
        }
    }
}
