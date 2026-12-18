using System.Collections.Generic;
using RunSystem;
using TMPro;
using UnityEngine;
using WagonSystem;

namespace UISystem
{
    // 준비 화면 오른쪽 위 성적 아래에서 지난 대결의 준 피해 합계와 많이 준 기물들을 보인다 (PrepState가 직접 부른다)
    public class DuelResultUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text totalText;
        [SerializeField] private List<DamageRowView> rows = new List<DamageRowView>();   // 많이 준 순서로 채울 줄

        /// <summary>준 피해를 그려 띄우고, 준 피해가 없으면(첫 준비) 숨긴다.</summary>
        /// <param name="tally">지난 대결에서 준 피해</param>
        public void Show(DuelTally tally)
        {
            gameObject.SetActive(tally.Total > 0d);
            totalText.text = $"{KeywordText.Icon("damage")} {tally.Total:N0}";
            List<(PlacedPart part, double amount)> ranking = tally.GetRanking();
            for (int i = 0; i < rows.Count; i++)
            {
                if (i < ranking.Count) rows[i].Show(ranking[i].part.Data, ranking[i].amount, (float)(ranking[i].amount / ranking[0].amount));
                else rows[i].gameObject.SetActive(false);
            }
        }
    }
}
