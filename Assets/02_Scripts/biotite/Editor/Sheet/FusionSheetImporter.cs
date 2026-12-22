using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace EditorTools.PieceSheet
{
    // 합체 조합 시트 CSV로 합체 목록(FusionTable)을 다시 채운다 (기물은 이름으로 찾는다)
    public static class FusionSheetImporter
    {
        private const string CSV_PATH = "Assets/04_Data/FusionSheet.csv";
        private const string TABLE_PATH = "Assets/05_ScriptableObjects/Run/FusionTable.asset";
        private const string PIECE_FOLDER = "Assets/05_ScriptableObjects/Pieces";

        private static readonly string[] materialColumns = { "재료 1", "재료 2", "재료 3" };

        /// <summary>합체 조합 CSV를 읽어 합체 목록을 시트 내용으로 바꾼다.</summary>
        [MenuItem("Tools/Arcane Circle/Import Fusion Sheet")]
        public static void Import()
        {
            List<string> warnings = new List<string>();
            Dictionary<string, WagonPartData> pieces = LoadByName(warnings);
            List<List<string>> rows = PieceSheetRow.ReadCsv(File.ReadAllText(CSV_PATH));
            List<string> header = rows[0];
            int resultColumn = header.IndexOf("결과");
            List<FusionRecipe> recipes = new List<FusionRecipe>();
            for (int i = 1; i < rows.Count; i++)
            {
                List<string> cells = rows[i];
                string resultName = Cell(cells, resultColumn);
                if (resultName.Length == 0) continue;
                List<WagonPartData> materials = new List<WagonPartData>();
                bool ok = Find(pieces, resultName, warnings, out WagonPartData result);
                foreach (string column in materialColumns)
                {
                    string name = Cell(cells, header.IndexOf(column));
                    if (name.Length == 0) continue;
                    ok &= Find(pieces, name, warnings, out WagonPartData material);
                    materials.Add(material);
                }
                if (ok && materials.Count >= 2) recipes.Add(new FusionRecipe(materials, result));
            }
            FusionTable table = AssetDatabase.LoadAssetAtPath<FusionTable>(TABLE_PATH);
            SerializedObject serialized = new SerializedObject(table);
            SerializedProperty list = serialized.FindProperty("recipes");
            list.ClearArray();
            for (int i = 0; i < recipes.Count; i++)
            {
                list.InsertArrayElementAtIndex(i);
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                SerializedProperty materials = item.FindPropertyRelative("materials");
                materials.ClearArray();
                for (int m = 0; m < recipes[i].Materials.Count; m++)
                {
                    materials.InsertArrayElementAtIndex(m);
                    materials.GetArrayElementAtIndex(m).objectReferenceValue = recipes[i].Materials[m];
                }
                item.FindPropertyRelative("result").objectReferenceValue = recipes[i].Result;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"[FusionSheet] 합체 {recipes.Count}개");
            foreach (string warning in warnings) Debug.LogWarning($"[FusionSheet] {warning}");
        }

        /// <summary>상점에 나오는 기물을 이름마다 모은다 (이름이 겹치면 알린다).</summary>
        /// <param name="warnings">경고를 담을 목록</param>
        /// <returns>이름 → 피스 데이터</returns>
        private static Dictionary<string, WagonPartData> LoadByName(List<string> warnings)
        {
            Dictionary<string, WagonPartData> pieces = new Dictionary<string, WagonPartData>();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData", new[] { PIECE_FOLDER }))
            {
                WagonPartData piece = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece == null || piece.IsShopExcluded) continue;
                if (pieces.ContainsKey(piece.DisplayName)) warnings.Add($"이름이 겹침: {piece.DisplayName} ({pieces[piece.DisplayName].Id}, {piece.Id})");
                else pieces[piece.DisplayName] = piece;
            }
            return pieces;
        }

        /// <summary>이름으로 기물을 찾고 없으면 알린다.</summary>
        /// <param name="pieces">이름 → 피스 데이터</param>
        /// <param name="name">기물 이름</param>
        /// <param name="warnings">경고를 담을 목록</param>
        /// <param name="piece">찾은 기물, 없으면 null</param>
        /// <returns>찾았는지</returns>
        private static bool Find(Dictionary<string, WagonPartData> pieces, string name, List<string> warnings, out WagonPartData piece)
        {
            if (pieces.TryGetValue(name, out piece)) return true;
            warnings.Add($"기물을 못 찾음: {name}");
            return false;
        }

        /// <summary>칸 글을 앞뒤 공백 없이 읽는다.</summary>
        /// <param name="cells">한 줄의 칸</param>
        /// <param name="index">칸 번호, 없으면 -1</param>
        /// <returns>글, 없으면 빈 글</returns>
        private static string Cell(List<string> cells, int index)
        {
            return index >= 0 && index < cells.Count ? cells[index].Trim() : string.Empty;
        }
    }
}
