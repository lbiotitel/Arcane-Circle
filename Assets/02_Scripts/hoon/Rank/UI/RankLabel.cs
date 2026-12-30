using TMPro;
using UnityEngine;

namespace Rank.UI
{
    // 내 티어와 RP(또는 참가비)를 보여 주고, 바뀌면 다시 그린다
    public class RankLabel : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;
        [SerializeField] private TierIcon icon;   // 글 앞의 티어 그림, 참가비 글에는 없다
        [SerializeField] private bool showFee;   // 켜면 RP 대신 도전 참가비를 보인다

        /// <summary>지금 RP를 그리고 변경을 구독한다.</summary>
        private void OnEnable()
        {
            RankServer.OnMineChanged += HandleMineChanged;
            HandleMineChanged();
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDisable()
        {
            RankServer.OnMineChanged -= HandleMineChanged;
        }

        /// <summary>다시 그린다 (아직 못 받았으면 빈칸).</summary>
        private void HandleMineChanged()
        {
            RankEntry mine = RankServer.Mine;
            if (icon != null)
            {
                icon.gameObject.SetActive(false);
            }
            if (mine == null)
            {
                text.text = "";
                return;
            }
            if (icon != null)
            {
                icon.Show(mine.Tier);
            }
            int fee = RankRules.Fee(mine.Tier);
            text.text = RankStyle.Tag(mine.Tier) + (showFee ? fee > 0 ? $" · 참가비 {fee} RP" : " · 참가비 없음" : $" {mine.Rp} RP");
        }
    }
}
