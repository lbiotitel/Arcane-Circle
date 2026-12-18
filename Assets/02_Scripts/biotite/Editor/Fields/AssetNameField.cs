using UnityEditor;
using UnityEngine;

namespace EditorTools
{
    // 에셋 이름 입력칸과 이름 변경 버튼, .meta와 GUID를 유지한 채 이름을 바꾼다
    public class AssetNameField
    {
        private Object target;   // 지금 입력칸이 보여주는 에셋
        private string draft;    // 입력 중인 새 이름

        /// <summary>asset의 이름 입력칸과 이름 변경 버튼을 그린다.</summary>
        /// <param name="asset">이름을 바꿀 에셋</param>
        public void Draw(Object asset)
        {
            if (asset != target)
            {
                target = asset;
                draft = asset != null ? asset.name : string.Empty;
            }
            if (asset == null)
            {
                return;
            }
            EditorGUILayout.BeginHorizontal();
            draft = EditorGUILayout.TextField(draft);
            using (new EditorGUI.DisabledScope(draft == asset.name))
            {
                if (GUILayout.Button("이름 변경", GUILayout.Width(70f)))
                {
                    Rename(asset);
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>입력한 이름으로 에셋 이름을 바꾸고 실패하면 이유를 알린다.</summary>
        /// <param name="asset">이름을 바꿀 에셋</param>
        private void Rename(Object asset)
        {
            string error = string.IsNullOrWhiteSpace(draft)
                ? "이름이 비어 있습니다."
                : AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(asset), draft.Trim());
            if (!string.IsNullOrEmpty(error))
            {
                EditorUtility.DisplayDialog("이름 변경 실패", error, "확인");
            }
            draft = asset.name;
            GUI.FocusControl(null);
        }
    }
}
