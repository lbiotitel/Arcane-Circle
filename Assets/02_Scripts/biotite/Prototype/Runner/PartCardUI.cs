using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Prototype.Runner
{
    // 부품 카드 고르기 창, 받은 부품을 카드 버튼에 그리고 누르면 고른 부품을 콜백으로 돌려준 뒤 닫는다
    public class PartCardUI : MonoBehaviour
    {
        private static readonly Color CardBase = new Color(0.14f, 0.13f, 0.2f, 1f);

        [SerializeField] private GameObject root;
        [SerializeField] private List<Button> cardButtons = new List<Button>();
        private readonly List<TMP_Text> cardTexts = new List<TMP_Text>();

        private readonly List<WagonPartData> shown = new List<WagonPartData>();
        private Action<WagonPartData> onPicked;

        /// <summary>버튼 글자를 찾고 클릭을 구독한 뒤 닫아 둔다.</summary>
        private void Awake()
        {
            for (int i = 0; i < cardButtons.Count; i++)
            {
                int index = i;
                cardTexts.Add(cardButtons[i].GetComponentInChildren<TMP_Text>(true));
                cardButtons[i].onClick.AddListener(() => HandleClicked(index));
            }
            root.SetActive(false);
        }

        /// <summary>버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            foreach (Button button in cardButtons) button.onClick.RemoveAllListeners();
        }

        /// <summary>부품 카드를 그려 창을 띄운다.</summary>
        /// <param name="options">보여 줄 부품</param>
        /// <param name="picked">고르면 부를 콜백</param>
        public void Show(IReadOnlyList<WagonPartData> options, Action<WagonPartData> picked)
        {
            shown.Clear();
            shown.AddRange(options);
            onPicked = picked;
            for (int i = 0; i < cardButtons.Count; i++)
            {
                bool exists = i < shown.Count;
                cardButtons[i].gameObject.SetActive(exists);
                if (!exists) continue;
                WagonPartData data = shown[i];
                cardButtons[i].image.color = Color.Lerp(CardBase, data.Color, 0.3f);
                cardTexts[i].text = $"<b>{data.DisplayName}</b>\n\n<size=75%>{EquipmentText.PartSummary(data)}</size>";
            }
            root.SetActive(true);
        }

        /// <summary>창을 닫고 고른 부품을 돌려준다.</summary>
        /// <param name="index">누른 카드 번호</param>
        private void HandleClicked(int index)
        {
            root.SetActive(false);
            Action<WagonPartData> callback = onPicked;
            onPicked = null;
            callback?.Invoke(shown[index]);
        }
    }
}
