using System;
using System.Collections.Generic;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 종족 선택 창, 종족 카드를 늘어놓고 고른 종족의 설명과 종족 카드 10장을 보여 주며 계약·뒤로를 알린다
    public class FactionSelectUI : MonoBehaviour
    {
        private const int CARD_SLOTS = 10;   // 종족마다 카드 10장 (기획서 15장)
        private const int CARD_COLUMNS = 5;

        private static readonly Color DarkBase = new Color(0.1f, 0.09f, 0.14f, 1f);

        [SerializeField] private GameObject root;
        [SerializeField] private List<FactionData> factions = new List<FactionData>();

        [SerializeField] private RectTransform factionRow;   // 종족 카드를 늘어놓을 곳 (가로 레이아웃)
        [SerializeField] private Button factionTemplate;     // 꺼 둔 종족 카드 원본 (자식: Header 이미지, Name·Summary 글)
        private readonly List<Button> factionButtons = new List<Button>();

        [SerializeField] private TMP_Text detailTitle;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button backButton;
        private FactionData selected;

        [SerializeField] private PartCardView cardPrefab;
        [SerializeField] private RectTransform cardGrid;                       // 카드를 놓을 곳, 원점이 윗줄 카드 아래 가운데
        [SerializeField] private Vector2 cardGap = new Vector2(180f, 250f);   // 카드 사이 가로·세로 간격
        [SerializeField, Min(1f)] private float hoverScale = 1.4f;           // 마우스를 올린 카드를 키울 배율
        private readonly List<PartCardView> cards = new List<PartCardView>();

        public event Action<EFaction> OnConfirmed;   // 고른 종족과 계약함
        public event Action OnBack;                  // 타이틀로 돌아감

        /// <summary>종족 카드를 만들고 버튼을 잇는다.</summary>
        private void Awake()
        {
            factionTemplate.gameObject.SetActive(false);
            foreach (FactionData faction in factions)
            {
                Button button = Instantiate(factionTemplate, factionRow);
                button.gameObject.SetActive(true);
                Color color = FactionStyle.GetColor(faction.Faction);
                button.transform.Find("Header").GetComponent<Image>().color = color;
                button.image.color = Color.Lerp(DarkBase, color, 0.2f);
                button.transform.Find("Name").GetComponent<TMP_Text>().text = faction.DisplayName;
                button.transform.Find("Summary").GetComponent<TMP_Text>().text = faction.Summary;
                FactionData captured = faction;
                button.onClick.AddListener(() => Select(captured));
                factionButtons.Add(button);
            }
            for (int i = 0; i < CARD_SLOTS; i++) cards.Add(CreateCard(i));
            confirmButton.onClick.AddListener(HandleConfirm);
            backButton.onClick.AddListener(HandleBack);
            root.SetActive(false);
        }

        /// <summary>버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            foreach (Button button in factionButtons) button.onClick.RemoveAllListeners();
            confirmButton.onClick.RemoveListener(HandleConfirm);
            backButton.onClick.RemoveListener(HandleBack);
            foreach (PartCardView card in cards)
            {
                card.OnHoverEntered -= HandleCardHovered;
                card.OnHoverExited -= HandleCardUnhovered;
            }
        }

        /// <summary>카드 한 장을 만들어 5열 격자 자리에 놓고 마우스 올림을 잇는다.</summary>
        /// <param name="index">카드 자리 번호</param>
        /// <returns>만든 카드</returns>
        private PartCardView CreateCard(int index)
        {
            PartCardView card = Instantiate(cardPrefab, cardGrid);
            int column = index % CARD_COLUMNS;
            int row = index / CARD_COLUMNS;
            card.Rect.anchoredPosition = new Vector2((column - (CARD_COLUMNS - 1) * 0.5f) * cardGap.x, -row * cardGap.y);
            card.OnHoverEntered += HandleCardHovered;
            card.OnHoverExited += HandleCardUnhovered;
            return card;
        }

        /// <summary>창을 열고 처음 종족(이미 고른 적이 있으면 그 종족)을 고른다.</summary>
        /// <param name="previous">지난 판에 고른 종족, 없으면 null</param>
        public void Show(EFaction? previous)
        {
            root.SetActive(true);
            FactionData first = factions.Count > 0 ? factions[0] : null;
            foreach (FactionData faction in factions) if (previous.HasValue && faction.Faction == previous.Value) first = faction;
            if (first != null) Select(first);
        }

        /// <summary>창을 닫는다.</summary>
        public void Hide()
        {
            root.SetActive(false);
        }

        /// <summary>종족을 골라 종족 카드 크기·설명·카드 10장을 바꾼다 (없는 자리는 잠긴 카드).</summary>
        /// <param name="faction">고른 종족</param>
        private void Select(FactionData faction)
        {
            selected = faction;
            for (int i = 0; i < factionButtons.Count; i++) factionButtons[i].transform.localScale = Vector3.one * (factions[i] == faction ? 1.08f : 1f);
            detailTitle.text = $"<color=#{ColorUtility.ToHtmlStringRGB(FactionStyle.GetColor(faction.Faction))}>{faction.DisplayName}</color>";
            detailText.text = faction.Description;
            for (int i = 0; i < cards.Count; i++)
            {
                bool exists = i < faction.Cards.Count && faction.Cards[i] != null;
                if (exists) cards[i].Show(faction.Cards[i], string.Empty);
                else cards[i].ShowLocked(faction.Faction);
            }
            confirmButton.interactable = true;
        }

        /// <summary>고른 종족과 계약을 알린다.</summary>
        private void HandleConfirm()
        {
            if (selected == null) return;
            confirmButton.interactable = false;
            OnConfirmed?.Invoke(selected.Faction);
        }

        /// <summary>마우스를 올린 카드를 맨 위로 올리고 키운다.</summary>
        /// <param name="card">마우스를 올린 카드</param>
        private void HandleCardHovered(PartCardView card)
        {
            card.transform.SetAsLastSibling();
            card.transform.localScale = Vector3.one * hoverScale;
        }

        /// <summary>마우스가 나간 카드를 원래 크기로 돌린다.</summary>
        /// <param name="card">마우스가 나간 카드</param>
        private void HandleCardUnhovered(PartCardView card)
        {
            card.transform.localScale = Vector3.one;
        }

        /// <summary>뒤로를 알린다.</summary>
        private void HandleBack()
        {
            OnBack?.Invoke();
        }
    }
}
