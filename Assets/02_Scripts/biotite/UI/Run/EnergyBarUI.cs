using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 마차 하나의 행동력 막대와 숫자를 그린다 (RunnerController가 직접 부른다)
    public class EnergyBarUI : MonoBehaviour
    {
        [SerializeField] private Image fill;   // Filled·Horizontal
        [SerializeField] private TMP_Text label;

        private EnergyPool energy;

        /// <summary>보여 줄 행동력을 받아 그린다.</summary>
        /// <param name="target">마차의 행동력</param>
        public void Show(EnergyPool target)
        {
            if (energy != null) energy.OnChanged -= Refresh;
            energy = target;
            energy.OnChanged += Refresh;
            Refresh();
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (energy != null) energy.OnChanged -= Refresh;
        }

        /// <summary>막대와 숫자를 다시 그린다.</summary>
        private void Refresh()
        {
            fill.fillAmount = energy.Max > 0d ? (float)(energy.Current / energy.Max) : 0f;
            label.SetText("{0} / {1}", (int)energy.Current, (int)energy.Max);
        }
    }
}
