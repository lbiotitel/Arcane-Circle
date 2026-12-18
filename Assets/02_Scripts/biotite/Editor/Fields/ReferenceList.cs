using System;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace PieceEditor
{
    // 효과·규칙처럼 종류가 다른 것들의 목록, 칸마다 종류를 고르게 한다
    public static class ReferenceList
    {
        /// <summary>목록을 만든다.</summary>
        /// <param name="property">목록 칸</param>
        /// <param name="title">목록 제목</param>
        /// <param name="parent">고를 종류의 부모</param>
        /// <returns>그릴 목록</returns>
        public static ReorderableList Create(SerializedProperty property, string title, Type parent)
        {
            return new ReorderableList(property.serializedObject, property, true, true, true, true)
            {
                drawHeaderCallback = rect => EditorGUI.LabelField(rect, title),
                elementHeightCallback = index => ReferenceField.GetHeight(property.GetArrayElementAtIndex(index)),
                drawElementCallback = (rect, index, active, focused) => ReferenceField.Draw(rect, property.GetArrayElementAtIndex(index), parent),
                onAddCallback = list =>
                {
                    property.arraySize++;
                    property.GetArrayElementAtIndex(property.arraySize - 1).managedReferenceValue = null;
                },
            };
        }
    }
}
