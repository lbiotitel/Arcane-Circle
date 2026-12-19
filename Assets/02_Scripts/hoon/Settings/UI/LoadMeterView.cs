using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SettingsSystem.UI
{
    // 기기 부하 줄: 막대 길이와 단계 글자를 단계마다 다른 색으로 그린다
    public class LoadMeterView : MonoBehaviour
    {
        private static readonly string[] LEVEL_NAMES = { "낮음", "보통", "높음", "매우 높음" };   // ELoadLevel 순서

        [SerializeField] private Image fill;      // 왼쪽 끝에 붙은 막대, 오른쪽 기준점으로 길이를 정한다
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color[] colors =   // ELoadLevel 순서
        {
            new Color(0.55f, 0.85f, 0.35f),
            new Color(0.55f, 0.85f, 0.35f),
            new Color(0.98f, 0.6f, 0.25f),
            new Color(0.95f, 0.4f, 0.4f)
        };

        /// <summary>예상 부하를 막대와 글자로 그린다.</summary>
        /// <param name="load">예상 부하</param>
        public void Set(LoadEstimate load)
        {
            Color color = colors[(int)load.Level];
            fill.rectTransform.anchorMax = new Vector2(load.Ratio, 1f);
            fill.color = color;
            label.text = LEVEL_NAMES[(int)load.Level];
            label.color = color;
        }
    }
}
