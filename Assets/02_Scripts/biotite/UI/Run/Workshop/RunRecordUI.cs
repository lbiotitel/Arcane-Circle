using RunSystem;
using TMPro;
using UnityEngine;

namespace UISystem
{
    // 준비 화면 오른쪽 위 판 성적, 라운드와 승리(트로피)·생명(하트) 수를 그린다
    public class RunRecordUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text roundText;
        [SerializeField] private TMP_Text trophyText;
        [SerializeField] private TMP_Text heartText;

        /// <summary>성적을 그려 띄운다.</summary>
        /// <param name="record">판 성적</param>
        public void Show(RunRecord record)
        {
            roundText.text = $"{record.Round}";
            trophyText.text = $"{record.Trophies} / {RunRecord.GOAL_TROPHIES}";
            heartText.text = $"{record.Hearts}";
            gameObject.SetActive(true);
        }

        /// <summary>숨긴다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
