using Breakables;
using UnityEditor;
using UnityEngine;

namespace BreakableEditor
{
    // Inspector 미리보기 칸과 프로젝트 창 썸네일에 대상 프리팹의 모습을 보여준다
    [CustomEditor(typeof(BreakableObjectData))]
    public class BreakableObjectDataEditor : Editor
    {
        private Editor prefabEditor;     // 프리팹 기본 3D 미리보기를 빌려 쓰는 에디터
        private GameObject previewPrefab;   // prefabEditor를 만든 프리팹

        private GameObject Prefab => ((BreakableObjectData)target).Prefab;

        /// <summary>기본 인스펙터를 그리고 프리팹이 바뀌면 레이어를 BreakableObject로 맞춘다.</summary>
        public override void OnInspectorGUI()
        {
            GameObject before = Prefab;
            DrawDefaultInspector();
            if (Prefab != null && Prefab != before) ApplyLayer(Prefab);
        }

        /// <summary>프리팹과 자식 전부의 레이어를 BreakableObject로 바꿔 저장한다.</summary>
        /// <param name="prefab">바꿀 프리팹 에셋</param>
        private static void ApplyLayer(GameObject prefab)
        {
            int layer = LayerMask.NameToLayer(Defines.Layer.BREAKABLE_OBJECT);
            if (layer < 0) return;
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>프리팹이 있을 때만 미리보기 칸을 연다.</summary>
        /// <returns>미리보기를 그릴지</returns>
        public override bool HasPreviewGUI()
        {
            return Prefab != null;
        }

        /// <summary>프리팹 미리보기를 그린다 (드래그로 회전, 휠로 확대).</summary>
        /// <param name="r">그릴 영역</param>
        /// <param name="background">배경 스타일</param>
        public override void OnInteractivePreviewGUI(Rect r, GUIStyle background)
        {
            SyncPrefabEditor();
            if (prefabEditor != null)
            {
                prefabEditor.OnInteractivePreviewGUI(r, background);
            }
        }

        /// <summary>프로젝트 창 썸네일을 프리팹 모습으로 만든다.</summary>
        /// <param name="assetPath">에셋 경로</param>
        /// <param name="subAssets">하위 에셋</param>
        /// <param name="width">썸네일 너비</param>
        /// <param name="height">썸네일 높이</param>
        /// <returns>썸네일, 프리팹이 없거나 아직 준비 안 됐으면 null</returns>
        public override Texture2D RenderStaticPreview(string assetPath, Object[] subAssets, int width, int height)
        {
            if (Prefab == null)
            {
                return null;
            }
            Texture2D preview = AssetPreview.GetAssetPreview(Prefab);
            if (preview == null)
            {
                return null;
            }
            Texture2D thumbnail = new Texture2D(width, height);
            EditorUtility.CopySerialized(preview, thumbnail);
            return thumbnail;
        }

        /// <summary>빌려 쓴 프리팹 에디터를 정리한다.</summary>
        private void OnDisable()
        {
            DestroyPrefabEditor();
        }

        /// <summary>프리팹이 바뀌었으면 프리팹 에디터를 새로 만든다.</summary>
        private void SyncPrefabEditor()
        {
            if (Prefab == previewPrefab && prefabEditor != null)
            {
                return;
            }
            DestroyPrefabEditor();
            previewPrefab = Prefab;
            if (previewPrefab != null)
            {
                prefabEditor = CreateEditor(previewPrefab);
            }
        }

        /// <summary>프리팹 에디터를 지운다.</summary>
        private void DestroyPrefabEditor()
        {
            if (prefabEditor != null)
            {
                DestroyImmediate(prefabEditor);
            }
            prefabEditor = null;
            previewPrefab = null;
        }
    }
}
