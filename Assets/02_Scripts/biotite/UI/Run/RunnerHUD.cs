using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 판 HUD, 쓰러졌을 때의 정산을 그리고 정산의 "종족 선택으로" 버튼을 알린다
    public class RunnerHUD : MonoBehaviour
    {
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

        /// <summary>정산을 띄운다.</summary>
        /// <param name="day">버틴 날</param>
        /// <param name="distance">간 거리 (m)</param>
        /// <param name="wins">부순 적 마차 수</param>
        /// <param name="essence">이번 판에 얻은 정수</param>
        /// <param name="lostGold">잃은 골드</param>
        /// <param name="damage">마지막 대결에서 준 피해</param>
        public void ShowDeath(int day, float distance, int wins, double essence, double lostGold, double damage)
        {
            deathText.text = $"마차가 부서졌다\n\n{day}일째 · {distance:0} m · 부순 마차 {wins}\n이번 대결에서 준 피해 {damage:N0}\n<color=#9CF0FF>얻은 정수 +{essence:0}</color>   <color=#FF8A80>잃은 골드 {lostGold:0}</color>";
            deathPanel.SetActive(true);
        }

        /// <summary>쓰러짐 문구를 숨긴다.</summary>
        public void HideDeath()
        {
            deathPanel.SetActive(false);
        }
    }
}
