using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Pvp;
using UnityEngine;

namespace Sim
{
    // 시뮬레이션 대결 기록(서버와 같은 DuelRow 모양), 런마다 마지막 배치, 판마다 준비·결과 기록을 JSON 파일 하나에 쌓고, 끝낸 런 수를 옆의 진행 파일에 남긴다
    public class SimStore
    {
        private const string FOLDER = "Library/PvpStats";
        public const string BATCH_FOLDER = FOLDER + "/sim";   // 빌드 묶음마다 하위 폴더를 둔다
        private const string PROGRESS_EXTENSION = ".progress";

        private readonly List<DuelRow> rows;
        private readonly List<RunRow> runs;
        private readonly List<RoundRow> rounds;

        public string FilePath { get; }
        public int Count => rows.Count;

        /// <summary>그 파일을 읽어 이어 쌓을 준비를 한다.</summary>
        /// <param name="path">기록 파일 경로</param>
        public SimStore(string path)
        {
            FilePath = path;
            Book book = ReadBook(path);
            rows = book.Rows;
            runs = book.Runs;
            rounds = book.Rounds;
        }

        /// <summary>대결 기록 한 줄을 더한다.</summary>
        /// <param name="record">대결 기록</param>
        /// <param name="playerId">이번 런 봇 이름</param>
        /// <param name="opponentId">상대 봇, 미리 만든 배치면 ""</param>
        public void Add(DuelRecord record, string playerId, string opponentId)
        {
            string time = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
            rows.Add(new DuelRow(Guid.NewGuid().ToString("N"), playerId, opponentId, Application.version, record.Round, record.Trophies, record.Hearts,
                record.Faction, record.EnemyFaction, new List<string>(record.PieceIds), new List<string>(record.EnemyPieceIds), new List<double>(record.Damage),
                record.Won, record.Seconds, time));
        }

        /// <summary>런 결과와 마지막 배치를 더한다.</summary>
        /// <param name="run">런 결과</param>
        public void AddRun(RunRow run)
        {
            runs.Add(run);
        }

        /// <summary>판 하나의 준비·결과 기록을 더한다 (저장은 Save).</summary>
        /// <param name="round">판 기록</param>
        public void AddRound(RoundRow round)
        {
            rounds.Add(round);
        }

