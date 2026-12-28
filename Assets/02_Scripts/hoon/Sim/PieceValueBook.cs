using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Sim
{
    // 대결 기록으로 배운 기물 가치표 파일 (점수형(배운 가치) 봇이 읽는다)
    [Serializable]
    public class PieceValueBook
    {
        [SerializeField] private string source;   // 어떤 기록으로 배웠는지
        [SerializeField] private string time;
        [SerializeField] private List<PieceValueEntry> entries = new List<PieceValueEntry>();

        public string Source => source;
        public string Time => time;
        public List<PieceValueEntry> Entries => entries;

        /// <summary>빈 가치표를 만든다.</summary>
        /// <param name="source">배운 기록 설명</param>
        /// <param name="time">만든 시각</param>
        public PieceValueBook(string source, string time)
        {
            this.source = source;
            this.time = time;
        }

        /// <summary>가치표를 파일에 쓴다.</summary>
        /// <param name="path">파일 경로</param>
        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            File.WriteAllText(path, JsonUtility.ToJson(this, true));
        }

        /// <summary>가치표 파일을 읽는다.</summary>
        /// <param name="path">파일 경로</param>
        /// <returns>가치표, 없거나 깨졌으면 null</returns>
        public static PieceValueBook Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return null;
            }
            try
            {
                return JsonUtility.FromJson<PieceValueBook>(File.ReadAllText(path));
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
