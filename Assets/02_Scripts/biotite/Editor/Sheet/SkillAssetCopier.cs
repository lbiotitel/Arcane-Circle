using Skills;
using UnityEditor;
using UnityEngine;

namespace EditorTools.PieceSheet
{
    // 다른 기물의 평타를 빌리지 않고 VFX까지 새 에셋으로 복사해 기물마다 따로 갖게 한다
    public static class SkillAssetCopier
    {
        private const string SKILL_FOLDER = "Assets/05_ScriptableObjects/Skills/BasicAttacks";
        private const string VFX_FOLDER = "Assets/05_ScriptableObjects/Skills/Vfx";

        /// <summary>평타와 그 VFX를 새 에셋으로 복사한다.</summary>
        /// <param name="source">복사할 평타</param>
        /// <param name="key">새 에셋 이름에 붙일 이름 (예: Unit_MilitiaTent)</param>
        /// <returns>새 평타 에셋</returns>
        public static BasicAttackSkillData Copy(BasicAttackSkillData source, string key)
        {
            BasicAttackSkillData skill = Object.Instantiate(source);
            SerializedObject serialized = new SerializedObject(skill);
            serialized.FindProperty("id").stringValue = key;
            if (source.Vfx != null)
            {
                SkillVfxData vfx = Object.Instantiate(source.Vfx);
                AssetDatabase.CreateAsset(vfx, AssetDatabase.GenerateUniqueAssetPath($"{VFX_FOLDER}/{key}_Vfx.asset"));
                serialized.FindProperty("vfx").objectReferenceValue = vfx;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(skill, AssetDatabase.GenerateUniqueAssetPath($"{SKILL_FOLDER}/Basic_{key}.asset"));
            return skill;
        }
    }
}
