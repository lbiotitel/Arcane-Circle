using System;
using System.Collections.Generic;
using System.IO;
using Sim;
using UnityEngine;

namespace PvpStats
{
    // 묶음 폴더들을 밸런스 지문별로 모으고, 지문에 처음 나온 순서로 버전 번호를 붙인다
    public static class BatchPool
    {
        public const string VERSIONS_PATH = SimStore.BATCH_FOLDER + "/versions.json";

        /// <summary>폴더 아래 묶음 폴더를 이름 순으로 모두 읽는다.</summary>
        /// <param name="root">묶음들이 있는 폴더</param>
        /// <returns>묶음 목록</returns>
        public static List<PoolEntry> Scan(string root)
        {
            List<PoolEntry> entries = new List<PoolEntry>();
            if (!Directory.Exists(root))
            {
                return entries;
            }
            string[] folders = Directory.GetDirectories(root);
            Array.Sort(folders, StringComparer.Ordinal);
            foreach (string folder in folders)
            {
                int done = 0;
                foreach (string path in Directory.GetFiles(folder, "*.json"))
                {
                    done += Math.Max(0, SimStore.ReadProgress(path));
                }
                entries.Add(new PoolEntry(folder, BatchInfo.Load(BatchInfo.PathIn(folder)), done));
            }
            return entries;
        }

        /// <summary>지문이 같고 빼지 않은 묶음 폴더를 고른다.</summary>
        /// <param name="entries">묶음 목록</param>
        /// <param name="hash">밸런스 지문</param>
        /// <param name="excluded">뺀 묶음 이름</param>
        /// <returns>폴더 목록</returns>
        public static List<string> FoldersOf(IReadOnlyList<PoolEntry> entries, string hash, ICollection<string> excluded)
        {
            List<string> folders = new List<string>();
            foreach (PoolEntry entry in entries)
            {
                if (hash != "" && entry.Hash == hash && !excluded.Contains(entry.Name))
                {
                    folders.Add(entry.Folder);
                }
            }
            return folders;
        }

        /// <summary>아직 번호가 없는 지문에 묶음 시각 순으로 다음 번호를 붙인다.</summary>
        /// <param name="versions">버전 목록 (여기에 더한다)</param>
        /// <param name="entries">묶음 목록</param>
        /// <returns>새 버전을 더했는지</returns>
        public static bool Number(List<BalanceVersion> versions, IReadOnlyList<PoolEntry> entries)
        {
            List<PoolEntry> known = new List<PoolEntry>();
            foreach (PoolEntry entry in entries)
            {
                if (entry.Hash != "")
                {
                    known.Add(entry);
                }
            }
            known.Sort((a, b) => string.CompareOrdinal(a.Info.Time, b.Info.Time));
            bool added = false;
            foreach (PoolEntry entry in known)
            {
                if (Find(versions, entry.Hash) == null)
                {
                    int next = 1;
                    foreach (BalanceVersion version in versions)
                    {
                        next = Math.Max(next, version.Number + 1);
                    }
                    versions.Add(new BalanceVersion(entry.Hash, next, entry.Info.Time));
                    added = true;
                }
            }
            return added;
        }

        /// <summary>지문의 버전을 찾는다.</summary>
        /// <param name="versions">버전 목록</param>
        /// <param name="hash">밸런스 지문</param>
        /// <returns>버전, 없으면 null</returns>
        public static BalanceVersion Find(IReadOnlyList<BalanceVersion> versions, string hash)
        {
            foreach (BalanceVersion version in versions)
            {
                if (version.Hash == hash)
                {
                    return version;
                }
            }
            return null;
        }

        /// <summary>버전 목록 파일을 읽는다.</summary>
        /// <param name="path">파일 경로</param>
        /// <returns>버전 목록, 없거나 깨졌으면 빈 목록</returns>
        public static List<BalanceVersion> LoadVersions(string path)
        {
            if (!File.Exists(path))
            {
                return new List<BalanceVersion>();
            }
            try
            {
                VersionBook book = JsonUtility.FromJson<VersionBook>(File.ReadAllText(path));
                return book?.Versions ?? new List<BalanceVersion>();
            }
            catch (ArgumentException)
            {
                Debug.LogWarning($"[Sim] 밸런스 버전 파일을 읽지 못함: {path}");
                return new List<BalanceVersion>();
            }
        }

        /// <summary>버전 목록을 파일에 쓴다.</summary>
        /// <param name="path">파일 경로</param>
        /// <param name="versions">버전 목록</param>
        public static void SaveVersions(string path, List<BalanceVersion> versions)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            File.WriteAllText(path, JsonUtility.ToJson(new VersionBook(versions), true));
        }

        // 버전 목록 파일 모양
        [Serializable]
        private class VersionBook
        {
            [SerializeField] private List<BalanceVersion> versions;

            public List<BalanceVersion> Versions => versions;

            /// <summary>저장할 버전 목록을 담는다.</summary>
            /// <param name="versions">버전 목록</param>
            public VersionBook(List<BalanceVersion> versions)
            {
                this.versions = versions;
            }
        }
    }
}
