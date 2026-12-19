using Stats;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 마차 하나의 행동력 막대와 숫자, 초당 회복을 그린다 (RunnerController와 EnemyHudUI가 직접 부른다)
    public class EnergyBarUI : MonoBehaviour
    {
        [SerializeField] private Image fill;   // Filled·Horizontal
        [SerializeField] private TMP_Text label;

        private EnergyPool energy;
        private StatContainer stats;   // 초당 회복을 읽을 마차 스탯

        /// <summary>보여 줄 마차를 받아 그린다.</summary>
        /// <param name="wagon">마차</param>
        public void Show(Wagon wagon)
        {
            Unbind();
            energy = wagon.Energy;
            stats = wagon.Stats;
            energy.OnChanged += Refresh;
            stats.OnStatChanged += HandleStatChanged;
            Refresh();
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            Unbind();
        }

        /// <summary>보던 마차의 구독을 푼다.</summary>
        private void Unbind()
        {
            if (energy == null) return;
            energy.OnChanged -= Refresh;
            stats.OnStatChanged -= HandleStatChanged;
        }

        /// <summary>초당 회복이 바뀌면 다시 그린다.</summary>
        /// <param name="type">바뀐 스탯</param>
        /// <param name="oldValue">바뀌기 전</param>
        /// <param name="newValue">바뀐 뒤</param>
        private void HandleStatChanged(EStatType type, double oldValue, double newValue)
        {
            if (type == EStatType.EnergyRegen) Refresh();
        }

        /// <summary>막대를 채우고 "7 / 10  (+2/초)"처럼 쓴다.</summary>
        private void Refresh()
        {
            fill.fillAmount = energy.Max > 0d ? (float)(energy.Current / energy.Max) : 0f;
            label.text = $"{(int)energy.Current} / {(int)energy.Max}  (+{stats.GetValue(EStatType.EnergyRegen):0.##}/초)";
        }
    }
}
