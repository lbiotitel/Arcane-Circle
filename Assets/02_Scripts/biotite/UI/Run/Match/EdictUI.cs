using System;
using System.Collections.Generic;
using CastleSystem;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 칙령 고르기 화면: 후보마다 이름·종족·효과를 보이고 누른 것을 알린다 (시제품, 마우스만)
    public class EdictUI : MonoBehaviour
    {
        [SerializeField] private Button[] buttons;         // 후보 칸
        [SerializeField] private TMP_Text[] nameTexts;     // 칸마다의 이름
        [SerializeField] private TMP_Text[] factionTexts;  // 칸마다의 종족
        [SerializeField] private TMP_Text[] effectTexts;   // 칸마다의 효과
        [SerializeField] private TMP_Text timeText;

        public event Action<int> OnPicked;   // 누른 후보 번호

        /// <summary>버튼을 잇는다.</summary>
        private void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].onClick.AddListener(() => OnPicked?.Invoke(index));
            }
        }

        /// <summary>후보를 그리고 화면을 띄운다.</summary>
        /// <param name="choices">후보 칙령</param>
        public void Show(IReadOnlyList<EdictData> choices)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                bool isUsed = i < choices.Count;
                buttons[i].gameObject.SetActive(isUsed);
                if (!isUsed) continue;
                nameTexts[i].text = choices[i].DisplayName;
                factionTexts[i].text = choices[i].Faction == EFaction.Common ? "공용" : $"{EquipmentText.FactionName(choices[i].Faction)} 전용";
                factionTexts[i].color = FactionStyle.GetColor(choices[i].Faction);
                effectTexts[i].text = choices[i].Description;
            }
            gameObject.SetActive(true);
        }

        /// <summary>화면을 닫는다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>남은 시간을 보인다.</summary>
        /// <param name="seconds">남은 시간 (초)</param>
        public void ShowTime(float seconds)
        {
            timeText.text = $"판이 끝날 때까지 지킬 칙령을 고르세요  {Mathf.CeilToInt(seconds)}초";
        }
    }
}
