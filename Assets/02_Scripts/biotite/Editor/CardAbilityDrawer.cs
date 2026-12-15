using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace CardEditor
{
    // 카드 능력 칸, 조건·대상을 그리고 효과 종류를 목록에서 골라 바꾸게 한다
    [CustomPropertyDrawer(typeof(CardAbility))]
    public class CardAbilityDrawer : PropertyDrawer
    {
        private const string EFFECT = "effect";

        private static List<Type> effectTypes;   // 고를 수 있는 효과
        private static string[] effectNames;

        /// <summary>펼친 칸의 전체 높이를 구한다.</summary>
        /// <param name="property">능력</param>
        /// <param name="label">칸 이름</param>
        /// <returns>높이</returns>
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            if (!property.isExpanded) return height;
            height += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            foreach (SerializedProperty child in GetFields(property)) height += EditorGUI.GetPropertyHeight(child, true) + EditorGUIUtility.standardVerticalSpacing;
            return height;
        }

        /// <summary>능력 문구를 제목으로 조건·대상·효과를 그린다.</summary>
        /// <param name="position">그릴 자리</param>
        /// <param name="property">능력</param>
        /// <param name="label">칸 이름</param>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Rect row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            CardAbility ability = property.boxedValue as CardAbility;
            property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, ability != null ? AbilityText.Line(ability, 1) : label.text, true);
            if (!property.isExpanded) return;
            EditorGUI.indentLevel++;
            foreach (SerializedProperty child in GetFields(property))
            {
                row.y += row.height + EditorGUIUtility.standardVerticalSpacing;
                if (child.name == EFFECT)
                {
                    row.height = EditorGUIUtility.singleLineHeight;
                    DrawEffectPopup(row, child);
                    row.y += row.height + EditorGUIUtility.standardVerticalSpacing;
                }
                row.height = EditorGUI.GetPropertyHeight(child, true);
                EditorGUI.PropertyField(row, child, true);
            }
            EditorGUI.indentLevel--;
        }

        /// <summary>효과 종류를 고르는 목록을 그리고 바꾸면 새 효과로 갈아 끼운다.</summary>
        /// <param name="row">그릴 자리</param>
        /// <param name="effect">효과 칸</param>
        private static void DrawEffectPopup(Rect row, SerializedProperty effect)
        {
            if (effectTypes == null)
            {
                effectTypes = new List<Type>(TypeCache.GetTypesDerivedFrom<AbilityEffect>());
                effectTypes.RemoveAll(type => type.IsAbstract || !type.IsPublic);
                effectNames = effectTypes.ConvertAll(type => type.Name).ToArray();
            }
            int current = effect.managedReferenceValue != null ? effectTypes.IndexOf(effect.managedReferenceValue.GetType()) : -1;
            int picked = EditorGUI.Popup(row, "효과 종류", current, effectNames);
            if (picked != current) effect.managedReferenceValue = Activator.CreateInstance(effectTypes[picked]);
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
