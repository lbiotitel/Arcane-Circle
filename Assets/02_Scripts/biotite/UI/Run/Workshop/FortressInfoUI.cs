using Currencies;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 준비 화면 왼쪽 위에 우리 요새의 종족 얼굴·이름, 라운드·승리(트로피)·생명(하트), 골드·체력·행동력과 초당 행동력 회복·사용량을 보인다 (PrepState가 직접 부른다)
    public class FortressInfoUI : MonoBehaviour
    {
        [SerializeField] private Image factionFace;
        [SerializeField] private TMP_Text factionText;

        [SerializeField] private TMP_Text roundText;
        [SerializeField] private TMP_Text trophyText;
        [SerializeField] private TMP_Text heartText;

        [SerializeField] private TMP_Text goldText;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private TMP_Text energyText;
        [SerializeField] private TMP_Text useText;

        private WagonController wagonController;
        private Wagon wagon;
        private WagonLayout layout;
        private CurrencyContainer wallet;

        /// <summary>판 성적과 우리 요새의 지금 값을 그리고 기물이나 골드가 바뀔 때마다 다시 그린다.</summary>
        /// <param name="faction">종족</param>
        /// <param name="playerWagonController">우리 요새 모형</param>
        /// <param name="playerWagon">우리 요새 전투 개체</param>
        /// <param name="playerLayout">우리 요새 조립 모델</param>
        /// <param name="purse">지갑</param>
        /// <param name="record">판 성적</param>
        public void Show(FactionData faction, WagonController playerWagonController, Wagon playerWagon, WagonLayout playerLayout, CurrencyContainer purse, RunRecord record)
        {
            Hide();
            wagonController = playerWagonController;
            wagon = playerWagon;
            layout = playerLayout;
            wallet = purse;
            layout.OnChanged += Refresh;
            wallet.OnCurrencyChanged += HandleCurrencyChanged;
            factionFace.sprite = faction.Emblem;
            factionText.text = faction.DisplayName;
            factionText.color = FactionStyle.GetColor(faction.Faction);
            roundText.text = $"{record.Round}";
            trophyText.text = $"{record.Trophies} / {RunRecord.GOAL_TROPHIES}";
            heartText.text = $"{record.Hearts}";
            gameObject.SetActive(true);
            Refresh();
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

        /// <summary>조립과 지갑 구독을 푼다.</summary>
        private void Unbind()
        {
            if (layout == null) return;
            layout.OnChanged -= Refresh;
            wallet.OnCurrencyChanged -= HandleCurrencyChanged;
            layout = null;
        }

        /// <summary>골드가 바뀌면 다시 그린다.</summary>
        /// <param name="type">바뀐 재화</param>
        /// <param name="oldValue">바뀌기 전</param>
        /// <param name="newValue">바뀐 뒤</param>
        private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
        {
            if (type == ECurrencyType.Gold) Refresh();
        }

        /// <summary>골드·체력·행동력과 초당 회복·사용량을 다시 쓴다.</summary>
        private void Refresh()
        {
            goldText.text = $"{wallet.Get(ECurrencyType.Gold):0}";
            hpText.text = $"{wagon.MaxHp:0}";
            energyText.text = $"{wagon.Energy.Max:0.#} (+{wagonController.EnergyRegen:0.##}/초)";
            useText.text = $"초당 {wagonController.GetEnergyUse():0.#}";
        }
    }
}
