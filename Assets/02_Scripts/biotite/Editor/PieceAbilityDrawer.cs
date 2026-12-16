using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace PieceEditor
{
    // 기물 능력 칸, 조건·대상을 그리고 효과 목록을 고치게 한다
    [CustomPropertyDrawer(typeof(PieceAbility))]
    public class PieceAbilityDrawer : PropertyDrawer
    {
        private const string EFFECTS = "effects";

        /// <summary>펼친 칸의 전체 높이를 구한다.</summary>
        /// <param name="property">능력</param>
        /// <param name="label">칸 이름</param>
        /// <returns>높이</returns>
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            if (!property.isExpanded) return height;
            foreach (SerializedProperty child in GetFields(property)) height += GetFieldHeight(child) + EditorGUIUtility.standardVerticalSpacing;
            return height;
        }

        /// <summary>능력 문구를 제목으로 조건·대상·효과를 그린다.</summary>
        /// <param name="position">그릴 자리</param>
        /// <param name="property">능력</param>
        /// <param name="label">칸 이름</param>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Rect row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            PieceAbility ability = property.boxedValue as PieceAbility;
            property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, ability != null ? AbilityText.Line(ability, 1) : label.text, true);
            if (!property.isExpanded) return;
            EditorGUI.indentLevel++;
            foreach (SerializedProperty child in GetFields(property))
            {
                row.y += row.height + EditorGUIUtility.standardVerticalSpacing;
                row.height = GetFieldHeight(child);
                if (child.name == EFFECTS) ReferenceList.Create(child, "효과", typeof(AbilityEffect)).DoList(row);
                else EditorGUI.PropertyField(row, child, true);
            }
            EditorGUI.indentLevel--;
        }

        /// <summary>칸 하나의 높이를 구한다.</summary>
        /// <param name="child">능력의 아래 칸</param>
        /// <returns>높이</returns>
        private static float GetFieldHeight(SerializedProperty child)
        {
            return child.name == EFFECTS ? ReferenceList.Create(child, "효과", typeof(AbilityEffect)).GetHeight() : EditorGUI.GetPropertyHeight(child, true);
        }

        /// <summary>능력의 바로 아래 칸들을 모은다.</summary>
        /// <param name="property">능력</param>
        /// <returns>아래 칸 목록</returns>
        private static List<SerializedProperty> GetFields(SerializedProperty property)
        {
            List<SerializedProperty> fields = new List<SerializedProperty>();
            SerializedProperty child = property.Copy();
            SerializedProperty end = property.GetEndProperty();
            for (bool enter = true; child.NextVisible(enter) && !SerializedProperty.EqualContents(child, end); enter = false) fields.Add(child.Copy());
            return fields;
        }
    }
}
