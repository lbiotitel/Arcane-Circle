using Stats;
using UnityEngine;
using WagonSystem;

namespace UISystem
{
    // 대결 중에만 화면 오른쪽 위에 적 마차의 체력·보호막·행동력을 보인다 (DuelState가 직접 부른다)
    public class EnemyHudUI : MonoBehaviour
    {
        [SerializeField] private HpBarView hpBar;
        [SerializeField] private EnergyBarUI energyBar;

        private Wagon enemy;   // 보여 주는 적 마차, 숨겼으면 null

        /// <summary>적 마차의 지금 값을 그리고 바뀔 때마다 다시 그린다.</summary>
        /// <param name="target">적 마차</param>
        public void Show(Wagon target)
        {
            Unbind();
            enemy = target;
            gameObject.SetActive(true);
            hpBar.Snap(enemy.Hp, enemy.MaxHp);
            hpBar.SetShield(enemy.Shield);
            energyBar.Show(enemy.Energy);
            enemy.Stats.OnStatChanged += HandleStatChanged;
            enemy.OnShieldChanged += DrawShield;
        }

        /// <summary>구독을 풀고 숨긴다.</summary>
        public void Hide()
        {
            Unbind();
            gameObject.SetActive(false);
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            Unbind();
        }

        /// <summary>적 마차 구독을 푼다.</summary>
        private void Unbind()
        {
            if (enemy == null) return;
            enemy.Stats.OnStatChanged -= HandleStatChanged;
            enemy.OnShieldChanged -= DrawShield;
            enemy = null;
        }

        /// <summary>체력이나 최대 체력이 바뀌면 다시 그린다.</summary>
        /// <param name="type">바뀐 스탯</param>
        /// <param name="oldValue">바뀌기 전</param>
        /// <param name="newValue">바뀐 뒤</param>
        private void HandleStatChanged(EStatType type, double oldValue, double newValue)
        {
            if (type != EStatType.Hp && type != EStatType.MaxHp) return;
            hpBar.SetHp(enemy.Hp, enemy.MaxHp);
            DrawShield();
        }

        /// <summary>보호막을 그린다.</summary>
        private void DrawShield()
        {
            hpBar.SetShield(enemy.Shield);
        }
    }
}
