using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 종족 선택 창, 왕 얼굴을 늘어놓고 고른 종족의 큰 왕·한 줄 설명·시작 기물·패시브를 보여 주며 계약·뒤로를 알린다
    public class FactionSelectUI : MonoBehaviour
    {
        private const float PANEL_TINT = 0.45f;   // 왕 뒤 면에 섞을 종족색 비율

        private static readonly Color DarkBase = new Color(0.03f, 0.05f, 0.09f, 1f);
        private static readonly Color SelectedPlate = new Color(0.36f, 0.52f, 0.8f, 1f);
        private static readonly Color UnselectedPlate = new Color(0.16f, 0.22f, 0.34f, 1f);
        private static readonly Color UnselectedKing = new Color(0.45f, 0.45f, 0.5f, 1f);

        [SerializeField] private GameObject root;
        private IReadOnlyList<FactionData> factions;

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

        [SerializeField] private List<PieceView> starterPieces = new List<PieceView>();   // 갖고 시작하는 기물, 첫째가 타워
        [SerializeField] private TMP_Text passiveText;

        public event Action<EFaction> OnConfirmed;   // 고른 종족과 계약함
        public event Action OnBack;                  // 타이틀로 돌아감

        /// <summary>종족마다 왕 칸을 만든다.</summary>
        /// <param name="list">고를 수 있는 종족, 보일 순서대로</param>
        public void Init(IReadOnlyList<FactionData> list)
        {
            factions = list;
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
        }

        /// <summary>왕 칸 원본을 숨기고 버튼을 잇는다.</summary>
        private void Awake()
        {
            kingTemplate.gameObject.SetActive(false);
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

        /// <summary>종족을 골라 큰 왕·이름·한 줄 설명·시작 기물·패시브를 바꾸고 고른 왕 칸만 밝힌다.</summary>
        /// <param name="faction">고른 종족</param>
        private void Select(FactionData faction)
        {
            if (selected == faction) return;
            selected = faction;
            int index = 0;
            for (int i = 0; i < kingButtons.Count; i++)
            {
                if (factions[i] == faction) index = i;
            }
            for (int i = 0; i < kingButtons.Count; i++)
            {
                kingButtons[i].image.color = i == index ? SelectedPlate : UnselectedPlate;
                kings[i].SetColor(i == index ? Color.white : UnselectedKing);
            }
            bigKing.Play(faction.KingFrames);
            nameText.text = faction.DisplayName;
            summaryText.text = faction.Summary;
            for (int i = 0; i < starterPieces.Count; i++) starterPieces[i].Show(faction.Starters[i]);
            passiveText.text = string.Join("\n", faction.Passives.Select(passive => AbilityText.Line(passive, 1)));
            PlaySwitch(FactionStyle.GetColor(faction.Faction), kingButtons[index].transform.localPosition);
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

        /// <summary>뒤로를 알린다.</summary>
        private void HandleBack()
        {
            OnBack?.Invoke();
        }
    }
}
