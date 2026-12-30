using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using EditorTools.Voxel;
using Stats;
using UnityEditor;
using UnityEngine;
using CastleSystem;
using PieceEditor;

namespace EditorTools.PieceSheet
{
    // 기물 시트 CSV로 피스 데이터를 만들거나 고치고, 모델을 잇고, 시트에 없는 기물은 상점에서 숨긴다 (능력은 건드리지 않는다)
    public static class PieceSheetImporter
    {
        private const string CSV_PATH = "Assets/04_Data/PieceSheet.csv";
        private const string PIECE_FOLDER = "Assets/05_ScriptableObjects/Pieces";
        private const string VOXEL_ROOT = "Assets/04_Data/Voxel";
        private const string PREFAB_ROOT = "Assets/03_Prefabs/Castle";

        private static readonly Regex pieceLine = new Regex(@"^piece\s+(\S+)", RegexOptions.Multiline);

        #region 시트 읽어 오기

        /// <summary>시트 CSV를 읽어 피스 데이터에 반영하고 기물 그림을 다시 굽는다.</summary>
        [MenuItem("Tools/Arcane Circle/Import Piece Sheet")]
        public static void Import()
        {
            List<string> warnings = new List<string>();
            List<PieceSheetRow> rows = PieceSheetRow.Parse(File.ReadAllText(CSV_PATH), warnings);
            Dictionary<string, PieceData> pieces = LoadPieces();
            List<PieceData> samples = new List<PieceData>(pieces.Values);
            Dictionary<string, GameObject> models = FindModels();
            HashSet<string> sheetIds = new HashSet<string>();
            int created = 0, updated = 0, hidden = 0;
            foreach (PieceSheetRow row in rows)
            {
                sheetIds.Add(row.Id);
                bool isNew = !pieces.TryGetValue(row.Id, out PieceData piece);
                if (isNew)
                {
                    piece = CreateAsset(row);
                    pieces[row.Id] = piece;
                    created++;
                }
                else updated++;
                ApplyRow(row, piece, isNew, samples, models, warnings);
            }
            foreach (PieceData piece in pieces.Values)
            {
                if (sheetIds.Contains(piece.Id) || piece.IsShopExcluded) continue;
                SerializedObject serialized = new SerializedObject(piece);
                serialized.FindProperty("isShopExcluded").boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                hidden++;
            }
            AssetDatabase.SaveAssets();
            int icons = VoxelPieceIconBaker.BakeAll();
            VoxelPieceIconBaker.BakeBlocks();
            AssetDatabase.SaveAssets();
            Debug.Log($"[PieceSheet] 새로 {created} · 고침 {updated} · 숨김 {hidden} · 그림 {icons}장");
            foreach (string warning in warnings) Debug.LogWarning($"[PieceSheet] {warning}");
        }

        /// <summary>id마다 피스 데이터를 모은다.</summary>
        /// <returns>id → 피스 데이터</returns>
        private static Dictionary<string, PieceData> LoadPieces()
        {
            Dictionary<string, PieceData> pieces = new Dictionary<string, PieceData>();
            foreach (string guid in AssetDatabase.FindAssets("t:PieceData", new[] { PIECE_FOLDER }))
            {
                PieceData piece = AssetDatabase.LoadAssetAtPath<PieceData>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece != null && !string.IsNullOrEmpty(piece.Id) && !pieces.ContainsKey(piece.Id)) pieces[piece.Id] = piece;
            }
            return pieces;
        }

