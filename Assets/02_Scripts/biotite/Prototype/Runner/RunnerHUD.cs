using TMPro;
using UnityEngine;

namespace Prototype.Runner
{
    // 러너 프로토타입 HUD, 간 거리·처치 수·사망 문구를 그린다 (RunnerController가 직접 부른다)
    public class RunnerHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text progressText;
        private int shownDistance = -1;   // 마지막으로 그린 거리 (m), 같으면 다시 안 그림
        private int shownKills = -1;

        [SerializeField] private GameObject deathPanel;
        [SerializeField] private TMP_Text deathText;

        /// <summary>사망 문구를 숨긴 채 시작한다.</summary>
        private void Awake()
        {
            HideDeath();
        }

        /// <summary>바뀌었을 때만 거리·처치 수를 다시 쓴다.</summary>
        /// <param name="distance">간 거리 (m)</param>
        /// <param name="kills">처치 수</param>
        public void SetProgress(float distance, int kills)
        {
            int meters = Mathf.Max(0, Mathf.FloorToInt(distance));
            if (meters == shownDistance && kills == shownKills) return;
            shownDistance = meters;
            shownKills = kills;
            progressText.text = $"{meters} m   ·   처치 {kills}";
        }

        /// <summary>쓰러짐 문구를 띄운다.</summary>
        /// <param name="distance">간 거리 (m)</param>
        /// <param name="kills">처치 수</param>
        public void ShowDeath(float distance, int kills)
        {
            deathText.text = $"쓰러짐\n{distance:0} m · 처치 {kills}";
            deathPanel.SetActive(true);
        }

        /// <summary>쓰러짐 문구를 숨긴다.</summary>
        public void HideDeath()
        {
            deathPanel.SetActive(false);
        }
    }
}
