using System;
using System.Collections.Generic;
using System.IO;
using Skills;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using CastleSystem;
using Object = UnityEngine.Object;

namespace PieceEditor
{
    // 기물마다 전용 데이터 에셋(공격·연출)을 쓰게 한다: 다른 곳에서도 쓰면 새 이름으로 복사하고, 기물만 쓰는 데이터를 찾아 준다
    public static class PieceDataCopier
    {
        private const string DATA_FOLDER = "Assets/05_ScriptableObjects";
        private const string ATTACK_FOLDER = DATA_FOLDER + "/Skills/BasicAttacks";
        private const string VFX_FOLDER = DATA_FOLDER + "/Skills/Vfx";
        private const string UNIT_FOLDER = DATA_FOLDER + "/Units";
        private const string SKILL_FOLDER = DATA_FOLDER + "/Skills/UnitSkills";
        private const string SKILLS_FIELD = "skills";   // 데이터가 여럿 담긴 병사의 스킬 목록 칸
        private const string PIECE_PREFIX = "Part_";
        private static readonly string[] userFolders = { DATA_FOLDER, "Assets/03_Prefabs", "Assets/01_Scenes" };   // 데이터를 쓰는 에셋을 찾을 폴더

        /// <summary>기물에 연결된 데이터 중 다른 곳에서도 쓰는 것을 모두 복사본으로 바꾸고 저장한다.</summary>
        /// <param name="piece">기물</param>
        public static void OwnAll(PieceData piece)
        {
            AssetDatabase.SaveAssets();   // 함께 쓰는 곳은 저장된 내용으로 찾는다
            OwnFields(piece, piece);
            AssetDatabase.SaveAssets();
        }

        /// <summary>그 기물만 쓰는 데이터 에셋의 경로를 모두 찾는다.</summary>
        /// <param name="piece">기물</param>
        /// <returns>전용 데이터 경로 목록</returns>
        public static List<string> FindOwned(PieceData piece)
        {
            AssetDatabase.SaveAssets();   // 함께 쓰는 곳은 저장된 내용으로 찾는다
            List<string> paths = new List<string>();
            CollectOwned(piece, paths);
            return paths;
        }

        /// <summary>병사가 없는 막사에 새 병사 데이터를 만들어 연결한다.</summary>
        /// <param name="piece">에셋으로 저장한 막사</param>
        /// <returns>막사가 내보낼 병사</returns>
        public static UnitData CreateUnit(BarracksPieceData piece)
        {
            UnitData unit = ScriptableObject.CreateInstance<UnitData>();
            AssetDatabase.CreateAsset(unit, AssetDatabase.GenerateUniqueAssetPath($"{UNIT_FOLDER}/Unit_{NameOf(piece)}.asset"));
            SerializedObject serialized = new SerializedObject(piece);
            serialized.FindProperty("unitData").objectReferenceValue = unit;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return unit;
        }

        /// <summary>고칠 값이 있는 데이터 에셋이 연결된 칸인지 확인한다.</summary>
        /// <param name="property">볼 칸</param>
        /// <returns>데이터 에셋 칸인지</returns>
        public static bool IsData(SerializedProperty property)
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_Script") return false;
            if (!(property.objectReferenceValue is ScriptableObject data)) return false;
            using SerializedObject serialized = new SerializedObject(data);
            SerializedProperty field = serialized.GetIterator();
            return field.NextVisible(true) && field.NextVisible(false);   // 첫 칸은 스크립트
        }

        /// <summary>주인의 칸마다 함께 쓰는 데이터를 복사본으로 바꾸고, 그 데이터 안의 칸도 똑같이 처리한다.</summary>
        /// <param name="owner">칸을 가진 에셋</param>
        /// <param name="piece">복사본 이름을 따올 기물</param>
        private static void OwnFields(ScriptableObject owner, PieceData piece)
        {
            SerializedObject serialized = new SerializedObject(owner);
            SerializedProperty property = serialized.GetIterator();
            for (bool enter = true; property.NextVisible(enter); enter = property.name == SKILLS_FIELD)
            {
                if (!IsData(property)) continue;
                ScriptableObject data = (ScriptableObject)property.objectReferenceValue;
                bool isShared = data is UnitData unit ? IsSentByOther(unit, owner) : IsUsedElsewhere(data, owner);
                if (isShared)
                {
                    data = Copy(data, piece);
                    property.objectReferenceValue = data;
                }
                OwnFields(data, piece);
            }
            serialized.ApplyModifiedProperties();
        }

