using System;
using System.IO;
using UnityEngine;

namespace PvpStats
{
    // 시뮬 묶음(또는 빌드) 하나의 성향·런 수·시각·밸런스 지문·커밋, 묶음 폴더의 batch.info에 저장한다
    [Serializable]
    public class BatchInfo
    {
        public const string FILE_NAME = "batch.info";

        [SerializeField] private string styles;
        [SerializeField] private int runs;
        [SerializeField] private string time;          // 로컬 "yyyy-MM-dd HH:mm"
        [SerializeField] private string balanceHash;   // 비면 지문 모름
        [SerializeField] private string commit;

        public string Styles => styles;
        public int Runs => runs;
        public string Time => time;
        public string BalanceHash => balanceHash;
        public string Commit => commit;

        /// <summary>묶음 정보를 담는다.</summary>
        /// <param name="styles">성향 (+로 이음)</param>
        /// <param name="runs">돌릴 런 수</param>
        /// <param name="time">시각</param>
        /// <param name="balanceHash">밸런스 지문</param>
        /// <param name="commit">git 커밋</param>
        public BatchInfo(string styles, int runs, string time, string balanceHash, string commit)
        {
            this.styles = styles;
            this.runs = runs;
            this.time = time;
            this.balanceHash = balanceHash;
            this.commit = commit;
        }

        /// <summary>묶음 폴더 안 정보 파일 경로를 준다.</summary>
        /// <param name="folder">묶음 폴더</param>
        /// <returns>정보 파일 경로</returns>
        public static string PathIn(string folder)
        {
            return Path.Combine(folder, FILE_NAME);
        }

        /// <summary>정보를 파일에 쓴다.</summary>
        /// <param name="path">정보 파일 경로</param>
        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            File.WriteAllText(path, JsonUtility.ToJson(this, true));
        }

        /// <summary>정보 파일을 읽는다.</summary>
        /// <param name="path">정보 파일 경로</param>
        /// <returns>정보, 없거나 깨졌으면 null</returns>
        public static BatchInfo Load(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }
            try
            {
                return JsonUtility.FromJson<BatchInfo>(File.ReadAllText(path));
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
