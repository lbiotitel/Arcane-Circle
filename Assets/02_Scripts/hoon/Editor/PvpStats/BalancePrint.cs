using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace PvpStats
{
    // 밸런스 데이터 에셋(기물·종족·합체표 등) 파일을 합친 지문과 지금 git 커밋을 낸다
    public static class BalancePrint
    {
        public const string DATA_FOLDER = "Assets/05_ScriptableObjects";
        public const string BUILD_PRINT_PATH = "Builds/SimBuild/balance.info";   // 시뮬 빌드가 만들어질 때의 지문
        private const int HASH_LENGTH = 12;

        /// <summary>지금 프로젝트의 밸런스 데이터 지문을 낸다.</summary>
        /// <returns>지문 (16진 12자)</returns>
        public static string Current()
        {
            return Of(DATA_FOLDER);
        }

        /// <summary>폴더 아래 모든 .asset 파일의 경로와 내용을 이름 순으로 합친 해시를 낸다.</summary>
        /// <param name="folder">데이터 폴더</param>
        /// <returns>지문 (16진 12자), 폴더가 없으면 ""</returns>
        public static string Of(string folder)
        {
            if (!Directory.Exists(folder))
            {
                return "";
            }
            string root = Path.GetFullPath(folder);
            string[] files = Directory.GetFiles(root, "*.asset", SearchOption.AllDirectories);
            string[] names = Array.ConvertAll(files, file => file.Substring(root.Length).Replace('\\', '/'));
            Array.Sort(names, files, StringComparer.Ordinal);
            using (SHA256 sha = SHA256.Create())
            {
                for (int i = 0; i < files.Length; i++)
                {
                    byte[] name = Encoding.UTF8.GetBytes(names[i] + "\0");
                    byte[] content = File.ReadAllBytes(files[i]);
                    sha.TransformBlock(name, 0, name.Length, null, 0);
                    sha.TransformBlock(content, 0, content.Length, null, 0);
                }
                sha.TransformFinalBlock(new byte[0], 0, 0);
                return BitConverter.ToString(sha.Hash).Replace("-", "").Substring(0, HASH_LENGTH).ToLowerInvariant();
            }
        }

        /// <summary>지금 git 커밋 짧은 이름을 낸다 (Assets에 커밋 안 한 변경이 있으면 뒤에 +수정).</summary>
        /// <returns>커밋, git을 못 쓰면 ""</returns>
        public static string Commit()
        {
            string head = Git("rev-parse --short HEAD");
            if (head == "")
            {
                return "";
            }
            return Git("status --porcelain -- Assets/02_Scripts") == "" ? head : head + "+수정";
        }

        /// <summary>git 명령을 돌려 출력을 받는다.</summary>
        /// <param name="arguments">git 인자</param>
        /// <returns>앞뒤 공백을 뺀 출력, 실패하면 ""</returns>
        private static string Git(string arguments)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo("git", arguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                };
                using (Process process = Process.Start(info))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();
                    return process.ExitCode == 0 ? output.Trim() : "";
                }
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return "";
            }
        }
    }
}
