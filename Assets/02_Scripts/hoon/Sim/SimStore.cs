using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Pvp;
using UnityEngine;

namespace Sim
{
    // 시뮬레이션 대결 기록을 봇 성향마다 Library의 JSON 파일에 쌓는다 (서버 기록과 같은 DuelRow 모양)
    public class SimStore
    {
        private const string FOLDER = "Library/PvpStats";

        private readonly List<DuelRow> rows;

        public string Path { get; }
        public int Count => rows.Count;

        /// <summary>그 성향의 파일을 읽어 이어 쌓을 준비를 한다.</summary>
        /// <param name="style">봇 성향</param>
        public SimStore(EBotStyle style)
        {
            Path = PathOf(style);
            rows = Load(style);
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

        /// <summary>쌓은 기록을 파일에 쓴다.</summary>
        public void Save()
        {
            Directory.CreateDirectory(FOLDER);
            File.WriteAllText(Path, JsonUtility.ToJson(new Book(rows)));
        }

        /// <summary>그 성향의 기록을 읽는다 (없거나 깨졌으면 빈 목록).</summary>
        /// <param name="style">봇 성향</param>
        /// <returns>대결 기록</returns>
        public static List<DuelRow> Load(EBotStyle style)
        {
            string path = PathOf(style);
            if (!File.Exists(path))
            {
                return new List<DuelRow>();
            }
            try
            {
                return JsonUtility.FromJson<Book>(File.ReadAllText(path))?.Rows ?? new List<DuelRow>();
            }
            catch (ArgumentException)
            {
                Debug.LogWarning($"[Sim] 시뮬 기록을 읽지 못함: {path}");
                return new List<DuelRow>();
            }
        }

        /// <summary>그 성향의 기록 파일을 지운다.</summary>
        /// <param name="style">봇 성향</param>
        public static void Clear(EBotStyle style)
        {
            File.Delete(PathOf(style));
        }

        /// <summary>성향마다의 파일 경로를 준다.</summary>
        /// <param name="style">봇 성향</param>
        /// <returns>프로젝트 기준 경로</returns>
        private static string PathOf(EBotStyle style)
        {
            return $"{FOLDER}/sim_{style}.json";
        }

        // 저장 파일 모양
        [Serializable]
        private class Book
        {
            [SerializeField] private List<DuelRow> rows;

            public List<DuelRow> Rows => rows;

            /// <summary>저장할 기록을 담는다.</summary>
            /// <param name="rows">기록</param>
            public Book(List<DuelRow> rows)
            {
                this.rows = rows;
            }
        }
    }
}
