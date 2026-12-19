using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 준 피해 목록의 기물 한 줄, 아이콘과 그 밑 이름, 옆에 준 피해 숫자와 공성·대인 두 색 막대를 그린다
    public class DamageRowView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;

        [SerializeField] private TMP_Text amountText;
        [SerializeField] private Image bar;       // 공성 피해 막대, 가장 많이 준 기물의 합계가 가득 찬 길이다
        [SerializeField] private Image unitBar;   // 뒤에 깔려 공성 막대 끝에서 이어져 보이는 대인 피해 막대
        public Color SiegeColor => bar.color;
        public Color UnitColor => unitBar.color;

        /// <summary>기물이 준 피해를 그린다.</summary>
        /// <param name="data">기물</param>
        /// <param name="siege">적 기물·요새에 준 피해</param>
        /// <param name="unit">적 병사에게 준 피해</param>
        /// <param name="most">가장 많이 준 기물의 피해 합계</param>
        public void Show(WagonPartData data, double siege, double unit, double most)
        {
            icon.sprite = data.Icon;
            nameText.text = data.DisplayName;
            amountText.text = $"{siege + unit:N0}";
            bar.fillAmount = (float)(siege / most);
            unitBar.fillAmount = (float)((siege + unit) / most);
            gameObject.SetActive(true);
        }
    }
}