        /// <summary>주인만 쓰는 데이터와, 그 데이터만 쓰는 데이터를 차례로 담는다.</summary>
        /// <param name="owner">칸을 가진 에셋</param>
        /// <param name="paths">경로를 담을 목록</param>
        private static void CollectOwned(ScriptableObject owner, List<string> paths)
        {
            using SerializedObject serialized = new SerializedObject(owner);
            SerializedProperty property = serialized.GetIterator();
            for (bool enter = true; property.NextVisible(enter); enter = property.name == SKILLS_FIELD)
            {
                if (!IsData(property)) continue;
                ScriptableObject data = (ScriptableObject)property.objectReferenceValue;
                if (IsUsedElsewhere(data, owner)) continue;
                paths.Add(AssetDatabase.GetAssetPath(data));
                CollectOwned(data, paths);
            }
        }

        /// <summary>다른 막사도 내보내는 병사인지 확인한다 (소환 능력은 같은 병사를 가리켜야 하므로 세지 않는다).</summary>
        /// <param name="unit">병사 데이터</param>
        /// <param name="owner">빼고 볼 막사</param>
        /// <returns>다른 막사가 내보내는지</returns>
        private static bool IsSentByOther(UnitData unit, ScriptableObject owner)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:BarracksPieceData"))
            {
                BarracksPieceData barracks = AssetDatabase.LoadAssetAtPath<BarracksPieceData>(AssetDatabase.GUIDToAssetPath(guid));
                if (barracks != owner && barracks.UnitData == unit) return true;
            }
            return false;
        }

        /// <summary>주인 말고 이 데이터를 쓰는 에셋이 있거나, 코드가 주소로 불러오는 데이터인지 확인한다.</summary>
        /// <param name="data">찾을 데이터</param>
        /// <param name="owner">빼고 볼 주인</param>
        /// <returns>다른 곳에서 쓰는지</returns>
        private static bool IsUsedElsewhere(ScriptableObject data, ScriptableObject owner)
        {
            string dataPath = AssetDatabase.GetAssetPath(data);
            string ownerPath = AssetDatabase.GetAssetPath(owner);
            if (AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(dataPath)) != null) return true;
            foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject t:Prefab t:Scene", userFolders))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path == dataPath || path == ownerPath) continue;
                if (Array.IndexOf(AssetDatabase.GetDependencies(path, false), dataPath) >= 0) return true;
            }
            return false;
        }

        /// <summary>데이터를 기물 이름을 딴 새 에셋으로 복사하고 id와 표시 이름도 바꾼다.</summary>
        /// <param name="source">원본 데이터</param>
        /// <param name="piece">이름을 따올 기물</param>
        /// <returns>복사본</returns>
        private static ScriptableObject Copy(ScriptableObject source, PieceData piece)
        {
            string pieceName = NameOf(piece);
            string path = source switch
            {
                SkillVfxData => $"{VFX_FOLDER}/{pieceName}_Vfx.asset",
                UnitData => $"{UNIT_FOLDER}/Unit_{pieceName}.asset",
                SkillData { IsAttack: false } => $"{SKILL_FOLDER}/Skill_Unit_{pieceName}.asset",
                _ => $"{ATTACK_FOLDER}/Basic_{pieceName}.asset",
            };
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            ScriptableObject copy = Object.Instantiate(source);
            if (copy is SkillData)
            {
                SerializedObject serialized = new SerializedObject(copy);
                serialized.FindProperty("id").stringValue = "skill_" + Path.GetFileNameWithoutExtension(path);
                serialized.FindProperty("displayName").stringValue = piece.DisplayName + (((SkillData)copy).IsAttack ? " 공격" : " 스킬");
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        /// <summary>앞에 붙는 Part_를 뺀 기물 에셋 이름을 구한다.</summary>
        /// <param name="piece">기물</param>
        /// <returns>예: MilitiaTent</returns>
        private static string NameOf(PieceData piece)
        {
            return piece.name.StartsWith(PIECE_PREFIX, StringComparison.Ordinal) ? piece.name.Substring(PIECE_PREFIX.Length) : piece.name;
        }
    }
}
