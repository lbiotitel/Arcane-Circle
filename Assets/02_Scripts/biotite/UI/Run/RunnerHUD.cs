using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 판 HUD, 간 거리·처치 수와 쓰러졌을 때의 정산을 그리고 정산의 "종족 선택으로" 버튼을 알린다
    public class RunnerHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text progressText;
        private int shownDistance = -1;   // 마지막으로 그린 거리 (m), 같으면 다시 안 그림
        private int shownKills = -1;

        [SerializeField] private GameObject deathPanel;
        [SerializeField] private TMP_Text deathText;
        [SerializeField] private Button deathButton;   // 종족 선택으로

        public event Action OnDeathConfirmed;   // 정산을 닫고 종족 선택으로 돌아감

        /// <summary>정산 버튼을 잇고 정산을 숨긴 채 시작한다.</summary>
        private void Awake()
        {
            deathButton.onClick.AddListener(HandleDeathButton);
            HideDeath();
        }

        /// <summary>버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            deathButton.onClick.RemoveListener(HandleDeathButton);
        }

        /// <summary>정산 버튼을 알린다.</summary>
        private void HandleDeathButton()
        {
            OnDeathConfirmed?.Invoke();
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

        /// <summary>정산을 띄운다.</summary>
        /// <param name="day">버틴 날</param>
        /// <param name="distance">간 거리 (m)</param>
        /// <param name="kills">처치 수</param>
        /// <param name="essence">이번 판에 얻은 정수</param>
        /// <param name="lostGold">잃은 골드</param>
        public void ShowDeath(int day, float distance, int kills, double essence, double lostGold)
        {
            deathText.text = $"마차가 부서졌다\n\n{day}일째 · {distance:0} m · 처치 {kills}\n<color=#9CF0FF>얻은 정수 +{essence:0}</color>   <color=#FF8A80>잃은 골드 {lostGold:0}</color>";
            deathPanel.SetActive(true);
        }

        /// <summary>쓰러짐 문구를 숨긴다.</summary>
        public void HideDeath()
        {
            deathPanel.SetActive(false);
        }
    }
}
