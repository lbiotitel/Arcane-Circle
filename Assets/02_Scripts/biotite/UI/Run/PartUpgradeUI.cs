using System.Collections.Generic;
using Currencies;
using TMPro;
using UnityEngine.UI;
using UnityEngine;
using WagonSystem;

namespace UISystem
{
    // 부품 강화 칸, 고른 부품의 갈래 버튼(이름·효과·단계·비용)과 초기화 버튼을 그리고 누르면 PartUpgrades를 바꾼다 (갈래는 하나만)
    public class PartUpgradeUI : MonoBehaviour
    {
        private static readonly Color ChosenColor = new Color(0.35f, 0.7f, 0.35f);
        private static readonly Color OpenColor = new Color(0.3f, 0.3f, 0.4f);
        private static readonly Color LockedColor = new Color(0.15f, 0.15f, 0.18f);

        [SerializeField] private TMP_Text titleText;
        [SerializeField] private List<Button> branchButtons = new List<Button>();
        private readonly List<TMP_Text> branchTexts = new List<TMP_Text>();
        [SerializeField] private Button resetButton;

        private PartUpgrades upgrades;
        private CurrencyContainer wallet;
        private WagonPartData selected;

        /// <summary>버튼 글자를 찾고 클릭을 구독한다.</summary>
        private void Awake()
        {
            for (int i = 0; i < branchButtons.Count; i++)
            {
                int branch = i;
                branchTexts.Add(branchButtons[i].GetComponentInChildren<TMP_Text>(true));
                branchButtons[i].onClick.AddListener(() => HandleBranchClicked(branch));
            }
            resetButton.onClick.AddListener(HandleResetClicked);
        }

        /// <summary>버튼과 모델 구독을 푼다.</summary>
        private void OnDestroy()
        {
            foreach (Button button in branchButtons) button.onClick.RemoveAllListeners();
            resetButton.onClick.RemoveListener(HandleResetClicked);
            if (upgrades != null) upgrades.OnChanged -= Refresh;
            if (wallet != null) wallet.OnCurrencyChanged -= HandleCurrencyChanged;
        }

        /// <summary>강화 모델과 지갑을 받아 구독하고 빈 상태로 그린다.</summary>
        /// <param name="target">부품 강화 모델</param>
        /// <param name="currency">정수를 보여 줄 지갑</param>
        public void Bind(PartUpgrades target, CurrencyContainer currency)
        {
            upgrades = target;
            wallet = currency;
            upgrades.OnChanged += Refresh;
            wallet.OnCurrencyChanged += HandleCurrencyChanged;
            Refresh();
        }

        /// <summary>강화할 부품을 고른다.</summary>
        /// <param name="data">고른 부품</param>
        public void Select(WagonPartData data)
        {
            selected = data;
            Refresh();
        }

        /// <summary>고른 부품의 갈래마다 상태(고름·열림·잠김)와 다음 비용을 그린다.</summary>
        private void Refresh()
        {
            string essence = $"정수 {wallet.Get(ECurrencyType.Essence):0}";
            if (selected == null || selected.Branches.Count == 0)
            {
                titleText.text = $"◆ 부품 강화 — 부품을 클릭하세요   <color=#9FD8FF>{essence}</color>";
                foreach (Button button in branchButtons) button.gameObject.SetActive(false);
                resetButton.gameObject.SetActive(false);
                return;
            }
            (int chosen, int level) = upgrades.Get(selected);
            titleText.text = $"◆ {selected.DisplayName} 강화 (갈래 하나만)   <color=#9FD8FF>{essence}</color>";
            for (int i = 0; i < branchButtons.Count; i++)
            {
                bool exists = i < selected.Branches.Count;
                branchButtons[i].gameObject.SetActive(exists);
                if (!exists) continue;
                PartBranch branch = selected.Branches[i];
                int shownLevel = chosen == i ? level : 0;
                bool canUpgrade = upgrades.CanUpgrade(selected, i);
                string cost = canUpgrade ? $"{upgrades.NextCost(selected):0} 정수" : chosen == i ? "최대" : "잠김";
                branchTexts[i].text = $"<b>{branch.DisplayName}</b>  {shownLevel}/{branch.MaxLevel}\n<size=80%>단계마다 {EquipmentText.Line(branch.StatPerLevel)}\n{cost}</size>";
                branchButtons[i].interactable = canUpgrade;
                branchButtons[i].image.color = chosen == i ? ChosenColor : canUpgrade ? OpenColor : LockedColor;
            }
            resetButton.gameObject.SetActive(chosen >= 0);
        }

        /// <summary>정수가 바뀌면 다시 그린다.</summary>
        /// <param name="type">바뀐 재화</param>
        /// <param name="oldValue">바뀌기 전</param>
        /// <param name="newValue">바뀐 뒤</param>
        private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
        {
            if (type == ECurrencyType.Essence) Refresh();
        }

        /// <summary>그 갈래를 한 단계 올린다.</summary>
        /// <param name="branch">갈래 번호</param>
        private void HandleBranchClicked(int branch)
        {
            if (selected != null) upgrades.TryUpgrade(selected, branch);
        }

        /// <summary>고른 부품의 갈래를 초기화한다.</summary>
        private void HandleResetClicked()
        {
            if (selected != null) upgrades.Reset(selected);
        }
    }
}
