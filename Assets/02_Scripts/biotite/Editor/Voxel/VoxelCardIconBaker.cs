using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace EditorTools.Voxel
{
    // 카드의 복셀 모형을 투명 바탕으로 찍어 스프라이트로 저장하고 카드 그림에 연결한다
    public static class VoxelCardIconBaker
    {
        private const string PARENT_FOLDER = "Assets/06_Art/Sprites";
        private const string ICON_FOLDER = "CardIcons";
        private const string ICON_ROOT = PARENT_FOLDER + "/" + ICON_FOLDER;

        private const int MODEL_LEVEL = 3;    // 카드 그림에 쓸 모형 레벨
        private const int ICON_SIZE = 256;    // 저장 크기 (픽셀)
        private const int SUPER_SAMPLE = 4;   // 크게 찍어 줄이는 배율
        private const int SHOT_SIZE = ICON_SIZE * SUPER_SAMPLE;

        private const float MARGIN = 1.04f;            // 모형 둘레 여백 배율
        private const float CAMERA_DISTANCE = 10f;     // 카메라와 모형 거리 (m)
        private static readonly Quaternion cameraRotation = Quaternion.Euler(33f, 28f, 0f);   // 뒤 왼쪽 위에서 내려다봄

        /// <summary>모형이 있는 모든 카드의 그림을 찍어 연결한다.</summary>
        /// <returns>찍은 장수</returns>
        public static int BakeAll()
        {
            if (!AssetDatabase.IsValidFolder(ICON_ROOT)) AssetDatabase.CreateFolder(PARENT_FOLDER, ICON_FOLDER);
            List<WagonPartData> cards = FindCards();
            PreviewRenderUtility preview = new PreviewRenderUtility();
            RenderTexture target = new RenderTexture(SHOT_SIZE, SHOT_SIZE, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                SetupStage(preview);
                foreach (WagonPartData card in cards) File.WriteAllBytes(IconPath(card), Shoot(preview, target, card.GetModel(MODEL_LEVEL)));
            }
            finally
            {
                preview.Cleanup();
                target.Release();
                Object.DestroyImmediate(target);
            }
            foreach (WagonPartData card in cards) LinkIcon(card, ImportSprite(IconPath(card)));
            return cards.Count;
        }

        /// <summary>복셀 모형이 있는 카드를 모은다.</summary>
        /// <returns>카드 목록</returns>
        private static List<WagonPartData> FindCards()
        {
            List<WagonPartData> cards = new List<WagonPartData>();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData"))
            {
                WagonPartData card = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                if (card != null && card.GetModel(MODEL_LEVEL) != null) cards.Add(card);
            }
            return cards;
        }

        /// <summary>카드 그림의 저장 경로를 만든다.</summary>
        /// <param name="card">카드</param>
        /// <returns>PNG 경로</returns>
        private static string IconPath(WagonPartData card)
        {
            return $"{ICON_ROOT}/{card.Id}.png";
        }

        /// <summary>촬영 카메라와 조명을 맞춘다.</summary>
        /// <param name="preview">촬영 무대</param>
        private static void SetupStage(PreviewRenderUtility preview)
        {
            Camera camera = preview.camera;
            camera.orthographic = true;
            camera.allowHDR = false;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = CAMERA_DISTANCE * 5f;
            camera.transform.rotation = cameraRotation;
            preview.ambientColor = new Color(0.5f, 0.5f, 0.55f);
            preview.lights[0].intensity = 1.3f;
            preview.lights[0].color = new Color(1f, 0.96f, 0.88f);
            preview.lights[0].transform.rotation = Quaternion.Euler(48f, 5f, 0f);
            preview.lights[1].intensity = 0.35f;
            preview.lights[1].transform.rotation = Quaternion.Euler(20f, 80f, 0f);
        }

        /// <summary>모형 하나를 화면에 꽉 차게 찍어 투명 바탕 PNG로 만든다.</summary>
        /// <param name="preview">촬영 무대</param>
        /// <param name="target">그릴 텍스처</param>
        /// <param name="prefab">모형 프리팹</param>
        /// <returns>PNG 내용</returns>
        private static byte[] Shoot(PreviewRenderUtility preview, RenderTexture target, GameObject prefab)
        {
            GameObject model = preview.InstantiatePrefabInScene(prefab);
            model.transform.position = Vector3.zero;
            FrameModel(preview.camera, model);
            Color32[] onBlack = Capture(preview, target, Color.black);
            Color32[] onWhite = Capture(preview, target, Color.white);
            Object.DestroyImmediate(model);
            Texture2D icon = new Texture2D(ICON_SIZE, ICON_SIZE, TextureFormat.RGBA32, false);
            icon.SetPixels32(Compose(onBlack, onWhite));
            byte[] png = icon.EncodeToPNG();
            Object.DestroyImmediate(icon);
            return png;
        }

        /// <summary>모형의 모든 꼭짓점이 들어오게 카메라 위치와 크기를 맞춘다.</summary>
        /// <param name="camera">촬영 카메라</param>
        /// <param name="model">찍을 모형</param>
        private static void FrameModel(Camera camera, GameObject model)
        {
            Quaternion toCamera = Quaternion.Inverse(cameraRotation);
            Vector2 min = Vector2.positiveInfinity;
            Vector2 max = Vector2.negativeInfinity;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
                foreach (Vector3 vertex in filter.sharedMesh.vertices)
                {
                    Vector2 point = toCamera * filter.transform.TransformPoint(vertex);
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            Vector2 center = (min + max) * 0.5f;
            Vector2 size = max - min;
            camera.orthographicSize = Mathf.Max(size.x, size.y) * 0.5f * MARGIN;
            camera.transform.position = cameraRotation * new Vector3(center.x, center.y, -CAMERA_DISTANCE);
        }

        /// <summary>바탕색을 깔고 한 장 찍어 픽셀을 읽는다.</summary>
        /// <param name="preview">촬영 무대</param>
        /// <param name="target">그릴 텍스처</param>
        /// <param name="background">바탕색</param>
        /// <returns>찍은 픽셀</returns>
        private static Color32[] Capture(PreviewRenderUtility preview, RenderTexture target, Color background)
        {
            preview.BeginPreview(new Rect(0f, 0f, SHOT_SIZE, SHOT_SIZE), GUIStyle.none);
            preview.camera.clearFlags = CameraClearFlags.SolidColor;
            preview.camera.backgroundColor = background;
            preview.camera.targetTexture = target;
            preview.Render(true, false);
            preview.EndPreview();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            Texture2D shot = new Texture2D(SHOT_SIZE, SHOT_SIZE, TextureFormat.RGBA32, false);
            shot.ReadPixels(new Rect(0f, 0f, SHOT_SIZE, SHOT_SIZE), 0, 0);
            RenderTexture.active = previous;
            Color32[] pixels = shot.GetPixels32();
            Object.DestroyImmediate(shot);
            return pixels;
        }

        /// <summary>검은·흰 바탕 두 장의 차이로 투명도를 구하고 평균 내어 줄인다.</summary>
        /// <param name="onBlack">검은 바탕 픽셀</param>
        /// <param name="onWhite">흰 바탕 픽셀</param>
        /// <returns>저장 크기 픽셀</returns>
        private static Color32[] Compose(Color32[] onBlack, Color32[] onWhite)
        {
            Color32[] result = new Color32[ICON_SIZE * ICON_SIZE];
            for (int i = 0; i < result.Length; i++)
            {
                Vector3 sum = Vector3.zero;
                float alpha = 0f;
                for (int s = 0; s < SUPER_SAMPLE * SUPER_SAMPLE; s++)
                {
                    int x = i % ICON_SIZE * SUPER_SAMPLE + s % SUPER_SAMPLE;
                    int y = i / ICON_SIZE * SUPER_SAMPLE + s / SUPER_SAMPLE;
                    Color32 black = onBlack[y * SHOT_SIZE + x];
                    sum += new Vector3(black.r, black.g, black.b);
                    alpha += 1f - Mathf.Clamp01((onWhite[y * SHOT_SIZE + x].g - black.g) / 255f);
                }
                if (alpha <= 0.01f) continue;   // 빈 바탕은 투명으로 둔다
                Vector3 color = Vector3.Min(sum / alpha, Vector3.one * 255f);
                result[i] = new Color32((byte)color.x, (byte)color.y, (byte)color.z, (byte)(alpha / (SUPER_SAMPLE * SUPER_SAMPLE) * 255f));
            }
            return result;
        }

        /// <summary>PNG를 스프라이트로 가져온다.</summary>
        /// <param name="path">PNG 경로</param>
        /// <returns>가져온 스프라이트</returns>
        private static Sprite ImportSprite(string path)
        {
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;   // 작게 그려도 지글거리지 않게
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>카드 그림을 스프라이트로 바꾼다.</summary>
        /// <param name="card">카드</param>
        /// <param name="sprite">새 그림</param>
        private static void LinkIcon(WagonPartData card, Sprite sprite)
        {
            SerializedObject serialized = new SerializedObject(card);
            serialized.FindProperty("icon").objectReferenceValue = sprite;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
