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
            totalText.text = $"{KeywordText.Icon("damage")} {tally.Total:N0}  <size=60%>{Legend("공성", tally.Siege, rows[0].SiegeColor)} {Legend("대인", tally.Unit, rows[0].UnitColor)}</size>";
            List<(PlacedPart part, double siege, double unit)> ranking = tally.GetRanking();
            double most = ranking.Count > 0 ? ranking[0].siege + ranking[0].unit : 0d;
            for (int i = 0; i < rows.Count; i++)
            {
                if (i < ranking.Count) rows[i].Show(ranking[i].part.Data, ranking[i].siege, ranking[i].unit, most);
                else rows[i].gameObject.SetActive(false);
            }
        }

        /// <summary>막대와 같은 색으로 피해 종류와 합계를 쓴다.</summary>
        /// <param name="name">피해 종류</param>
        /// <param name="amount">합계</param>
        /// <param name="color">막대 색</param>
        /// <returns>색을 입힌 글</returns>
        private static string Legend(string name, double amount, Color color)
        {
            return $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{name} {amount:N0}</color>";
        }
    }
}
