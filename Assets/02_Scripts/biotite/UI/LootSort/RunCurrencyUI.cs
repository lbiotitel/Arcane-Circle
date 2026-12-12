using Currencies;
using Items;
using TMPro;
using UnityEngine;

namespace UISystem
{
    // 배틀씬 가방 위에 이번 판에 번 골드·정수·티켓을 보여 준다 (마을 HUD의 지갑 총액과 따로)
    public class RunCurrencyUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text goldLabel;
        [SerializeField] private TMP_Text essenceLabel;
        [SerializeField] private TMP_Text ticketLabel;

        private BattleRun run;   // 그리는 판, 전투 중에만 있다

        /// <summary>판의 재화 바뀜을 구독하고 지금 값을 그린다.</summary>
        /// <param name="target">이번 판</param>
        public void Show(BattleRun target)
        {
            Hide();
            run = target;
            run.OnEarnedChanged += Refresh;
            Refresh();
        }

        /// <summary>판 구독을 해제한다.</summary>
        public void Hide()
        {
            if (run == null) return;
            run.OnEarnedChanged -= Refresh;
            run = null;
        }

        /// <summary>구독을 해제한다.</summary>
        private void OnDestroy()
        {
            Hide();
        }

        /// <summary>이번 판에 번 재화를 다시 그린다.</summary>
        private void Refresh()
        {
            goldLabel.text = NumberFormatter.ToKorean(run.GetEarned(ECurrencyType.Gold));
            essenceLabel.text = NumberFormatter.ToKorean(run.GetEarned(ECurrencyType.Essence));
            ticketLabel.text = NumberFormatter.ToKorean(run.GetEarned(ECurrencyType.Ticket));
        }
    }
}
