using System;
using System.Collections.Generic;
using System.IO;
using Pvp;
using UnityEngine;

namespace PvpStats
{
    // 받은 대결 기록을 Library에 모아 두고, 새로고침 때 마지막 기록 뒤의 것만 받아 붙인다
    public class DuelCache
    {
        private const string PATH = "Library/PvpStats/duels.json";

        private readonly HashSet<string> ids = new HashSet<string>();

        public List<DuelRow> Rows { get; } = new List<DuelRow>();   // 서버 시각 순
        public bool IsFetching { get; private set; }

        /// <summary>저장해 둔 기록을 읽는다 (없거나 깨졌으면 비운다).</summary>
        public void Load()
        {
            Rows.Clear();
            ids.Clear();
            if (!File.Exists(PATH))
            {
                return;
            }
            try
            {
                Store store = JsonUtility.FromJson<Store>(File.ReadAllText(PATH));
                Append(store?.Rows);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("[PvpStats] 저장한 기록을 읽지 못해 처음부터 다시 받는다");
                Rows.Clear();
                ids.Clear();
            }
        }

        /// <summary>마지막 기록 시각부터 새 기록을 묶음씩 받아 붙이고 저장한다.</summary>
        /// <param name="done">새로 받은 수, 실패면 -1</param>
        public void Fetch(Action<int> done)
        {
            if (IsFetching)
            {
                return;
            }
            IsFetching = true;
            FetchPage(0, done);
        }

        /// <summary>한 묶음을 받고, 꽉 찼으면 다음 묶음을 받는다.</summary>
        /// <param name="added">지금까지 새로 붙인 수</param>
        /// <param name="done">끝나면 부를 콜백</param>
        private void FetchPage(int added, Action<int> done)
        {
            string after = Rows.Count > 0 ? Rows[Rows.Count - 1].Time : "";
            PvpServer.FetchDuels(after, page =>
            {
                if (page == null)
                {
                    Finish(added > 0 ? added : -1, done);
                    return;
                }
                int count = Append(page);
                if (page.Count >= FirestoreClient.DUEL_LIMIT && count > 0)
                {
                    FetchPage(added + count, done);
                    return;
                }
                Finish(added + count, done);
            });
        }

        /// <summary>받기를 끝내고 저장한 뒤 알린다.</summary>
        /// <param name="added">새로 받은 수, 실패면 -1</param>
        /// <param name="done">콜백</param>
        private void Finish(int added, Action<int> done)
        {
            IsFetching = false;
            if (added > 0)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PATH));
                File.WriteAllText(PATH, JsonUtility.ToJson(new Store(Rows)));
            }
            done?.Invoke(added);
        }

        /// <summary>처음 보는 기록만 붙인다 (같은 시각 기록이 겹쳐 와도 한 번만).</summary>
        /// <param name="rows">받은 기록</param>
        /// <returns>새로 붙인 수</returns>
        private int Append(List<DuelRow> rows)
        {
            if (rows == null)
            {
                return 0;
            }
            int count = 0;
            foreach (DuelRow row in rows)
            {
                if (ids.Add(row.Id))
                {
                    Rows.Add(row);
                    count++;
                }
            }
            return count;
        }

        // 저장 파일 모양
        [Serializable]
        private class Store
        {
            [SerializeField] private List<DuelRow> rows;

            public List<DuelRow> Rows => rows;

            /// <summary>저장할 기록을 담는다.</summary>
            /// <param name="rows">기록</param>
            public Store(List<DuelRow> rows)
            {
                this.rows = rows;
            }
        }
    }
}
