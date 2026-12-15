using System;
using System.Collections.Generic;
using DG.Tweening;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 종족 선택 창, 왕 얼굴을 늘어놓고 고른 종족의 큰 왕·한 줄 설명·종족 카드 10장을 보여 주며 계약·뒤로를 알린다
    public class FactionSelectUI : MonoBehaviour
    {
        private const int CARD_SLOTS = 10;   // 종족마다 카드 10장 (기획서 15장)
        private const int CARD_COLUMNS = 5;

        private const float PANEL_TINT = 0.45f;   // 왕 뒤 면에 섞을 종족색 비율

        private static readonly Color DarkBase = new Color(0.1f, 0.09f, 0.14f, 1f);
        private static readonly Color UnselectedPlate = new Color(0.6f, 0.6f, 0.65f, 1f);
        private static readonly Color UnselectedKing = new Color(0.45f, 0.45f, 0.5f, 1f);

        [SerializeField] private GameObject root;
        [SerializeField] private List<FactionData> factions = new List<FactionData>();

        [SerializeField] private RectTransform kingRow;   // 작은 왕을 늘어놓을 곳 (가로 레이아웃)
        [SerializeField] private Button kingTemplate;     // 꺼 둔 왕 칸 원본 (자식에 UISpriteAnimator 하나)
        private readonly List<Button> kingButtons = new List<Button>();
        private readonly List<UISpriteAnimator> kings = new List<UISpriteAnimator>();
        [SerializeField] private RectTransform selectFrame;   // 고른 왕 칸을 감싸는 괄호 (왕 칸과 같은 부모)

        [SerializeField] private UISpriteAnimator bigKing;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private Image accentPanel;   // 큰 왕 뒤 종족색 면
        [SerializeField] private Image accentLine;    // 이름 아래 종족색 선
        private FactionData selected;

        [SerializeField, Min(0f)] private float switchDuration = 0.25f;   // 종족을 바꿀 때 움직이는 시간 (초)
        [SerializeField] private float kingSlide = 90f;                   // 큰 왕이 미끄러져 들어오는 거리
        private RectTransform bigKingRect;
        private Vector2 bigKingHome;
        private Sequence switchSequence;

        [SerializeField] private Button confirmButton;
        [SerializeField] private Button backButton;

        [SerializeField] private PartCardView cardPrefab;
        [SerializeField] private RectTransform cardGrid;                       // 카드를 놓을 곳, 원점이 윗줄 카드 아래 가운데
        [SerializeField] private Vector2 cardGap = new Vector2(180f, 250f);   // 카드 사이 가로·세로 간격
        [SerializeField, Min(1f)] private float hoverScale = 1.4f;           // 마우스를 올린 카드를 키울 배율
        private readonly List<PartCardView> cards = new List<PartCardView>();

        public event Action<EFaction> OnConfirmed;   // 고른 종족과 계약함
        public event Action OnBack;                  // 타이틀로 돌아감

        /// <summary>왕 칸과 종족 카드를 만들고 버튼을 잇는다.</summary>
        private void Awake()
        {
            kingTemplate.gameObject.SetActive(false);
            foreach (FactionData faction in factions)
            {
                Button button = Instantiate(kingTemplate, kingRow);
                button.gameObject.SetActive(true);
                FactionData captured = faction;
                button.onClick.AddListener(() => Select(captured));
                kingButtons.Add(button);
                UISpriteAnimator king = button.GetComponentInChildren<UISpriteAnimator>();
                king.Play(faction.KingFrames);
                kings.Add(king);
            }
            selectFrame.SetAsLastSibling();
            for (int i = 0; i < CARD_SLOTS; i++) cards.Add(CreateCard(i));
            confirmButton.onClick.AddListener(HandleConfirm);
            backButton.onClick.AddListener(HandleBack);
            bigKingRect = (RectTransform)bigKing.transform;
            bigKingHome = bigKingRect.anchoredPosition;
            root.SetActive(false);
        }

        /// <summary>버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            foreach (Button button in kingButtons) button.onClick.RemoveAllListeners();
            confirmButton.onClick.RemoveListener(HandleConfirm);
            backButton.onClick.RemoveListener(HandleBack);
            switchSequence?.Kill();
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
            confirmButton.interactable = true;
            LayoutRebuilder.ForceRebuildLayoutImmediate(kingRow);
            FactionData first = factions.Count > 0 ? factions[0] : null;
            foreach (FactionData faction in factions) if (previous.HasValue && faction.Faction == previous.Value) first = faction;
            if (first != null) Select(first);
            switchSequence?.Complete();
        }

        /// <summary>창을 닫는다.</summary>
        public void Hide()
        {
            root.SetActive(false);
        }

        /// <summary>종족을 골라 큰 왕·이름·한 줄 설명·카드를 바꾸고 고른 왕 칸만 밝힌다.</summary>
        /// <param name="faction">고른 종족</param>
        private void Select(FactionData faction)
        {
            if (selected == faction) return;
            selected = faction;
            int index = factions.IndexOf(faction);
            for (int i = 0; i < kingButtons.Count; i++)
            {
                kingButtons[i].image.color = i == index ? Color.white : UnselectedPlate;
                kings[i].SetColor(i == index ? Color.white : UnselectedKing);
            }
            bigKing.Play(faction.KingFrames);
            nameText.text = faction.DisplayName;
            summaryText.text = faction.Summary;
            ShowCards(faction);
            PlaySwitch(FactionStyle.GetColor(faction.Faction), kingButtons[index].transform.localPosition);
        }

        /// <summary>종족 카드 10장을 바꾼다 (없는 자리는 잠긴 카드).</summary>
        /// <param name="faction">고른 종족</param>
        private void ShowCards(FactionData faction)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                bool exists = i < faction.Cards.Count && faction.Cards[i] != null;
                if (exists) cards[i].Show(faction.Cards[i], string.Empty);
                else cards[i].ShowLocked(faction.Faction);
            }
        }

        /// <summary>큰 왕을 옆에서 밀어 넣고 괄호를 고른 칸으로 옮기며 종족색으로 물들인다.</summary>
        /// <param name="color">종족색</param>
        /// <param name="framePosition">괄호가 갈 자리 (왕 줄 로컬)</param>
        private void PlaySwitch(Color color, Vector3 framePosition)
        {
            switchSequence?.Kill();
            bigKingRect.anchoredPosition = bigKingHome + Vector2.left * kingSlide;
            switchSequence = DOTween.Sequence().SetUpdate(true)
                .Join(DOTween.To(() => bigKingRect.anchoredPosition, value => bigKingRect.anchoredPosition = value, bigKingHome, switchDuration).SetEase(Ease.OutCubic))
                .Join(selectFrame.DOLocalMove(framePosition, switchDuration).SetEase(Ease.OutCubic))
                .Join(DOTween.To(() => accentPanel.color, value => accentPanel.color = value, Color.Lerp(DarkBase, color, PANEL_TINT), switchDuration))
                .Join(DOTween.To(() => accentLine.color, value => accentLine.color = value, color, switchDuration));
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
