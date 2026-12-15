using System.Collections.Generic;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 화면 위 판 성적, 몇 번째 판인지와 하트·트로피를 그린다
    public class RunRecordUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text roundText;
        [SerializeField] private TMP_Text trophyText;

        [SerializeField] private List<Image> hearts = new List<Image>();   // 왼쪽부터 차례로 남는다
        [SerializeField] private Sprite fullHeart;
        [SerializeField] private Sprite emptyHeart;

        /// <summary>성적을 그린다.</summary>
        /// <param name="record">판 성적</param>
        public void Show(RunRecord record)
        {
            roundText.text = $"{record.Round}번째 판";
            trophyText.text = $"{record.Trophies} / {RunRecord.GOAL_TROPHIES}";
            for (int i = 0; i < hearts.Count; i++) hearts[i].sprite = i < record.Hearts ? fullHeart : emptyHeart;
        }
    }
}
