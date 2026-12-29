using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using GameInput;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CastleSystem;

namespace UISystem
{
    // 종족 선택 창, 왕 얼굴을 늘어놓고 고른 종족의 큰 왕·한 줄 설명·패시브·성·시작 기물을 보여 주며 계약·뒤로를 알린다 (패드는 좌우로 고르고 A로 계약, B로 뒤로)
    public class FactionSelectUI : MonoBehaviour
    {
        private const float PANEL_TINT = 0.45f;   // 왕과 성 뒤 면에 섞을 종족색 비율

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
        private UIContainer uiContainer;   // 뒤로를 받겠다고 알린 곳

        [SerializeField, Min(0f)] private float switchDuration = 0.25f;   // 종족을 바꿀 때 움직이는 시간 (초)
        [SerializeField] private float kingSlide = 90f;                   // 큰 왕이 미끄러져 들어오는 거리
        private RectTransform bigKingRect;
        private Vector2 bigKingHome;
        private Sequence switchSequence;

        [SerializeField] private Button confirmButton;
        [SerializeField] private Button backButton;

        [SerializeField] private TMP_Text passiveText;
        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("fortressView")] private FactionCastleView factionCastleView;

        [SerializeField] private List<PieceBookCell> starterPieces = new List<PieceBookCell>();   // 갖고 시작하는 기물, 첫째가 타워
        [SerializeField] private PartInfoTooltip tooltip;

        private int shownFrame;   // 창을 연 프레임, 창을 연 A로 바로 계약하지 않는다

        public event Action<EFaction> OnConfirmed;   // 고른 종족과 계약함
        public event Action OnBack;                  // 타이틀로 돌아감

        #region 준비와 정리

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
                button.onClick.AddListener(() => HandleKingClicked(captured));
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
            foreach (PieceBookCell piece in starterPieces)
            {
                piece.OnHoverEntered += ShowTooltip;
                piece.OnHoverExited += tooltip.Hide;
            }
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
            foreach (PieceBookCell piece in starterPieces)
            {
                piece.OnHoverEntered -= ShowTooltip;
                piece.OnHoverExited -= tooltip.Hide;
            }
            switchSequence?.Kill();
            ReleaseBack();
        }

        #endregion

        #region 열고 닫기

        /// <summary>창을 열고 처음 종족(이미 고른 적이 있으면 그 종족)을 고른다.</summary>
        /// <param name="previous">지난 판에 고른 종족, 없으면 null</param>
        public void Show(EFaction? previous)
        {
            root.SetActive(true);
            shownFrame = Time.frameCount;
            uiContainer = Managers.UI;
            uiContainer.BackHandler = HandleBackPressed;
            confirmButton.interactable = true;
            LayoutRebuilder.ForceRebuildLayoutImmediate(kingRow);
            FactionData first = factions.Count > 0 ? factions[0] : null;
            foreach (FactionData faction in factions) if (previous.HasValue && faction.Faction == previous.Value) first = faction;
            if (first != null) Select(first);
            switchSequence?.Complete();
        }

        /// <summary>성 촬영과 툴팁을 끄고 창을 닫는다.</summary>
        public void Hide()
        {
            ReleaseBack();
            selected = null;   // 다시 열 때 성을 새로 세운다
            factionCastleView.Hide();
            tooltip.Hide();
            root.SetActive(false);
        }

        /// <summary>클릭 소리를 내고 고른 종족과 계약을 알린다.</summary>
        private void HandleConfirm()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            if (selected == null) return;
            confirmButton.interactable = false;
            ReleaseBack();
            OnConfirmed?.Invoke(selected.Faction);
        }

        /// <summary>클릭 소리를 내고 뒤로를 알린다.</summary>
        private void HandleBack()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            OnBack?.Invoke();
        }

        /// <summary>B나 ESC를 누르면 뒤로를 알린다.</summary>
        /// <returns>늘 받는다</returns>
        private bool HandleBackPressed()
        {
            OnBack?.Invoke();
            return true;
        }

        /// <summary>이 창이 뒤로를 받고 있으면 그만 받는다.</summary>
        private void ReleaseBack()
        {
            if (uiContainer != null && uiContainer.BackHandler == HandleBackPressed) uiContainer.BackHandler = null;
        }

        #endregion

        #region 종족 보여 주기

        /// <summary>패드 좌우로 옆 종족을 고르고(끝에서는 반대쪽으로) A로 계약한다.</summary>
        private void Update()
        {
            if (selected == null || !confirmButton.interactable || uiContainer.IsOpen || Time.frameCount == shownFrame) return;
            if (Managers.Input.WasPressed(EPadButton.Confirm)) HandleConfirm();
            else if (Managers.Input.Move.x != 0) HandleKingClicked(factions[(IndexOf(selected) + Managers.Input.Move.x + factions.Count) % factions.Count]);
        }

        /// <summary>종족이 몇 번째 칸인지 찾는다.</summary>
        /// <param name="faction">종족</param>
        /// <returns>칸 번호, 없으면 0</returns>
        private int IndexOf(FactionData faction)
        {
            for (int i = 0; i < factions.Count; i++) if (factions[i] == faction) return i;
            return 0;
        }

        /// <summary>왕 칸을 누르면 클릭 소리를 내고 그 종족을 고른다.</summary>
        /// <param name="faction">누른 종족</param>
        private void HandleKingClicked(FactionData faction)
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            Select(faction);
        }

        /// <summary>종족을 골라 큰 왕·이름·한 줄 설명·패시브·성·시작 기물을 바꾸고 고른 왕 칸만 밝힌다.</summary>
        /// <param name="faction">고른 종족</param>
        private void Select(FactionData faction)
        {
            if (selected == faction) return;
            selected = faction;
            int index = IndexOf(faction);
            for (int i = 0; i < kingButtons.Count; i++)
            {
                kingButtons[i].image.color = i == index ? SelectedPlate : UnselectedPlate;
                kings[i].SetColor(i == index ? Color.white : UnselectedKing);
            }
            bigKing.Play(faction.KingFrames);
            nameText.text = faction.DisplayName;
            summaryText.text = faction.Summary;
            for (int i = 0; i < starterPieces.Count; i++) starterPieces[i].Show(faction.Starters[i]);
            passiveText.text = string.Join("\n", faction.Traits.Select(trait => AbilityText.Line(trait)));
            Color color = FactionStyle.GetColor(faction.Faction);
            factionCastleView.Show(faction, Color.Lerp(DarkBase, color, PANEL_TINT));
            PlaySwitch(color, kingButtons[index].transform.localPosition);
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

        /// <summary>마우스를 올린 기물의 설명을 사진 옆에 띄운다.</summary>
        /// <param name="piece">마우스를 올린 기물</param>
        private void ShowTooltip(PieceBookCell piece)
        {
            tooltip.Show((RectTransform)piece.transform, piece.Data, false);
        }

        #endregion
    }
}
