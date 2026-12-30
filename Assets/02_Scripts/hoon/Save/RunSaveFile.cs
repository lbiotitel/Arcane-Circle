using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace RunSaving
{
    // 저장 파일 하나: 첫 줄은 이 PC의 서명, 나머지는 JSON이고, 바로 전 파일을 .bak으로 남긴다
    public class RunSaveFile
    {
        private const string KEY = "ArcaneCircle.RunSave.7f3c1e";   // PC 고유 번호와 합쳐 서명 열쇠로 쓴다

        private readonly string path;
        private string BackupPath => path + ".bak";

        /// <summary>파일 경로를 받는다.</summary>
        /// <param name="path">저장 파일 경로</param>
        public RunSaveFile(string path)
        {
            this.path = path;
        }

        /// <summary>임시 파일에 다 쓴 뒤 바꿔 넣는다 (쓰다가 꺼져도 앞 파일이 남는다, 실패해도 게임은 계속된다).</summary>
        /// <param name="save">저장할 도전</param>
        public void Write(RunSave save)
        {
            string json = JsonUtility.ToJson(save);
            string temporary = path + ".tmp";
            try
            {
                File.WriteAllText(temporary, Sign(json) + "\n" + json);
                if (File.Exists(path))
                {
                    File.Replace(temporary, path, BackupPath);
                }
                else
                {
                    File.Move(temporary, path);
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Save] 저장하지 못함: " + e.Message);
            }
        }

        /// <summary>저장한 도전을 읽고, 깨졌거나 고쳐졌으면 바로 전 파일을 읽는다.</summary>
        /// <returns>저장한 도전, 쓸 수 있는 것이 없으면 null</returns>
        public RunSave Read()
        {
            return Read(path) ?? Read(BackupPath);
        }

        /// <summary>저장 파일과 바로 전 파일을 지운다.</summary>
        public void Delete()
        {
            try
            {
                File.Delete(path);
                File.Delete(BackupPath);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Save] 저장 파일을 지우지 못함: " + e.Message);
            }
        }

        /// <summary>파일 하나를 읽고 서명과 게임 버전을 확인한다.</summary>
        /// <param name="file">파일 경로</param>
        /// <returns>저장한 도전, 없거나 쓸 수 없으면 null</returns>
        private static RunSave Read(string file)
        {
            try
            {
                string[] parts = File.Exists(file) ? File.ReadAllText(file).Split(new[] { '\n' }, 2) : new string[0];
                if (parts.Length < 2 || parts[0] != Sign(parts[1]))
                {
                    return null;
                }
                RunSave save = JsonUtility.FromJson<RunSave>(parts[1]);
                return save.Version == Application.version ? save : null;   // 기물이 바뀌었을 수 있는 옛 버전은 이어하지 않는다
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Debug.LogWarning("[Save] 저장 파일을 읽지 못함: " + e.Message);
                return null;
            }
        }

        /// <summary>이 PC에서만 맞는 서명을 만든다.</summary>
        /// <param name="json">서명할 글</param>
        /// <returns>서명</returns>
        private static string Sign(string json)
        {
            using (HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(KEY + SystemInfo.deviceUniqueIdentifier)))
            {
                return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(json)));
            }
        }
    }
}
