using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Rank.UI
{
    // 순위표 한 줄: 순위, 티어, 닉네임, 종족, RP
    public class LeaderboardRow : MonoBehaviour
    {
        private const string UNNAMED = "이름 없음";

        [SerializeField] private Image back;        // 내 줄이면 밝힌다
        [SerializeField] private TierIcon tierIcon;
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text tierText;      // 좁은 타이틀 패널에는 없다
        [SerializeField] private TMP_Text nicknameText;
        [SerializeField] private TMP_Text factionText;   // 좁은 타이틀 패널에는 없다
        [SerializeField] private TMP_Text rpText;
        [SerializeField] private Color normalColor;
        [SerializeField] private Color mineColor;

        /// <summary>한 줄을 그린다.</summary>
        /// <param name="rank">순위, 모르면 0</param>
        /// <param name="entry">플레이어</param>
        /// <param name="factionName">종족 이름, 없으면 빈 문자열</param>
        /// <param name="isMine">내 줄인지</param>
        public void Show(int rank, RankEntry entry, string factionName, bool isMine)
        {
            back.color = isMine ? mineColor : normalColor;
            tierIcon.Show(entry.Tier);
            rankText.text = rank > 0 ? rank.ToString() : "-";
            nicknameText.text = entry.Nickname != "" ? entry.Nickname : UNNAMED;
            rpText.text = $"{entry.Rp} RP";
            if (tierText != null)
            {
                tierText.text = RankStyle.Tag(entry.Tier);
            }
            if (factionText != null)
            {
                factionText.text = factionName;
            }
            gameObject.SetActive(true);
        }
    }
}
