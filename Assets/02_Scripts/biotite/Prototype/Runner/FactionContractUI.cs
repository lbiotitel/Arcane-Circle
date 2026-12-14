using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Prototype.Runner
{
    // 첫 거래처 계약 창, 거래처마다 버튼에 그 상회 카드 이름을 보여 주고 누른 거래처를 콜백으로 돌려준 뒤 닫는다
    public class FactionContractUI : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private List<Button> factionButtons = new List<Button>();   // 오크부터 EFaction 순서 (공용 제외)
        private readonly List<TMP_Text> factionTexts = new List<TMP_Text>();

        private Action<EFaction> onChosen;

        /// <summary>버튼 글자를 찾고 클릭을 구독한 뒤 닫아 둔다.</summary>
        private void Awake()
        {
            for (int i = 0; i < factionButtons.Count; i++)
            {
                EFaction faction = (EFaction)(i + 1);
                factionTexts.Add(factionButtons[i].GetComponentInChildren<TMP_Text>(true));
                factionButtons[i].onClick.AddListener(() => HandleClicked(faction));
            }
            root.SetActive(false);
        }

        /// <summary>버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            foreach (Button button in factionButtons) button.onClick.RemoveAllListeners();
        }

        /// <summary>거래처마다 상회 카드 이름을 써서 창을 띄운다.</summary>
        /// <param name="allCards">전체 카드</param>
        /// <param name="chosen">거래처를 고르면 부를 콜백</param>
        public void Show(IReadOnlyList<WagonPartData> allCards, Action<EFaction> chosen)
        {
            onChosen = chosen;
            for (int i = 0; i < factionButtons.Count; i++)
            {
                EFaction faction = (EFaction)(i + 1);
                StringBuilder names = new StringBuilder();
                foreach (WagonPartData card in allCards)
                {
                    if (card.Faction == faction) names.Append($"\n{card.DisplayName} <color=#AAAAAA>({EquipmentText.CardTypeName(card.Kind)})</color>");
                }
                factionTexts[i].text = $"<b>{EquipmentText.FactionName(faction)} 상회</b><size=70%>{names}</size>";
            }
            root.SetActive(true);
        }

        /// <summary>창을 닫고 고른 거래처를 돌려준다.</summary>
        /// <param name="faction">고른 거래처</param>
        private void HandleClicked(EFaction faction)
        {
            root.SetActive(false);
            Action<EFaction> callback = onChosen;
            onChosen = null;
            callback?.Invoke(faction);
        }
    }
}
