using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SkillTree.Editor
{
    /// <summary>NodeData 에셋 생성/검색 헬퍼.</summary>
    public static class NodeDataEditorUtil
    {
        /// <summary>트리 에셋 옆의 "{트리에셋이름}_NodeData" 폴더 (없으면 생성).</summary>
        public static string EnsureDataFolder(SkillTreeAsset tree)
        {
            var treePath = AssetDatabase.GetAssetPath(tree);
            var parent = string.IsNullOrEmpty(treePath) ? "Assets" : Path.GetDirectoryName(treePath).Replace('\\', '/');
            var folderName = tree.name + "_NodeData";
            var folder = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(parent, folderName);
            return folder;
        }

        public static HashSet<string> AllNodeDataIds()
        {
            var set = new HashSet<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(NodeData)))
            {
                var d = AssetDatabase.LoadAssetAtPath<NodeData>(AssetDatabase.GUIDToAssetPath(guid));
                if (d != null && !string.IsNullOrEmpty(d.id)) set.Add(d.id);
            }
            return set;
        }

        /// <summary>
        /// 새 NodeData 에셋 생성. id는 파일 이름이며 프로젝트 내에서 겹치지 않게 조정된다.
        /// 값은 init에서 채울 것 — 에셋 생성(CreateAsset) 전에 적용되므로 저장 누락이 없다.
        /// </summary>
        public static NodeData Create(SkillTreeAsset tree, Type type, string baseName, NodeData copyFrom = null, Action<NodeData> init = null)
        {
            var existingIds = AllNodeDataIds();
            var folder = EnsureDataFolder(tree);
            string fileBase = SanitizeFileName(string.IsNullOrEmpty(baseName) ? "NodeData" : baseName);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{fileBase}.asset");
            for (int i = 1; existingIds.Contains(Path.GetFileNameWithoutExtension(path)); i++)
                path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{fileBase}_{i}.asset");

            var data = copyFrom != null ? UnityEngine.Object.Instantiate(copyFrom) : (NodeData)ScriptableObject.CreateInstance(type);
            data.id = Path.GetFileNameWithoutExtension(path);
            init?.Invoke(data);
            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssets();
            return data;
        }

        /// <summary>NodeData와 생성 가능한 모든 하위 클래스.</summary>
        public static List<Type> NodeDataTypes()
        {
            var list = new List<Type> { typeof(NodeData) };
            list.AddRange(TypeCache.GetTypesDerivedFrom<NodeData>().Where(t => !t.IsAbstract && !t.IsGenericType));
            return list;
        }

        static string SanitizeFileName(string s)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Trim();
        }
    }
}
