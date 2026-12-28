using Stats;
using UnityEngine;
using WagonSystem;

namespace UISystem
{
    // 대결 중에만 화면 오른쪽 위에 적 부대의 체력·보호막을 보인다 (DuelState가 직접 부른다)
    public class EnemyHudUI : MonoBehaviour
    {
        [SerializeField] private HpBarView hpBar;

        private Castle enemy;   // 보여 주는 적 성, 숨겼으면 null

        /// <summary>적 성의 지금 값을 그리고 바뀔 때마다 다시 그린다.</summary>
        /// <param name="target">적 성</param>
        public void Show(Castle target)
        {
            Unbind();
            enemy = target;
            gameObject.SetActive(true);
            hpBar.Snap(enemy.Hp, enemy.MaxHp);
            hpBar.SetShield(enemy.Shield);
            enemy.OnHpChanged += Draw;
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

        /// <summary>적 성 구독을 푼다.</summary>
        private void Unbind()
        {
            if (enemy == null) return;
            enemy.OnHpChanged -= Draw;
            enemy = null;
        }

        /// <summary>적 부대의 체력과 보호막을 그린다.</summary>
        private void Draw()
        {
            hpBar.SetHp(enemy.Hp, enemy.MaxHp);
            hpBar.SetShield(enemy.Shield);
        }
    }
}
