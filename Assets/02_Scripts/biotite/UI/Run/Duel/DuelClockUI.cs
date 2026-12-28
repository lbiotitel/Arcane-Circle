using RunSystem;
using TMPro;
using UnityEngine;

namespace UISystem
{
    // 대결 중 두 체력 막대 사이에 싸운 시간을 보인다 (DuelState가 직접 부른다)
    public class DuelClockUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        private DuelController duelController;
        private int shownSeconds;

        /// <summary>0초부터 보이기 시작한다.</summary>
        /// <param name="target">시간을 잴 대결</param>
        public void Show(DuelController target)
        {
            duelController = target;
            gameObject.SetActive(true);
            Draw(0);
        }

        /// <summary>숨긴다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>싸우는 중 초가 바뀌면 다시 그린다.</summary>
        private void Update()
        {
            if (!duelController.IsFighting) return;
            int seconds = (int)duelController.Clock;
            if (seconds != shownSeconds) Draw(seconds);
        }

        /// <summary>"0:23"처럼 쓴다.</summary>
        /// <param name="seconds">싸운 시간 (초)</param>
        private void Draw(int seconds)
        {
            shownSeconds = seconds;
            label.SetText("{0}:{1:00}", seconds / 60, seconds % 60);
        }
    }
}