        /// <summary>쌓은 기록을 임시 파일에 쓴 뒤 바꿔 끼우고, 끝낸 런 수를 진행 파일에 쓴다 (읽는 쪽이 반쯤 쓴 파일을 보지 않게).</summary>
        /// <param name="runsDone">끝낸 런 수</param>
        public void Save(int runsDone)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath)));
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(new Book(rows, runs, rounds)));
            if (File.Exists(FilePath))
            {
                File.Replace(temp, FilePath, null);
            }
            else
            {
                File.Move(temp, FilePath);
            }
            File.WriteAllText(FilePath + PROGRESS_EXTENSION, runsDone.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>기록 파일 하나를 읽는다 (없거나 깨졌으면 빈 목록).</summary>
        /// <param name="path">기록 파일 경로</param>
        /// <returns>대결 기록</returns>
        public static List<DuelRow> Load(string path)
        {
            return ReadBook(path).Rows;
        }

        /// <summary>기록 파일 하나의 런 결과를 읽는다 (없거나 깨졌거나 런 기록 전 파일이면 빈 목록).</summary>
        /// <param name="path">기록 파일 경로</param>
        /// <returns>런 결과</returns>
        public static List<RunRow> LoadRuns(string path)
        {
            return ReadBook(path).Runs;
        }

        /// <summary>파일 하나의 판 기록을 읽는다 (판 기록을 넣기 전 파일이면 빈 목록).</summary>
        /// <param name="path">기록 파일 경로</param>
        /// <returns>판 기록</returns>
        public static List<RoundRow> LoadRounds(string path)
        {
            return ReadBook(path).Rounds;
        }

        /// <summary>묶음 폴더의 기록 파일을 모두 읽어 합친다.</summary>
        /// <param name="folder">묶음 폴더</param>
        /// <returns>대결 기록</returns>
        public static List<DuelRow> LoadFolder(string folder)
        {
            List<DuelRow> all = new List<DuelRow>();
            if (!Directory.Exists(folder))
            {
                return all;
            }
            foreach (string path in Directory.GetFiles(folder, "*.json"))
            {
                all.AddRange(Load(path));
            }
            return all;
        }

        /// <summary>묶음 폴더의 런 결과를 모두 읽어 합친다.</summary>
        /// <param name="folder">묶음 폴더</param>
        /// <returns>런 결과</returns>
        public static List<RunRow> LoadRunsFolder(string folder)
        {
            List<RunRow> all = new List<RunRow>();
            if (!Directory.Exists(folder))
            {
                return all;
            }
            foreach (string path in Directory.GetFiles(folder, "*.json"))
            {
                all.AddRange(LoadRuns(path));
            }
            return all;
        }

        /// <summary>묶음 폴더의 모든 기록 파일에서 판 기록을 모은다.</summary>
        /// <param name="folder">묶음 폴더</param>
        /// <returns>판 기록 전체</returns>
        public static List<RoundRow> LoadRoundsFolder(string folder)
        {
            List<RoundRow> all = new List<RoundRow>();
            if (!Directory.Exists(folder))
            {
                return all;
            }
            foreach (string path in Directory.GetFiles(folder, "*.json"))
            {
                all.AddRange(LoadRounds(path));
            }
            return all;
        }

        /// <summary>여러 묶음 폴더의 대결 기록을 모두 합친다.</summary>
        /// <param name="folders">묶음 폴더들</param>
        /// <returns>대결 기록</returns>
        public static List<DuelRow> LoadFolders(IEnumerable<string> folders)
        {
            List<DuelRow> all = new List<DuelRow>();
            foreach (string folder in folders)
            {
                all.AddRange(LoadFolder(folder));
            }
            return all;
        }

        /// <summary>여러 묶음 폴더의 런 결과를 모두 합친다.</summary>
        /// <param name="folders">묶음 폴더들</param>
        /// <returns>런 결과</returns>
        public static List<RunRow> LoadRunsFolders(IEnumerable<string> folders)
        {
            List<RunRow> all = new List<RunRow>();
            foreach (string folder in folders)
            {
                all.AddRange(LoadRunsFolder(folder));
            }
            return all;
        }

        /// <summary>여러 묶음 폴더의 판 기록을 모두 합친다.</summary>
        /// <param name="folders">묶음 폴더들</param>
        /// <returns>판 기록</returns>
        public static List<RoundRow> LoadRoundsFolders(IEnumerable<string> folders)
        {
            List<RoundRow> all = new List<RoundRow>();
            foreach (string folder in folders)
            {
                all.AddRange(LoadRoundsFolder(folder));
            }
            return all;
        }

        /// <summary>그 기록 파일의 끝낸 런 수를 읽는다.</summary>
        /// <param name="path">기록 파일 경로</param>
        /// <returns>끝낸 런 수, 아직 없거나 쓰는 중이면 -1</returns>
        public static int ReadProgress(string path)
        {
            try
            {
                return int.TryParse(File.ReadAllText(path + PROGRESS_EXTENSION), NumberStyles.Integer, CultureInfo.InvariantCulture, out int runs) ? runs : -1;
            }
            catch (IOException)
            {
                return -1;
            }
        }

        /// <summary>기록 파일과 진행 파일을 지운다.</summary>
        /// <param name="path">기록 파일 경로</param>
        public static void Clear(string path)
        {
            File.Delete(path);
            File.Delete(path + PROGRESS_EXTENSION);
        }

        /// <summary>에디터 시뮬레이션의 성향마다 파일 경로를 준다.</summary>
        /// <param name="style">봇 성향</param>
        /// <returns>프로젝트 기준 경로</returns>
        public static string PathOf(EBotStyle style)
        {
            return $"{FOLDER}/sim_{style}.json";
        }

        /// <summary>기록 파일을 읽는다 (없거나 깨졌으면 빈 내용, 빠진 목록은 빈 목록으로 채운다).</summary>
        /// <param name="path">기록 파일 경로</param>
        /// <returns>파일 내용</returns>
        private static Book ReadBook(string path)
        {
            Book book = null;
            if (File.Exists(path))
            {
                try
                {
                    book = JsonUtility.FromJson<Book>(File.ReadAllText(path));
                }
                catch (ArgumentException)
                {
                    Debug.LogWarning($"[Sim] 시뮬 기록을 읽지 못함: {path}");
                }
            }
            return new Book(book?.Rows ?? new List<DuelRow>(), book?.Runs ?? new List<RunRow>(), book?.Rounds ?? new List<RoundRow>());
        }

        // 저장 파일 모양
        [Serializable]
        private class Book
        {
            [SerializeField] private List<DuelRow> rows;
            [SerializeField] private List<RunRow> runs;
            [SerializeField] private List<RoundRow> rounds;

            public List<DuelRow> Rows => rows;
            public List<RunRow> Runs => runs;
            public List<RoundRow> Rounds => rounds;

            /// <summary>저장할 기록을 담는다.</summary>
            /// <param name="rows">대결 기록</param>
            /// <param name="runs">런 결과</param>
            /// <param name="rounds">판 기록</param>
            public Book(List<DuelRow> rows, List<RunRow> runs, List<RoundRow> rounds)
            {
                this.rows = rows;
                this.runs = runs;
                this.rounds = rounds;
            }
        }
    }
}
