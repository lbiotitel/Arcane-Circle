using System;
using System.Collections.Generic;
using RunSystem;
using SettingsSystem.UI;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace Rank.UI
{
    // 타이틀의 리더보드 패널을 누르면 뜨는 창: 전체 순위를 50명씩 번호로 넘겨 보고, 맨 아래에 내 순위를 보인다
    public class LeaderboardUI : UIBase
    {
        private const int PAGE_SIZE = 50;
        private const int PAGE_BUTTONS = 10;   // 번호 한 줄에 보이는 쪽 수
        private const string LOADING_TEXT = "불러오는 중…";
        private const string FAILED_TEXT = "순위를 불러오지 못했습니다";
        private const string EMPTY_TEXT = "아직 순위에 오른 사람이 없습니다";
        private const string NO_RP_TEXT = "도전을 끝내 RP를 얻으면 순위에 오릅니다";

        [SerializeField] private ScrollRect scroll;
        [SerializeField] private LeaderboardRow rowTemplate;   // 꺼 둔 줄 원본
        [SerializeField] private TMP_Text statusText;          // 목록 자리에 띄우는 안내
        [SerializeField] private SegmentedControl pageBar;     // 쪽 번호 한 줄
        [SerializeField] private Button firstButton;           // 맨 처음 쪽
        [SerializeField] private Button previousButton;        // 앞 번호 줄
        [SerializeField] private Button nextButton;            // 다음 번호 줄
        [SerializeField] private LeaderboardRow myRow;
        [SerializeField] private TMP_Text myText;              // 내 줄 자리에 띄우는 안내
        [SerializeField] private TMP_Text updatedText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button dimButton;   // 창 바깥 어두운 배경, 누르면 닫기

        private readonly List<LeaderboardRow> rows = new List<LeaderboardRow>();
        private List<FactionData> factions;
        private int page;             // 보고 있는 쪽 (0부터)
        private int pageCount = 1;
        private int firstPage;        // 첫 번호 버튼이 가리키는 쪽

        /// <summary>버튼 이벤트를 연결한다.</summary>
        private void Awake()
        {
            closeButton.onClick.AddListener(HandleCloseClicked);
            dimButton.onClick.AddListener(HandleCloseClicked);
            pageBar.OnSelected += HandlePageSelected;
            firstButton.onClick.AddListener(HandleFirstClicked);
            previousButton.onClick.AddListener(HandlePreviousClicked);
            nextButton.onClick.AddListener(HandleNextClicked);
        }

        /// <summary>버튼 이벤트 연결을 푼다.</summary>
        private void OnDestroy()
        {
            closeButton.onClick.RemoveListener(HandleCloseClicked);
            dimButton.onClick.RemoveListener(HandleCloseClicked);
            pageBar.OnSelected -= HandlePageSelected;
            firstButton.onClick.RemoveListener(HandleFirstClicked);
            previousButton.onClick.RemoveListener(HandlePreviousClicked);
            nextButton.onClick.RemoveListener(HandleNextClicked);
        }

        /// <summary>첫 쪽을 열고 전체 인원과 내 순위를 받는다.</summary>
        protected override void OnOpen()
        {
            factions = Managers.Resource.GetAll<FactionData>();
            myRow.gameObject.SetActive(false);
            myText.text = "";
            updatedText.text = "";
            ShowPage(0);
            RankServer.FetchPlayerCount(HandleCountReceived);
            RankServer.FetchMyRank(HandleRankReceived);
        }

        /// <summary>한 쪽을 연다.</summary>
        /// <param name="index">쪽 (0부터)</param>
        private void ShowPage(int index)
        {
            page = index;
            DrawPageBar();
            rows.ForEach(row => row.gameObject.SetActive(false));
            statusText.text = LOADING_TEXT;
            RankServer.FetchTop((index + 1) * PAGE_SIZE, entries => HandleTopReceived(index, entries));
        }

        /// <summary>보고 있는 쪽이 든 번호 줄(1~10, 11~20…)을 그리고, 한 줄이 넘을 때만 줄 넘기는 버튼을 보인다.</summary>
        private void DrawPageBar()
        {
            firstPage = page / PAGE_BUTTONS * PAGE_BUTTONS;
            List<string> labels = new List<string>();
            for (int i = firstPage; i < Mathf.Min(pageCount, firstPage + PAGE_BUTTONS); i++)
            {
                labels.Add((i + 1).ToString());
            }
            pageBar.SetLabels(labels);
            pageBar.Select(page - firstPage);
            bool hasMoreLines = pageCount > PAGE_BUTTONS;
            firstButton.gameObject.SetActive(hasMoreLines);
            previousButton.gameObject.SetActive(hasMoreLines);
            nextButton.gameObject.SetActive(hasMoreLines);
            firstButton.interactable = page > 0;
            previousButton.interactable = firstPage > 0;
            nextButton.interactable = firstPage + PAGE_BUTTONS < pageCount;
        }

        /// <summary>누른 번호의 쪽을 연다.</summary>
        /// <param name="index">버튼 번호</param>
        private void HandlePageSelected(int index)
        {
            ShowPage(firstPage + index);
        }

        /// <summary>클릭 소리를 내고 맨 처음 쪽을 연다.</summary>
        private void HandleFirstClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            ShowPage(0);
        }

        /// <summary>클릭 소리를 내고 앞 번호 줄의 첫 쪽을 연다.</summary>
        private void HandlePreviousClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            ShowPage(firstPage - PAGE_BUTTONS);
        }

        /// <summary>클릭 소리를 내고 다음 번호 줄의 첫 쪽을 연다.</summary>
        private void HandleNextClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            ShowPage(firstPage + PAGE_BUTTONS);
        }

        /// <summary>전체 인원으로 쪽 수를 정한다.</summary>
        /// <param name="count">순위에 오른 사람 수, 실패면 -1</param>
        private void HandleCountReceived(int count)
        {
            if (this == null || !IsOpen || count < 0)
            {
                return;
            }
            pageCount = Mathf.Max(page + 1, Mathf.CeilToInt(count / (float)PAGE_SIZE));
            DrawPageBar();
        }

        /// <summary>받은 순위표에서 그 쪽을 그린다.</summary>
        /// <param name="index">받은 쪽</param>
        /// <param name="entries">1등부터 그 쪽까지의 줄들, 실패면 null</param>
        private void HandleTopReceived(int index, List<RankEntry> entries)
        {
            if (this == null || !IsOpen || index != page)
            {
                return;   // 기다리는 사이 창이 닫혔거나 다른 쪽으로 넘겼다
            }
            int start = index * PAGE_SIZE;
            int count = entries == null ? 0 : Mathf.Max(0, entries.Count - start);
            statusText.text = entries == null ? FAILED_TEXT : count == 0 ? EMPTY_TEXT : "";
            if (entries == null)
            {
                return;
            }
            while (rows.Count < count)
            {
                rows.Add(Instantiate(rowTemplate, scroll.content));
            }
            for (int i = 0; i < count; i++)
            {
                RankEntry entry = entries[start + i];
                rows[i].Show(RankRules.RankAt(entries, start + i), entry, FactionName(entry), entry.PlayerId == Pvp.PvpServer.UserId);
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
