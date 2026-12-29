using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CastleSystem;

namespace PieceEditor
{
    // 기물 능력·패시브 칸, 조건·대상을 그리고 효과 목록을 고치게 한다
    [CustomPropertyDrawer(typeof(TriggerAbility))]
    [CustomPropertyDrawer(typeof(PassiveAbility))]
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
            foreach (SerializedProperty child in GetFields(property)) height += GetFieldHeight(child, EffectType(property)) + EditorGUIUtility.standardVerticalSpacing;
            return height;
        }

        /// <summary>능력·패시브 문구를 제목으로 조건·대상·효과를 그린다.</summary>
        /// <param name="position">그릴 자리</param>
        /// <param name="property">능력</param>
        /// <param name="label">칸 이름</param>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Rect row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, GetTitle(property), true);
            if (!property.isExpanded) return;
            EditorGUI.indentLevel++;
            foreach (SerializedProperty child in GetFields(property))
            {
                row.y += row.height + EditorGUIUtility.standardVerticalSpacing;
                row.height = GetFieldHeight(child, EffectType(property));
                if (child.name == EFFECTS) ReferenceList.Create(child, "효과", EffectType(property)).DoList(row);
                else EditorGUI.PropertyField(row, child, true);
            }
            EditorGUI.indentLevel--;
        }

        /// <summary>접었을 때 보일 문구를 쓴다.</summary>
        /// <param name="property">능력이나 패시브</param>
        /// <returns>능력 한 줄, 또는 패시브가 누구에게 무엇을 거는지</returns>
        private static string GetTitle(SerializedProperty property)
        {
            if (property.boxedValue is TriggerAbility ability) return AbilityText.Line(ability);
            PassiveAbility passive = (PassiveAbility)property.boxedValue;
            List<string> lines = new List<string>();
            foreach (PassiveEffect effect in passive.Effects) if (effect != null) lines.Add(passive.Describe(effect, 1d));
            return $"{passive.Header()}: {string.Join(", ", lines)}";
        }

        /// <summary>능력과 패시브에 맞는 효과의 부모를 고른다.</summary>
        /// <param name="property">능력이나 패시브</param>
        /// <returns>고를 효과의 부모</returns>
        private static Type EffectType(SerializedProperty property)
        {
            return property.type == nameof(PassiveAbility) ? typeof(PassiveEffect) : typeof(TriggerEffect);
        }

        /// <summary>칸 하나의 높이를 구한다.</summary>
        /// <param name="child">아래 칸</param>
        /// <param name="effectType">고를 효과의 부모</param>
        /// <returns>높이</returns>
        private static float GetFieldHeight(SerializedProperty child, Type effectType)
        {
            return child.name == EFFECTS ? ReferenceList.Create(child, "효과", effectType).GetHeight() : EditorGUI.GetPropertyHeight(child, true);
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
