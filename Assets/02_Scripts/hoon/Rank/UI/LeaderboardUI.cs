using System;
using System.Collections.Generic;
using RunSystem;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace Rank.UI
{
    // 타이틀의 리더보드 패널을 누르면 뜨는 창: RP 상위 50명과 맨 아래에 내 순위를 보인다
    public class LeaderboardUI : UIBase
    {
        private const int TOP_COUNT = 50;
        private const string LOADING_TEXT = "불러오는 중…";
        private const string FAILED_TEXT = "순위를 불러오지 못했습니다";
        private const string EMPTY_TEXT = "아직 순위에 오른 사람이 없습니다";
        private const string NO_RP_TEXT = "도전을 끝내 RP를 얻으면 순위에 오릅니다";

        [SerializeField] private ScrollRect scroll;
        [SerializeField] private LeaderboardRow rowTemplate;   // 꺼 둔 줄 원본
        [SerializeField] private TMP_Text statusText;          // 목록 자리에 띄우는 안내
        [SerializeField] private LeaderboardRow myRow;
        [SerializeField] private TMP_Text myText;              // 내 줄 자리에 띄우는 안내
        [SerializeField] private TMP_Text updatedText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button dimButton;   // 창 바깥 어두운 배경, 누르면 닫기

        private readonly List<LeaderboardRow> rows = new List<LeaderboardRow>();
        private List<FactionData> factions;

        /// <summary>버튼 이벤트를 연결한다.</summary>
        private void Awake()
        {
            closeButton.onClick.AddListener(HandleCloseClicked);
            dimButton.onClick.AddListener(HandleCloseClicked);
        }

        /// <summary>버튼 이벤트 연결을 푼다.</summary>
        private void OnDestroy()
        {
            closeButton.onClick.RemoveListener(HandleCloseClicked);
            dimButton.onClick.RemoveListener(HandleCloseClicked);
        }

        /// <summary>안내를 띄우고 순위표와 내 순위를 받는다.</summary>
        protected override void OnOpen()
        {
            factions = Managers.Resource.GetAll<FactionData>();
            rows.ForEach(row => row.gameObject.SetActive(false));
            myRow.gameObject.SetActive(false);
            statusText.text = LOADING_TEXT;
            myText.text = "";
            updatedText.text = "";
            RankServer.FetchTop(TOP_COUNT, HandleTopReceived);
            RankServer.FetchMyRank(HandleRankReceived);
        }

        /// <summary>받은 순위표를 그린다.</summary>
        /// <param name="entries">RP가 높은 순서의 줄들, 실패면 null</param>
        private void HandleTopReceived(List<RankEntry> entries)
        {
            if (this == null || !IsOpen)
            {
                return;   // 기다리는 사이 창이 닫혔다
            }
            statusText.text = entries == null ? FAILED_TEXT : entries.Count == 0 ? EMPTY_TEXT : "";
            if (entries == null)
            {
                return;
            }
            while (rows.Count < entries.Count)
            {
                rows.Add(Instantiate(rowTemplate, scroll.content));
            }
            for (int i = 0; i < entries.Count; i++)
            {
                rows[i].Show(RankRules.RankAt(entries, i), entries[i], FactionName(entries[i]), entries[i].PlayerId == Pvp.PvpServer.UserId);
            }
            scroll.verticalNormalizedPosition = 1f;
            int minutes = (int)(DateTime.UtcNow - RankServer.TopUpdatedAt).TotalMinutes;
            updatedText.text = "1시간마다 갱신 · " + (minutes > 0 ? $"{minutes}분 전" : "방금");
        }

        /// <summary>맨 아래에 내 순위를 그린다.</summary>
        /// <param name="rank">순위, RP가 없거나 실패면 0</param>
        private void HandleRankReceived(int rank)
        {
            if (this == null || !IsOpen)
            {
                return;
            }
            RankEntry mine = RankServer.Mine;
            if (mine == null || mine.Rp == 0)
            {
                myText.text = mine == null ? FAILED_TEXT : NO_RP_TEXT;
                return;
            }
            myRow.Show(rank, mine, FactionName(mine), true);
        }

        /// <summary>마지막에 도전한 종족의 이름을 찾는다.</summary>
        /// <param name="entry">순위표 줄</param>
        /// <returns>이름, 없으면 빈 문자열</returns>
        private string FactionName(RankEntry entry)
        {
            FactionData faction = factions.Find(data => data.Faction.ToString() == entry.Faction);
            return faction != null ? faction.DisplayName : "";
        }

        /// <summary>클릭 소리를 내고 닫는다.</summary>
        private void HandleCloseClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            CloseSelf();
        }
    }
}
