using Currencies;
using RunSystem;
using TMPro;
using UnityEngine;
using WagonSystem;

namespace UISystem
{
    // 준비 화면 왼쪽 위에 우리 요새의 종족·골드·체력·행동력과 행동력 사용량을 보인다 (PrepState가 직접 부른다)
    public class FortressInfoUI : MonoBehaviour
    {
        private static readonly (float ratio, string name, string color)[] useLevels =   // 초당 회복에 견준 사용량 단계
        {
            (0.4f, "매우 낮음", "#7BD88F"),
            (0.8f, "낮음", "#B5D97A"),
            (1.1f, "적당", "#FFD54A"),
            (1.6f, "높음", "#FF9B4A"),
            (float.MaxValue, "매우 높음", "#FF6161"),
        };

        [SerializeField] private TMP_Text factionText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private TMP_Text energyText;
        [SerializeField] private TMP_Text useText;

        private RunnerWagon wagon;
        private Wagon entity;
        private WagonLayout layout;
        private CurrencyContainer wallet;

        /// <summary>우리 요새의 지금 값을 그리고 기물이나 골드가 바뀔 때마다 다시 그린다.</summary>
        /// <param name="faction">종족</param>
        /// <param name="playerWagon">우리 요새 모형</param>
        /// <param name="playerEntity">우리 요새 전투 개체</param>
        /// <param name="playerLayout">우리 요새 조립 모델</param>
        /// <param name="purse">지갑</param>
        public void Show(EFaction faction, RunnerWagon playerWagon, Wagon playerEntity, WagonLayout playerLayout, CurrencyContainer purse)
        {
            Hide();
            wagon = playerWagon;
            entity = playerEntity;
            layout = playerLayout;
            wallet = purse;
            layout.OnChanged += Refresh;
            wallet.OnCurrencyChanged += HandleCurrencyChanged;
            factionText.text = EquipmentText.FactionName(faction);
            factionText.color = FactionStyle.GetColor(faction);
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

        /// <summary>골드·체력·행동력과 사용량 단계를 다시 쓴다.</summary>
        private void Refresh()
        {
            goldText.text = $"{wallet.Get(ECurrencyType.Gold):0}";
            hpText.text = $"{entity.MaxHp:0}";
            energyText.text = $"{entity.Energy.Max:0.#}";
            double regen = entity.Stats.GetValue(Stats.EStatType.EnergyRegen);
            double ratio = regen > 0d ? wagon.GetEnergyUse() / regen : double.MaxValue;
            int level = System.Array.FindIndex(useLevels, step => ratio < step.ratio);
            (float _, string name, string color) = useLevels[level < 0 ? useLevels.Length - 1 : level];
            useText.text = $"<color={color}>{name}</color>";
        }
    }
}
