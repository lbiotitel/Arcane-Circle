using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PieceEditor
{
    // SerializeReference 칸 하나를 종류 목록과 함께 그린다 (능력·패시브의 효과 공통)
    public static class ReferenceField
    {
        private static readonly Dictionary<Type, List<Type>> types = new Dictionary<Type, List<Type>>();   // 부모마다 고를 수 있는 종류

        /// <summary>종류 목록까지 합친 높이를 구한다.</summary>
        /// <param name="property">칸</param>
        /// <returns>높이</returns>
        public static float GetHeight(SerializedProperty property)
        {
            return EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing + EditorGUI.GetPropertyHeight(property, true);
        }

        /// <summary>종류를 고르는 목록과 내용을 그리고, 종류를 바꾸면 새로 갈아 끼운다.</summary>
        /// <param name="position">그릴 자리</param>
        /// <param name="property">칸</param>
        /// <param name="parent">고를 종류의 부모</param>
        public static void Draw(Rect position, SerializedProperty property, Type parent)
        {
            if (!types.TryGetValue(parent, out List<Type> choices))
            {
                choices = new List<Type>(TypeCache.GetTypesDerivedFrom(parent));
                choices.RemoveAll(type => type.IsAbstract || !type.IsPublic);
                types[parent] = choices;
            }
            Rect row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            int current = property.managedReferenceValue != null ? choices.IndexOf(property.managedReferenceValue.GetType()) : -1;
            int picked = EditorGUI.Popup(row, "종류", current, choices.ConvertAll(type => type.Name).ToArray());
            if (picked != current) property.managedReferenceValue = Activator.CreateInstance(choices[picked]);
            float top = row.height + EditorGUIUtility.standardVerticalSpacing;
            EditorGUI.PropertyField(new Rect(position.x, position.y + top, position.width, position.height - top), property, true);
        }
    }
}
