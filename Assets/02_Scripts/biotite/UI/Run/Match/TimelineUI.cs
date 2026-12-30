using System.Collections.Generic;
using RunStates;
using RunSystem;
using StateMachineSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 화면 위 타임라인: 판 상태를 구독해 지금 단계와 앞으로 올 대결·사건을 차례로 보인다 (시제품)
    public class TimelineUI : MonoBehaviour
    {
        // 타임라인 한 칸
        private struct Step
        {
            public int Round;
            public string Label;
            public bool IsBeforePrep;   // 준비 전에 따로 여는 단계인지 (칙령·시장)
            public bool IsEvent;        // 칙령·시장·토지 확장처럼 대결 말고 다른 일이 있는지
        }

        private static readonly Color CurrentColor = new Color(1f, 0.84f, 0.3f, 1f);
        private static readonly Color EventColor = new Color(0.2f, 0.55f, 0.6f, 1f);
        private static readonly Color NormalColor = new Color(0.16f, 0.2f, 0.34f, 1f);
        private static readonly Color DarkText = new Color(0.1f, 0.1f, 0.16f, 1f);

        [SerializeField] private Image[] chips;       // 왼쪽부터, 첫 칸이 지금 단계
        [SerializeField] private TMP_Text[] labels;   // 칸마다의 글자
        [SerializeField] private TMP_Text nextText;   // 다음 사건 한 줄

        private StateMachine machine;
        private RunRecord record;
        private Lobby lobby;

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

        /// <summary>지금 단계를 첫 칸에 두고 뒤 단계를 이어 그린다.</summary>
        private void Refresh()
        {
            bool isBeforePrep = machine.Current is MarketState || machine.Current is EdictState;
            List<Step> steps = CollectSteps(isBeforePrep ? record.Round + 1 : record.Round, isBeforePrep);
            for (int i = 0; i < chips.Length; i++)
            {
                bool isCurrent = i == 0;
                chips[i].color = isCurrent ? CurrentColor : steps[i].IsEvent ? EventColor : NormalColor;
                labels[i].color = isCurrent ? DarkText : Color.white;
                labels[i].text = $"{steps[i].Round}판\n{(isCurrent ? NameCurrent(steps[i]) : steps[i].Label)}";
            }
            int next = steps.FindIndex(1, step => step.IsEvent);
            nextText.text = next < 0 ? string.Empty : $"다음 사건: {steps[next].Round}판 {steps[next].Label}";
        }

        /// <summary>그 판부터 칸 수만큼 칙령·시장과 대결을 차례로 모은다.</summary>
        /// <param name="round">시작할 판</param>
        /// <param name="isBeforePrep">그 판의 칙령·시장부터 시작할지, 아니면 대결부터</param>
        /// <returns>단계 목록</returns>
        private List<Step> CollectSteps(int round, bool isBeforePrep)
        {
            List<Step> steps = new List<Step>();
            for (int i = round; steps.Count < chips.Length; i++)
            {
                string special = lobby.IsEdictRound(i) ? "칙령" : lobby.IsMarketRound(i) ? "공동 시장" : null;
                if (special != null && (i > round || isBeforePrep)) steps.Add(new Step { Round = i, Label = special, IsBeforePrep = true, IsEvent = true });
                bool isLand = i % PrepState.LAND_TICKET_GAP == 0;
                steps.Add(new Step { Round = i, Label = isLand ? "토지 확장" : "대결", IsEvent = isLand });
            }
            return steps;
        }

        /// <summary>지금 상태에 맞는 이름을 준다.</summary>
        /// <param name="step">지금 단계</param>
        /// <returns>이름</returns>
        private string NameCurrent(Step step)
        {
            if (step.IsBeforePrep) return step.Label;
            if (machine.Current is PrepState) return "준비 중";
            return machine.Current is DuelState ? "대결 중" : "결과";
        }
    }
}
