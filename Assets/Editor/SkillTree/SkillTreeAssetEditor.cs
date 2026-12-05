using UnityEditor;
using UnityEngine;

namespace SkillTree.Editor
{
    [CustomEditor(typeof(SkillTreeAsset))]
    public class SkillTreeAssetEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var asset = (SkillTreeAsset)target;
            if (GUILayout.Button("Open Skill Tree Editor", GUILayout.Height(30)))
                SkillTreeEditorWindow.Open(asset);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Nodes: {asset.nodes.Count}   Connections: {asset.connections.Count}", EditorStyles.miniLabel);
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }
}
