using System.Collections.Generic;
using RunStates;
using RunSystem;
using StateMachineSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UISystem
{
    // 화면 위 타임라인: 판 상태를 구독해 지금 단계와 앞으로 올 대결·사건을 아이콘으로 보인다 (시제품)
    public class TimelineUI : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler
    {
        // 타임라인 한 칸
        private struct Step
        {
            public int Round;
            public string Name;         // 마우스를 올리면 보일 이름
            public Sprite Icon;
            public bool IsLand;         // 땅이 넓어지는 판인지
        }

        [SerializeField] private Image[] chips;       // 왼쪽부터, 첫 칸이 지금 단계
        [SerializeField] private Image[] icons;       // 칸마다의 단계 아이콘
        [SerializeField] private Image[] landMarks;   // 칸마다의 작은 토지 확장 표시
        [SerializeField] private TMP_Text[] labels;   // 칸마다의 판 번호
        [SerializeField] private TMP_Text nameText;   // 마우스를 올린 칸의 이름

        [SerializeField] private Sprite prepIcon;
        [SerializeField] private Sprite duelIcon;
        [SerializeField] private Sprite resultIcon;
        [SerializeField] private Sprite edictIcon;
        [SerializeField] private Sprite marketIcon;

        private StateMachine machine;
        private RunRecord record;
        private Lobby lobby;
        private List<Step> steps;   // 지금 보이는 단계들
        private int hovered = -1;   // 마우스를 올린 칸, 없으면 -1

        /// <summary>판 상태를 구독하고 지금 단계부터 그린다.</summary>
        /// <param name="machine">판 상태 머신</param>
        /// <param name="record">판 성적</param>
        /// <param name="lobby">사건 일정을 아는 방</param>
        public void Show(StateMachine machine, RunRecord record, Lobby lobby)
        {
            this.machine = machine;
            this.record = record;
            this.lobby = lobby;
            machine.OnChanged += Refresh;
            Refresh();
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (machine != null) machine.OnChanged -= Refresh;
        }

        /// <summary>마우스가 올라간 칸의 이름을 보인다.</summary>
        /// <param name="eventData">마우스 정보</param>
        public void OnPointerMove(PointerEventData eventData)
        {
            GameObject target = eventData.pointerCurrentRaycast.gameObject;
            ShowName(System.Array.FindIndex(chips, chip => chip.gameObject == target));
        }

        /// <summary>마우스가 벗어나면 이름을 숨긴다.</summary>
        /// <param name="eventData">마우스 정보</param>
        public void OnPointerExit(PointerEventData eventData)
        {
            ShowName(-1);
        }

        /// <summary>지금 단계를 첫 칸에 두고 뒤 단계를 이어 그린다.</summary>
        private void Refresh()
        {
            bool isBeforePrep = machine.Current is MarketState || machine.Current is EdictState;
            steps = CollectSteps(isBeforePrep ? record.Round + 1 : record.Round, isBeforePrep);
            if (!isBeforePrep) steps[0] = ToCurrent(steps[0]);
            for (int i = 0; i < chips.Length; i++)
            {
                icons[i].sprite = steps[i].Icon;
                landMarks[i].enabled = steps[i].IsLand;
                labels[i].text = steps[i].Round.ToString();
            }
            ShowName(hovered);
        }

        /// <summary>그 칸의 이름을 칸 아래에 보인다.</summary>
        /// <param name="index">칸 번호, 숨기려면 -1</param>
        private void ShowName(int index)
        {
            hovered = index;
            nameText.gameObject.SetActive(index >= 0);
            if (index < 0) return;
            nameText.text = steps[index].IsLand ? $"{steps[index].Name} · 토지 확장" : steps[index].Name;
            Vector3 position = nameText.transform.position;
            position.x = labels[index].transform.position.x;
            nameText.transform.position = position;
        }

        /// <summary>그 판부터 칸 수만큼 칙령·시장과 대결을 차례로 모은다.</summary>
        /// <param name="round">시작할 판</param>
        /// <param name="isBeforePrep">그 판의 칙령·시장부터 시작할지, 아니면 대결부터</param>
        /// <returns>단계 목록</returns>
        private List<Step> CollectSteps(int round, bool isBeforePrep)
        {
            List<Step> collected = new List<Step>();
            for (int i = round; collected.Count < chips.Length; i++)
            {
                if (i > round || isBeforePrep)
                {
                    if (lobby.IsEdictRound(i)) collected.Add(new Step { Round = i, Name = "칙령", Icon = edictIcon });
                    else if (lobby.IsMarketRound(i)) collected.Add(new Step { Round = i, Name = "공동 시장", Icon = marketIcon });
                }
                collected.Add(new Step { Round = i, Name = "대결", Icon = duelIcon, IsLand = PrepState.IsLandRound(i) });
            }
            return collected;
        }

        /// <summary>지금 대결 칸을 준비·대결·결과 가운데 진행 중인 것으로 바꾼다.</summary>
        /// <param name="step">지금 단계</param>
        /// <returns>바꾼 단계</returns>
        private Step ToCurrent(Step step)
        {
            if (machine.Current is DuelState) return step;
            bool isPrep = machine.Current is PrepState;
            step.Name = isPrep ? "준비" : "결과";
            step.Icon = isPrep ? prepIcon : resultIcon;
            return step;
        }
    }
}
