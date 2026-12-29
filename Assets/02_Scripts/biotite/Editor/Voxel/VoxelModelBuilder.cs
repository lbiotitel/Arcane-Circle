using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace EditorTools.Voxel
{
    // 04_Data/Voxel의 복셀 모형 텍스트를 레벨별 메시·프리팹으로 굽고 기물의 레벨 모형에 연결한다, 배경 소품은 메시만 굽는다
    public static class VoxelModelBuilder
    {
        private const string DATA_ROOT = "Assets/04_Data/Voxel";
        private const string PALETTE_PATH = DATA_ROOT + "/palette.txt";
        private const string MESH_ROOT = "Assets/06_Art/Models/Voxel";
        private const string PREFAB_ROOT = "Assets/03_Prefabs/Wagon";
        private const string TEXTURE_PATH = "Assets/06_Art/Textures/Voxel/VoxelPalette.png";
        private const string EMISSION_PATH = "Assets/06_Art/Textures/Voxel/VoxelPaletteEmission.png";
        private const string MATERIAL_PATH = "Assets/06_Art/Materials/Voxel.mat";

        private const string PROP_DATA_ROOT = "Assets/04_Data/VoxelProps";
        private const string PROP_PALETTE_PATH = PROP_DATA_ROOT + "/palette.txt";
        private const string PROP_MESH_ROOT = "Assets/06_Art/Models/VoxelProps";
        private const string PROP_TEXTURE_PATH = "Assets/06_Art/Textures/Voxel/VoxelPropPalette.png";
        private const string PROP_EMISSION_PATH = "Assets/06_Art/Textures/Voxel/VoxelPropPaletteEmission.png";
        private const string PROP_MATERIAL_PATH = "Assets/06_Art/Materials/VoxelProp.mat";
        private static readonly Color propTint = new Color(0.86f, 0.86f, 0.88f);   // 성이 돋보이게 배경을 살짝 어둡게 하는 색

        private const int LEVEL_COUNT = 5;
        private const float VOXEL_SIZE = CastleGrid.CELL_SIZE / 12f;   // 격자 한 칸에 복셀 12개

        #region 모형 굽기

        /// <summary>모든 복셀 모형을 다시 굽는다.</summary>
        [MenuItem("Tools/Arcane Circle/Voxel/Bake All Models")]
        public static void BakeAll()
        {
            VoxelPalette palette = VoxelPalette.Parse(File.ReadAllText(PALETTE_PATH));
            Material material = BakeMaterial(palette, TEXTURE_PATH, EMISSION_PATH, MATERIAL_PATH, Color.white);
            int count = 0;
            foreach (string path in Directory.GetFiles(DATA_ROOT, "*.txt", SearchOption.AllDirectories))
            {
                string assetPath = path.Replace('\\', '/');
                if (assetPath == PALETTE_PATH) continue;
                BakeModel(assetPath, palette, material);
                count++;
            }
            int icons = VoxelPieceIconBaker.BakeAll();
            VoxelPieceIconBaker.BakeBlocks();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Voxel] 모형 {count}개를 굽고 기물 그림 {icons}장을 찍었다");
        }

        /// <summary>배경 소품만 다시 굽는다, 기물 모형과 팔레트는 건드리지 않는다.</summary>
        [MenuItem("Tools/Arcane Circle/Voxel/Bake Props")]
        public static void BakeProps()
        {
            VoxelPalette palette = VoxelPalette.Parse(File.ReadAllText(PROP_PALETTE_PATH));
            BakeMaterial(palette, PROP_TEXTURE_PATH, PROP_EMISSION_PATH, PROP_MATERIAL_PATH, propTint);
            int count = 0;
            foreach (string path in Directory.GetFiles(PROP_DATA_ROOT, "*.txt", SearchOption.AllDirectories))
            {
                string assetPath = path.Replace('\\', '/');
                if (assetPath == PROP_PALETTE_PATH) continue;
                BakeProp(assetPath, palette);
                count++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Voxel] 배경 소품 {count}개를 구웠다");
        }

        /// <summary>배경 소품 파일 하나를 바닥 가운데가 원점인 메시로 굽는다.</summary>
        /// <param name="path">소품 텍스트 경로</param>
        /// <param name="palette">배경 팔레트</param>
        private static void BakeProp(string path, VoxelPalette palette)
        {
            VoxelModelFile file = VoxelModelFile.Parse(File.ReadAllText(path), palette);
            string folder = Path.GetDirectoryName(path).Replace('\\', '/').Substring(PROP_DATA_ROOT.Length);
            Vector3 origin = new Vector3(file.Size.x * 0.5f, 0f, file.Size.z * 0.5f);
            Mesh mesh = VoxelMesher.BuildMerged(file.Rasterize(1, false), palette, origin, VOXEL_SIZE, Path.GetFileNameWithoutExtension(path));
            SaveMesh(mesh, PROP_MESH_ROOT + folder);
        }

        /// <summary>모형 파일 하나를 레벨마다(levels 1이면 하나만) 메시·프리팹으로 굽고 기물에 연결한다.</summary>
        /// <param name="path">모형 텍스트 경로</param>
        /// <param name="palette">팔레트</param>
        /// <param name="material">복셀 재질</param>
        private static void BakeModel(string path, VoxelPalette palette, Material material)
        {
            VoxelModelFile file = VoxelModelFile.Parse(File.ReadAllText(path), palette);
            string folder = Path.GetDirectoryName(path).Replace('\\', '/').Substring(DATA_ROOT.Length);
            string name = Path.GetFileNameWithoutExtension(path);
            Vector3 bodyOrigin = new Vector3(file.Size.x * 0.5f, 0f, file.Size.z * 0.5f);
            List<GameObject> prefabs = new List<GameObject>();
            int levelCount = file.Levels > 0 ? file.Levels : LEVEL_COUNT;
            for (int level = 1; level <= levelCount; level++)
            {
                string levelName = levelCount == 1 ? name : $"{name}_Lv{level}";
                GameObject root = new GameObject(levelName);
                AddMesh(root, SaveMesh(VoxelMesher.Build(file.Rasterize(level, false), palette, bodyOrigin, VOXEL_SIZE, levelName), MESH_ROOT + folder), material);
                if (file.HasHead)
                {
                    GameObject head = new GameObject("Head");
                    head.transform.SetParent(root.transform, false);
                    Vector3 pivot = file.HeadPivotAt(level);
                    head.transform.localPosition = (pivot - bodyOrigin) * VOXEL_SIZE;
                    AddMesh(head, SaveMesh(VoxelMesher.Build(file.Rasterize(level, true), palette, pivot, VOXEL_SIZE, levelName + "_Head"), MESH_ROOT + folder), material);
                    Transform muzzle = new GameObject("Muzzle").transform;
                    muzzle.SetParent(head.transform, false);
                    muzzle.localPosition = (file.MuzzleAt(level) - pivot) * VOXEL_SIZE;
                    Dictionary<string, Transform> parts = new Dictionary<string, Transform> { { VoxelModelFile.HEAD, head.transform } };
                    foreach ((string partName, Vector3 partPivot) in file.Parts)
                    {
                        GameObject part = new GameObject(partName);
                        part.transform.SetParent(head.transform, false);
                        part.transform.localPosition = (partPivot - pivot) * VOXEL_SIZE;
                        AddMesh(part, SaveMesh(VoxelMesher.Build(file.Rasterize(level, true, partName), palette, partPivot, VOXEL_SIZE, $"{levelName}_Head_{partName}"), MESH_ROOT + folder), material);
                        parts.Add(partName, part.transform);
                    }
                    AddMotion(root, file, parts);
                }
                prefabs.Add(PrefabUtility.SaveAsPrefabAsset(root, EnsureFolder(PREFAB_ROOT + folder) + $"/{levelName}.prefab"));
                Object.DestroyImmediate(root);
            }
            if (!string.IsNullOrEmpty(file.PieceId)) LinkPiece(file.PieceId, prefabs);
        }

        /// <summary>모형에 적힌 동작이 있으면 발사 동작을 붙인다.</summary>
        /// <param name="root">모형 루트</param>
        /// <param name="file">모형 파일</param>
        /// <param name="parts">부위 이름별 오브젝트</param>
        private static void AddMotion(GameObject root, VoxelModelFile file, Dictionary<string, Transform> parts)
        {
            if (file.Moves.Count == 0) return;
            List<PartMove> moves = new List<PartMove>();
            foreach ((string part, EPartMotion motion, float amount, Vector3 axis) in file.Moves)
                moves.Add(new PartMove(parts[part], part == VoxelModelFile.HEAD, motion, axis, motion == EPartMotion.Slide ? amount * VOXEL_SIZE : amount));
            root.AddComponent<TurretMotion>().SetMoves(moves);
        }

        /// <summary>오브젝트에 메시 필터와 렌더러를 붙인다.</summary>
        /// <param name="target">붙일 오브젝트</param>
        /// <param name="mesh">메시</param>
        /// <param name="material">재질</param>
        private static void AddMesh(GameObject target, Mesh mesh, Material material)
        {
            target.AddComponent<MeshFilter>().sharedMesh = mesh;
            target.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        #endregion

        #region 에셋 저장

        /// <summary>메시를 에셋으로 저장한다 (이미 있으면 내용만 바꿔 GUID를 유지).</summary>
        /// <param name="mesh">저장할 메시</param>
        /// <param name="folder">저장 폴더</param>
        /// <returns>저장된 메시 에셋</returns>
        private static Mesh SaveMesh(Mesh mesh, string folder)
        {
            string path = EnsureFolder(folder) + $"/{mesh.name}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            existing.Clear();   // CopySerialized는 화면용 데이터를 갱신하지 않아 내용을 직접 다시 넣는다
            existing.indexFormat = mesh.indexFormat;
            existing.vertices = mesh.vertices;
            existing.normals = mesh.normals;
            existing.uv = mesh.uv;
            existing.triangles = mesh.triangles;
            existing.RecalculateBounds();
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        /// <summary>팔레트 텍스처 두 장(색·발광)과 URP Lit 재질을 만들거나 갱신한다.</summary>
        /// <param name="palette">팔레트</param>
        /// <param name="texturePath">색 텍스처 경로</param>
        /// <param name="emissionPath">발광 텍스처 경로</param>
        /// <param name="materialPath">재질 경로</param>
        /// <param name="tint">재질 전체에 곱할 색</param>
        /// <returns>복셀 재질</returns>
        private static Material BakeMaterial(VoxelPalette palette, string texturePath, string emissionPath, string materialPath, Color tint)
        {
            Texture2D baseMap = SaveTexture(palette.CreateTexture(false), texturePath);
            Texture2D emissionMap = SaveTexture(palette.CreateTexture(true), emissionPath);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", baseMap);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", 0f);
            material.SetTexture("_EmissionMap", emissionMap);
            material.SetColor("_EmissionColor", Color.white * 1.5f);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>텍스처를 PNG로 쓰고 점 필터·무압축으로 가져온다.</summary>
        /// <param name="texture">저장할 텍스처</param>
        /// <param name="path">PNG 경로</param>
        /// <returns>가져온 텍스처 에셋</returns>
        private static Texture2D SaveTexture(Texture2D texture, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>id가 같은 기물의 레벨 모형 목록을 프리팹으로 채운다.</summary>
        /// <param name="pieceId">기물 id</param>
        /// <param name="prefabs">레벨 순서 프리팹</param>
        private static void LinkPiece(string pieceId, List<GameObject> prefabs)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData"))
            {
                WagonPartData piece = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece == null || piece.Id != pieceId) continue;
                SerializedObject serialized = new SerializedObject(piece);
                SerializedProperty list = serialized.FindProperty("levelModels");
                list.arraySize = prefabs.Count;
                for (int i = 0; i < prefabs.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return;
            }
            Debug.Log($"[Voxel] 기물 '{pieceId}'가 아직 없어 연결하지 않았다");
        }

        /// <summary>경로의 폴더가 없으면 AssetDatabase로 차례로 만든다.</summary>
        /// <param name="folder">Assets로 시작하는 폴더 경로</param>
        /// <returns>같은 폴더 경로</returns>
        private static string EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return folder;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
            return folder;
        }

        #endregion
    }
}