        /// <summary>복셀 파일의 piece 줄로 기물 id마다 구운 프리팹을 찾는다.</summary>
        /// <returns>id → 모델 프리팹</returns>
        private static Dictionary<string, GameObject> FindModels()
        {
            Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
            foreach (string path in Directory.GetFiles(VOXEL_ROOT, "*.txt", SearchOption.AllDirectories))
            {
                Match match = pieceLine.Match(File.ReadAllText(path));
                if (!match.Success) continue;
                string folder = Path.GetDirectoryName(path).Replace('\\', '/').Substring(VOXEL_ROOT.Length);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_ROOT}{folder}/{Path.GetFileNameWithoutExtension(path)}.prefab");
                if (prefab != null) models[match.Groups[1].Value] = prefab;
            }
            return models;
        }

        /// <summary>종류에 맞는 클래스로 새 피스 데이터 에셋을 만든다.</summary>
        /// <param name="row">시트 줄</param>
        /// <returns>만든 에셋</returns>
        private static PieceData CreateAsset(PieceSheetRow row)
        {
            Type type = row.Kind == EPieceKind.Turret ? typeof(TurretPieceData) : row.Kind == EPieceKind.Barracks ? typeof(BarracksPieceData) : typeof(PieceData);
            PieceData piece = (PieceData)ScriptableObject.CreateInstance(type);
            string fileName = "Part_" + string.Concat(Array.ConvertAll(row.Id.Split('_'), word => word.Length > 0 ? char.ToUpperInvariant(word[0]) + word.Substring(1) : word));
            AssetDatabase.CreateAsset(piece, AssetDatabase.GenerateUniqueAssetPath($"{PIECE_FOLDER}/{fileName}.asset"));
            SerializedObject serialized = new SerializedObject(piece);
            serialized.FindProperty("id").stringValue = row.Id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return piece;
        }

        #endregion

        #region 기물에 적기

        /// <summary>시트 줄의 기본 정보·수치·모델을 피스 데이터에 쓴다.</summary>
        /// <param name="row">시트 줄</param>
        /// <param name="piece">쓸 피스 데이터</param>
        /// <param name="isNew">방금 만든 에셋인지 (색·공격 같은 빈 참조를 같은 종족 기물에서 빌린다)</param>
        /// <param name="samples">빌려 올 기존 기물</param>
        /// <param name="models">id → 모델 프리팹</param>
        /// <param name="warnings">못 맞춘 것을 적을 목록</param>
        private static void ApplyRow(PieceSheetRow row, PieceData piece, bool isNew, List<PieceData> samples, Dictionary<string, GameObject> models, List<string> warnings)
        {
            SerializedObject serialized = new SerializedObject(piece);
            PieceStats stats = PieceStatParser.Parse(row.Stats);
            serialized.FindProperty("displayName").stringValue = row.Name;
            if (!row.IsTower) serialized.FindProperty("grade").intValue = (int)row.Grade;
            serialized.FindProperty("price").intValue = row.Price;
            serialized.FindProperty("faction").intValue = (int)row.Faction;
            serialized.FindProperty("kind").intValue = (int)row.Kind;
            SetList(serialized.FindProperty("tags"), row.Tags.Count, (element, i) => element.intValue = (int)row.Tags[i]);
            SetList(serialized.FindProperty("shape"), row.Shape.Count, (element, i) => element.vector2IntValue = row.Shape[i]);
            if (row.Stars != null) SetList(serialized.FindProperty("stars"), row.Stars.Count, (element, i) => element.vector2IntValue = row.Stars[i]);
            if (stats.Hp.HasValue) serialized.FindProperty("hp").floatValue = stats.Hp.Value;
            if (row.Flavor.Length > 0) serialized.FindProperty("flavor").stringValue = row.Flavor;
            if (!piece.AllAbilities.Any() && !piece.AllPassives.Any()) serialized.FindProperty("description").stringValue = row.Effect;
            if (models.TryGetValue(row.Id, out GameObject model)) SetList(serialized.FindProperty("levelModels"), 1, (element, i) => element.objectReferenceValue = model);
            else if (row.Kind != EPieceKind.Plank) warnings.Add($"{row.Id}: 모델 없음");
            PieceData sample = FindSample(samples, row.Faction, piece.GetType(), null);
            if (isNew && sample != null) serialized.FindProperty("color").colorValue = sample.Color;
            if (piece is TurretPieceData) ApplyTurret(serialized, row, stats, samples, warnings);
            else if (piece is BarracksPieceData) ApplyBarracks(serialized, row, stats, samples);
            else if (row.Kind == EPieceKind.Turret || row.Kind == EPieceKind.Barracks) warnings.Add($"{row.Id}: 에셋 클래스({piece.GetType().Name})가 종류({row.Kind})와 달라 공격·소환 수치를 못 씀");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>포탑 공격 수치·타워 여부를 쓰고, 공격이 비었으면 같은 종족 포탑의 것을 빌린다.</summary>
        /// <param name="serialized">포탑 데이터</param>
        /// <param name="row">시트 줄</param>
        /// <param name="stats">읽은 수치</param>
        /// <param name="samples">빌려 올 기존 기물</param>
        /// <param name="warnings">못 맞춘 것을 적을 목록</param>
        private static void ApplyTurret(SerializedObject serialized, PieceSheetRow row, PieceStats stats, List<PieceData> samples, List<string> warnings)
        {
            SerializedProperty list = serialized.FindProperty("turretStats.stats");
            if (stats.Attack.HasValue) SetStat(list, EStatType.Attack, stats.Attack.Value);
            if (stats.AttackSpeed.HasValue) SetStat(list, EStatType.AttackSpeed, stats.AttackSpeed.Value);
            if (stats.Range.HasValue) SetStat(list, EStatType.AttackRange, stats.Range.Value);
            if (!stats.Attack.HasValue) warnings.Add($"{row.Id}: 공격력을 못 읽음 '{row.Stats}'");
            serialized.FindProperty("isTower").boolValue = row.IsTower;
            SerializedProperty attack = serialized.FindProperty("attack");
            if (attack.objectReferenceValue != null) return;
            TurretPieceData sample = (TurretPieceData)FindSample(samples, row.Faction, typeof(TurretPieceData), piece => ((TurretPieceData)piece).Attack != null && !piece.IsTower);
            if (sample != null) attack.objectReferenceValue = SkillAssetCopier.Copy(sample.Attack, serialized.targetObject.name.Replace("Part_", string.Empty));
        }

        /// <summary>막사의 병사 수·지원 간격을 쓰고, 병사 데이터가 없으면 만들어 병사 값을 쓴다.</summary>
        /// <param name="serialized">막사 데이터</param>
        /// <param name="row">시트 줄</param>
        /// <param name="stats">읽은 수치</param>
        /// <param name="samples">빌려 올 기존 기물</param>
        private static void ApplyBarracks(SerializedObject serialized, PieceSheetRow row, PieceStats stats, List<PieceData> samples)
        {
            if (stats.UnitSquad.HasValue) serialized.FindProperty("unitSquad").intValue = stats.UnitSquad.Value;
            serialized.FindProperty("reinforceGap").floatValue = row.ReinforceGap;
            UnitData unit = serialized.FindProperty("unitData").objectReferenceValue as UnitData;
            if (unit == null)
            {
                unit = PieceDataCopier.CreateUnit((BarracksPieceData)serialized.targetObject);
                serialized.FindProperty("unitData").objectReferenceValue = unit;
            }
            SerializedObject serializedUnit = new SerializedObject(unit);
            ApplyUnit(serializedUnit, row, stats, samples);
            serializedUnit.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>병사의 크기·이동을 쓰고, 평타가 비었으면 같은 종족 병사의 것을 복사하고 모습은 빌린다.</summary>
        /// <param name="serialized">병사 데이터</param>
        /// <param name="row">시트 줄</param>
        /// <param name="stats">읽은 수치</param>
        /// <param name="samples">빌려 올 기존 기물</param>
        private static void ApplyUnit(SerializedObject serialized, PieceSheetRow row, PieceStats stats, List<PieceData> samples)
        {
            serialized.FindProperty("scale").floatValue = stats.UnitScale ?? 1f;
            SerializedProperty move = serialized.FindProperty("move");
            if (!row.Flying) move.intValue = (int)EUnitMove.Ground;
            else if (move.intValue == (int)EUnitMove.Ground) move.intValue = (int)EUnitMove.Flying;
            SerializedProperty attack = serialized.FindProperty("attack");
            SerializedProperty animator = serialized.FindProperty("animator");
            if (attack.objectReferenceValue != null && animator.objectReferenceValue != null) return;
            BarracksPieceData sample = (BarracksPieceData)FindSample(samples, row.Faction, typeof(BarracksPieceData), piece => piece is BarracksPieceData { UnitData: UnitData other } && other.Attack != null && other.Animator != null);
            if (sample == null) return;
            if (attack.objectReferenceValue == null) attack.objectReferenceValue = SkillAssetCopier.Copy(sample.UnitData.Attack, serialized.targetObject.name);   // 빌리지 않고 복사한다
            if (animator.objectReferenceValue == null) animator.objectReferenceValue = sample.UnitData.Animator;
        }

        /// <summary>빌려 올 기물을 같은 종족에서 먼저, 없으면 아무 종족에서 찾는다.</summary>
        /// <param name="samples">기존 기물</param>
        /// <param name="faction">원하는 종족</param>
        /// <param name="type">원하는 클래스</param>
        /// <param name="usable">빌릴 수 있는지 (null이면 모두)</param>
        /// <returns>찾은 기물, 없으면 null</returns>
        private static PieceData FindSample(List<PieceData> samples, RunSystem.EFaction faction, Type type, Func<PieceData, bool> usable)
        {
            PieceData fallback = null;
            foreach (PieceData piece in samples)
            {
                if (piece.GetType() != type || (usable != null && !usable(piece))) continue;
                if (piece.Faction == faction) return piece;
                if (fallback == null) fallback = piece;
            }
            return fallback;
        }

        #endregion

        #region 값 쓰기

        /// <summary>포탑 기본 스탯 목록에서 그 스탯 값을 바꾸고, 없으면 더한다.</summary>
        /// <param name="list">turretStats.stats 목록</param>
        /// <param name="type">스탯 종류</param>
        /// <param name="value">기본값</param>
        internal static void SetStat(SerializedProperty list, EStatType type, float value)
        {
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                if (element.FindPropertyRelative("type").intValue != (int)type) continue;
                element.FindPropertyRelative("baseValue").doubleValue = value;
                return;
            }
            list.InsertArrayElementAtIndex(list.arraySize);
            SerializedProperty added = list.GetArrayElementAtIndex(list.arraySize - 1);
            added.FindPropertyRelative("type").intValue = (int)type;
            added.FindPropertyRelative("baseValue").doubleValue = value;
            added.FindPropertyRelative("min").doubleValue = 0d;
            added.FindPropertyRelative("max").doubleValue = float.MaxValue;
        }

        /// <summary>목록 크기를 맞추고 칸마다 값을 쓴다.</summary>
        /// <param name="list">목록 속성</param>
        /// <param name="count">새 크기</param>
        /// <param name="write">칸에 값을 쓰는 함수</param>
        private static void SetList(SerializedProperty list, int count, Action<SerializedProperty, int> write)
        {
            list.arraySize = count;
            for (int i = 0; i < count; i++) write(list.GetArrayElementAtIndex(i), i);
        }

        #endregion
    }
}
