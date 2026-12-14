using System.Collections.Generic;
using System;
using UnityEngine;
using WagonSystem;

namespace UISystem
{
    // 부품 카드 고르기 창, 받은 부품을 카드 버튼에 그리고 누르면 고른 부품을 콜백으로 돌려준 뒤 닫는다
    public class PartCardUI : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private List<PartCardView> cards = new List<PartCardView>();

        private readonly List<WagonPartData> shown = new List<WagonPartData>();
        private Action<WagonPartData> onPicked;

        /// <summary>버튼 글자를 찾고 클릭을 구독한 뒤 닫아 둔다.</summary>
        private void Awake()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].Tag = i;
                cards[i].OnClicked += HandleClicked;
            }
            root.SetActive(false);
        }

        /// <summary>버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            foreach (PartCardView card in cards) card.OnClicked -= HandleClicked;
        }

        /// <summary>부품 카드를 그려 창을 띄운다.</summary>
        /// <param name="options">보여 줄 부품</param>
        /// <param name="picked">고르면 부를 콜백</param>
        public void Show(IReadOnlyList<WagonPartData> options, Action<WagonPartData> picked)
        {
            shown.Clear();
            shown.AddRange(options);
            onPicked = picked;
            for (int i = 0; i < cards.Count; i++)
            {
                bool exists = i < shown.Count;
                cards[i].gameObject.SetActive(exists);
                if (exists) cards[i].Show(shown[i], string.Empty);
            }
            root.SetActive(true);
        }

        /// <summary>창을 닫고 고른 부품을 돌려준다.</summary>
        /// <param name="card">누른 카드</param>
        private void HandleClicked(PartCardView card)
        {
            if (onPicked == null) return;
            root.SetActive(false);
            Action<WagonPartData> callback = onPicked;
            onPicked = null;
            callback(shown[card.Tag]);
        }
    }
}
