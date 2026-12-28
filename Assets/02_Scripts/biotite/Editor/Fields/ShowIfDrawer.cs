using System;
using UnityEditor;
using UnityEngine;

namespace PieceEditor
{
    // ShowIf가 붙은 칸을 조건이 맞을 때만 그린다
    [CustomPropertyDrawer(typeof(ShowIfAttribute))]
    public class ShowIfDrawer : PropertyDrawer
    {
        /// <summary>숨긴 칸은 칸 사이 간격까지 없앤 높이를 돌려준다.</summary>
        /// <param name="property">칸</param>
        /// <param name="label">칸 이름</param>
        /// <returns>높이</returns>
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return IsShown(property) ? EditorGUI.GetPropertyHeight(property, label, true) : -EditorGUIUtility.standardVerticalSpacing;
        }

        /// <summary>조건이 맞으면 원래 모습대로 그린다.</summary>
        /// <param name="position">그릴 자리</param>
        /// <param name="property">칸</param>
        /// <param name="label">칸 이름</param>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (IsShown(property)) EditorGUI.PropertyField(position, property, label, true);
        }

        /// <summary>옆 칸의 값을 조건과 비교한다.</summary>
        /// <param name="property">칸</param>
        /// <returns>보일지, 옆 칸을 못 찾으면 보임</returns>
        private bool IsShown(SerializedProperty property)
        {
            ShowIfAttribute showIf = (ShowIfAttribute)attribute;
            string path = property.propertyPath;
            SerializedProperty other = property.serializedObject.FindProperty(path.Substring(0, path.LastIndexOf('.') + 1) + showIf.Field);
            if (other == null) return true;
            double current = Read(other);
            return Array.Exists(showIf.Values, value => Convert.ToDouble(value) == current) != showIf.Not;
        }

        /// <summary>enum·숫자·bool 칸의 값을 비교할 수로 읽는다.</summary>
        /// <param name="property">칸</param>
        /// <returns>값, bool은 0이나 1</returns>
        private static double Read(SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Boolean:
                    return property.boolValue ? 1d : 0d;
                case SerializedPropertyType.Float:
                    return property.doubleValue;
                default:
                    return property.intValue;
            }
        }
    }
}
