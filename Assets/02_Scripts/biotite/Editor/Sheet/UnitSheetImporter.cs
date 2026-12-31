using System.Collections.Generic;
using System.IO;
using System.Linq;
using Skills;
using Stats;
using UnityEditor;
using UnityEngine;
using CastleSystem;

namespace EditorTools.PieceSheet
{
    // 병사 스탯 시트 CSV로 막사가 내보내는 병사 데이터에 스탯을 쓰고, 평타를 다른 기물과 나눠 쓰면 새 에셋으로 떼어 낸다
    public static class UnitSheetImporter
    {
        private const string CSV_PATH = "Assets/04_Data/UnitSheet.csv";

        private static readonly (string column, EStatType type)[] columns =
        {
            ("공격력", EStatType.Attack),
            ("공격 속도", EStatType.AttackSpeed),
            ("사거리", EStatType.AttackRange),
            ("치명타 확률", EStatType.CritChance),
            ("치명타 피해", EStatType.CritDamage),
            ("넉백 힘", EStatType.KnockbackPower),
            ("넉백 저항", EStatType.KnockbackResist),
            ("체력", EStatType.MaxHp),
            ("이동 속도", EStatType.MoveSpeed),
        };

        private const string TYPE_COLUMN = "역할";

        private static readonly Dictionary<string, EUnitType> types = new Dictionary<string, EUnitType>   // 시트에 쓰는 이름
        {
            { "근접", EUnitType.Melee },
            { "원거리", EUnitType.Ranged },
            { "마법", EUnitType.Mage },
            { "탱커", EUnitType.Tank },
            { "기병", EUnitType.Cavalry },
            { "암살", EUnitType.Assassin },
            { "폭탄", EUnitType.Bomber },
            { "지원", EUnitType.Support },
            { "거대", EUnitType.Giant },
        };

        /// <summary>시트 CSV를 읽어 막사 병사의 타입과 스탯에 반영한다.</summary>
        [MenuItem("Tools/No King Left/Import Unit Sheet")]
        public static void Import()
        {
            List<List<string>> table = PieceSheetRow.ReadCsv(File.ReadAllText(CSV_PATH));
            List<string> header = table[0].Select(cell => cell.Trim().TrimStart('\uFEFF')).ToList();
            List<BarracksPieceData> barracks = AssetDatabase.FindAssets("t:BarracksPieceData").Select(guid => AssetDatabase.LoadAssetAtPath<BarracksPieceData>(AssetDatabase.GUIDToAssetPath(guid))).ToList();
            List<string> warnings = new List<string>();
            int updated = 0;
            foreach (List<string> row in table.Skip(1))
            {
                if (row.Count < header.Count || string.IsNullOrWhiteSpace(row[0])) continue;
                BarracksPieceData piece = barracks.Find(item => item.name == row[0] || item.Id == row[0]);
                if (piece == null)
                {
                    warnings.Add($"{row[0]}: 막사를 못 찾음");
                    continue;
                }
                UnitData unit = piece.UnitData;
                if (unit == null)
                {
                    warnings.Add($"{row[0]}: 병사 데이터가 없음");
                    continue;
                }
                SerializedObject serialized = new SerializedObject(unit);
                SerializedProperty list = serialized.FindProperty("stats.stats");
                foreach ((string column, EStatType type) in columns)
                {
                    int index = header.IndexOf(column);
                    if (index >= 0 && float.TryParse(row[index], out float value)) PieceSheetImporter.SetStat(list, type, value);
                    else warnings.Add($"{row[0]}: '{column}' 값을 못 읽음");
                }
                int typeIndex = header.IndexOf(TYPE_COLUMN);
                if (typeIndex >= 0 && types.TryGetValue(row[typeIndex].Trim(), out EUnitType unitType)) serialized.FindProperty("type").intValue = (int)unitType;
                else warnings.Add($"{row[0]}: '{TYPE_COLUMN}' 값을 못 읽음");
                SeparateAttack(serialized, unit, barracks);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(unit);
                updated++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[UnitSheet] 막사 {updated}개 반영{(warnings.Count > 0 ? "\n" + string.Join("\n", warnings) : string.Empty)}");
        }

        /// <summary>평타가 다른 병사와 같은 에셋이면 새 에셋으로 복사해 따로 갖게 한다.</summary>
        /// <param name="serialized">병사 데이터</param>
        /// <param name="unit">병사</param>
        /// <param name="all">모든 막사</param>
        private static void SeparateAttack(SerializedObject serialized, UnitData unit, List<BarracksPieceData> all)
        {
            SkillData current = unit.Attack;
            if (current == null) return;
            SerializedProperty attack = serialized.FindProperty("skills").GetArrayElementAtIndex(unit.Skills.ToList().IndexOf(current));
            bool shared = all.Any(other => other.UnitData != null && other.UnitData != unit && other.UnitData.Attack == current) || !AssetDatabase.GetAssetPath(current).Contains("Unit_");
            if (shared) attack.objectReferenceValue = SkillAssetCopier.Copy(current, unit.name);
        }
    }
}
