using System;
using System.Collections.Generic;
using System.Linq;
using RunSystem;
using TMPro;
using UnityEngine;

namespace UISystem
{
    // 공동 시장 화면: 펼친 기물 카드와 고르는 순서를 보이고 누른 칸을 알린다 (시제품, 마우스만)
    public class MarketUI : MonoBehaviour
    {
        private const float CARD_SCALE = 0.85f;
        private const float CARD_GAP = 182f;   // 카드 사이 간격 (UI 단위)

        [SerializeField] private PieceCardView cardPrefab;
        [SerializeField] private RectTransform cardRoot;   // 카드를 가로로 늘어놓을 가운데
        [SerializeField] private PartInfoTooltip tooltip;
        private readonly List<PieceCardView> cards = new List<PieceCardView>();

        [SerializeField] private TMP_Text turnText;    // 지금 고르는 사람
        [SerializeField] private TMP_Text orderText;   // 고르는 순서

        private Market market;
        private LobbyMember player;

        public event Action<int> OnPicked;   // 누른 칸 번호

        /// <summary>카드를 펼치고 시장을 띄운다.</summary>
        /// <param name="market">시장</param>
        /// <param name="player">나</param>
        public void Show(Market market, LobbyMember player)
        {
            this.market = market;
            this.player = player;
            market.OnChanged += Refresh;
            gameObject.SetActive(true);
            tooltip.Hide();
            for (int i = 0; i < market.Offers.Count; i++) cards.Add(CreateCard(i));
            Refresh();
        }

        /// <summary>카드를 치우고 시장을 닫는다.</summary>
        public void Hide()
        {
            if (market != null) market.OnChanged -= Refresh;
            market = null;
            foreach (PieceCardView card in cards) Destroy(card.gameObject);
            cards.Clear();
            tooltip.Hide();
            gameObject.SetActive(false);
        }

        /// <summary>내가 고를 수 있는 남은 시간을 보인다.</summary>
        /// <param name="seconds">남은 시간 (초)</param>
        public void ShowTime(float seconds)
        {
            turnText.text = $"내 차례! 기물을 고르세요  {Mathf.CeilToInt(seconds)}초";
        }

        /// <summary>카드 한 장을 자기 자리에 만든다.</summary>
        /// <param name="index">칸 번호</param>
        /// <returns>만든 카드</returns>
        private PieceCardView CreateCard(int index)
        {
            PieceCardView card = Instantiate(cardPrefab, cardRoot);
            card.Tag = index;
            card.Rect.anchoredPosition = Vector2.right * ((index - (market.Offers.Count - 1) * 0.5f) * CARD_GAP);
            card.transform.localScale = Vector3.one * CARD_SCALE;
            card.OnClicked += clicked => OnPicked?.Invoke(clicked.Tag);
            card.OnHoverEntered += hovered => tooltip.Show(hovered.Rect, hovered.Data);
            card.OnHoverExited += _ => tooltip.Hide();
            return card;
        }

        /// <summary>가져간 카드에 이름을 적어 흐리게 하고 순서를 다시 쓴다.</summary>
        private void Refresh()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                LobbyMember taker = market.TakerOf(i);
                cards[i].Show(market.Offers[i], taker != null ? taker.Name : string.Empty);
                cards[i].ShowLock(false);
                cards[i].SetInteractable(taker == null);
            }
            turnText.text = market.Current == null ? "모두 골랐습니다" : $"고르는 중: {market.Current.Name}";
            orderText.text = string.Join("  >  ", market.Order.Select(Describe));
        }

        /// <summary>순서 줄에 쓸 이름을 색으로 꾸민다.</summary>
        /// <param name="member">방 사람</param>
        /// <returns>꾸민 이름</returns>
        private string Describe(LobbyMember member)
        {
            string text = member == player ? $"<color={LobbyUI.PLAYER_COLOR}>{member.Name}</color>" : member.Name;
            return member == market.Current ? $"<u>{text}</u>" : text;
        }
    }
}
