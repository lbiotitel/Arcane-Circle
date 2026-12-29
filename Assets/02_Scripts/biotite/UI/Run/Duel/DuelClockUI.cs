using CastleSystem;
using RunSystem;
using TMPro;
using UnityEngine;

namespace UISystem
{
    // 대결 중 두 성벽의 체력 막대와 그 사이에 싸운 시간을 보이고, 병사들이 불타기 시작하면 시간을 빨갛게 바꾼다 (DuelState가 직접 부른다)
    public class DuelClockUI : MonoBehaviour
    {
        private static readonly Color RagingColor = new Color(1f, 0.25f, 0.2f, 1f);

        [SerializeField] private TMP_Text label;
        private Color normalColor;   // 불타기 전 글자 색

        [SerializeField] private HpBarView playerBar;   // 우리 성벽 막대
        [SerializeField] private HpBarView enemyBar;    // 적 성벽 막대

        private DuelController duelController;
        private int shownSeconds;

        /// <summary>원래 글자 색을 기억한다.</summary>
        private void Awake()
        {
            normalColor = label.color;
        }

        /// <summary>0초와 가득 찬 성벽부터 보이기 시작한다.</summary>
        /// <param name="target">보일 대결</param>
        public void Show(DuelController target)
        {
            duelController = target;
            gameObject.SetActive(true);
            Draw(0);
            playerBar.Snap(target.PlayerCastle.Hp, target.PlayerCastle.MaxHp);
            enemyBar.Snap(target.EnemyCastle.Hp, target.EnemyCastle.MaxHp);
        }

        /// <summary>숨긴다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>싸우는 중 성벽 체력을 그리고, 초가 바뀌면 시간을 다시 그린다.</summary>
        private void Update()
        {
            if (!duelController.IsFighting) return;
            DrawWalls();
            int seconds = (int)duelController.Clock;
            if (seconds != shownSeconds) Draw(seconds);
        }

        /// <summary>두 성벽의 남은 체력을 막대에 그린다.</summary>
        private void DrawWalls()
        {
            Castle player = duelController.PlayerCastle;
            Castle enemy = duelController.EnemyCastle;
            playerBar.SetHp(player.Hp, player.MaxHp);
            enemyBar.SetHp(enemy.Hp, enemy.MaxHp);
        }

        /// <summary>"0:23"처럼 쓰고 병사들이 불타는 중이면 빨갛게 칠한다.</summary>
        /// <param name="seconds">싸운 시간 (초)</param>
        private void Draw(int seconds)
        {
            shownSeconds = seconds;
            label.SetText("{0}:{1:00}", seconds / 60, seconds % 60);
            label.color = duelController.IsRaging ? RagingColor : normalColor;
        }
    }
}
