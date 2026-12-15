using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 준 피해 목록의 부품 한 줄, 아이콘과 그 밑 이름, 옆에 준 피해 숫자와 막대를 그린다
    public class DamageRowView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;

        [SerializeField] private TMP_Text amountText;
        [SerializeField] private Image bar;   // 가장 많이 준 부품이 가득 차는 막대

        /// <summary>부품이 준 피해를 그린다.</summary>
        /// <param name="data">부품 카드</param>
        /// <param name="amount">준 피해</param>
        /// <param name="ratio">가장 많이 준 부품에 견준 비율 (0~1)</param>
        public void Show(WagonPartData data, double amount, float ratio)
        {
            icon.sprite = data.Icon;
            nameText.text = data.DisplayName;
            amountText.text = $"{amount:N0}";
            bar.fillAmount = ratio;
            gameObject.SetActive(true);
        }
    }
}
