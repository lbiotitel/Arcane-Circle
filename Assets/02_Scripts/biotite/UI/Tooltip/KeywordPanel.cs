using TMPro;
using UnityEngine;

namespace UISystem
{
    // 툴팁 바로 아래에 붙어 툴팁에 나온 아이콘의 뜻을 한 줄씩 보인다
    public class KeywordPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        /// <summary>글에 나온 아이콘을 설명하고, 설명할 것이 없으면 숨긴다.</summary>
        /// <param name="text">툴팁에 쓴 글</param>
        /// <param name="statuses">상태이상 수치, 없으면 빈 글</param>
        public void Show(string text, string statuses)
        {
            label.text = KeywordText.Explain(text, statuses);
            gameObject.SetActive(label.text.Length > 0);
        }
    }
}
