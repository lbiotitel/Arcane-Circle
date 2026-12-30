using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Rank.UI
{
    // 타이틀 메뉴 옆에 늘 보이는 리더보드: RP 상위 10명과 내 순위 (누르면 LeaderboardButton이 창을 연다)
    public class LeaderboardPanel : MonoBehaviour
    {
        private const string LOADING_TEXT = "불러오는 중…";
        private const string FAILED_TEXT = "순위를 불러오지 못했습니다";
        private const string EMPTY_TEXT = "아직 순위에 오른 사람이 없습니다";
        private const string NO_RP_TEXT = "도전을 끝내 RP를 얻으면 순위에 오릅니다";

        [SerializeField] private List<LeaderboardRow> rows = new List<LeaderboardRow>();   // 1등부터 차례로
        [SerializeField] private TMP_Text statusText;   // 목록 자리에 띄우는 안내
        [SerializeField] private LeaderboardRow myRow;
        [SerializeField] private TMP_Text myText;       // 내 줄 자리에 띄우는 안내

        /// <summary>순위표를 받고, 내 RP를 이미 알면 내 순위도 받는다.</summary>
        private void Start()
        {
            rows.ForEach(row => row.gameObject.SetActive(false));
            myRow.gameObject.SetActive(false);
            statusText.text = LOADING_TEXT;
            myText.text = "";
            RankServer.OnMineChanged += HandleMineChanged;
            RankServer.FetchTop(rows.Count, HandleTopReceived);
            if (RankServer.Mine != null)
            {
                HandleMineChanged();
            }
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            RankServer.OnMineChanged -= HandleMineChanged;
        }

        /// <summary>받은 순위표를 그린다.</summary>
        /// <param name="entries">RP가 높은 순서의 줄들, 실패면 null</param>
        private void HandleTopReceived(List<RankEntry> entries)
        {
            if (this == null)
            {
                return;   // 기다리는 사이 씬이 바뀌었다
            }
            statusText.text = entries == null ? FAILED_TEXT : entries.Count == 0 ? EMPTY_TEXT : "";
            for (int i = 0; entries != null && i < entries.Count; i++)
            {
                rows[i].Show(RankRules.RankAt(entries, i), entries[i], "", entries[i].PlayerId == Pvp.PvpServer.UserId);
            }
        }

        /// <summary>내 RP를 알게 되거나 바뀌면 내 순위를 다시 받는다.</summary>
        private void HandleMineChanged()
        {
            RankServer.FetchMyRank(HandleRankReceived);
        }

        /// <summary>맨 아래에 내 순위를 그린다.</summary>
        /// <param name="rank">순위, RP가 없거나 실패면 0</param>
        private void HandleRankReceived(int rank)
        {
            if (this == null || RankServer.Mine == null)
            {
                return;
            }
            bool hasRp = RankServer.Mine.Rp > 0;
            myText.text = hasRp ? "" : NO_RP_TEXT;
            myRow.gameObject.SetActive(hasRp);
            if (hasRp)
            {
                myRow.Show(rank, RankServer.Mine, "", true);
            }
        }
    }
}
