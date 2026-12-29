using System.Collections.Generic;
using GameInput;
using UnityEngine;
using CastleSystem;

namespace UISystem
{
    // 성 조립 창, 마우스와 패드 중 지금 쓰는 것으로 기물을 들고 놓게 하고, 커서를 올린 기물의 툴팁과 효과를 주고받는 기물을 보인다
    public class CastleWorkshopUI : MonoBehaviour
    {
        [SerializeField] private PartHandView hand;      // 창고 블록 줄
        [SerializeField] private CastleBoardView board;   // 3D 조립판 (칸 변환·타일·유령)
        [SerializeField] private RunShopUI shopUI;       // 기물을 놓으면 팔 상점 창
        [SerializeField] private FusionLinkView fusionLinks;   // 합체될 재료를 잇는 선
        [SerializeField] private LandExpandUI landExpandUI;    // 토지 확장권으로 땅을 넓히는 버튼

        [SerializeField, Min(1f)] private float dragThreshold = 8f;   // 놓인 기물을 끌기로 보는 포인터 이동 (화면 픽셀)
        private PieceCarrier pieceCarrier;
        private PieceMouseInput pieceMouseInput;
        private PiecePadInput piecePadInput;
        private IPieceInput pieceInput;       // 지금 쓰는 조작 방식

        private bool isBlocked;               // 패드 조작이 막혀 있는지
        private InputManager inputManager;
        private UIContainer uiContainer;

        [SerializeField, Min(0f)] private float hoverDelay = 0.1f;   // 툴팁이 뜰 때까지 커서가 머무는 시간 (초)
        private PlacedPart hoverPart;    // 툴팁을 보일 커서 아래 기물, 없으면 null
        private float hoverTime;         // 커서가 올라온 시각
        private PartTooltipUI tooltip;   // 떠 있는 툴팁, 없으면 null

        private PlacedPart linkedPart;   // 효과 표시를 띄운 기물 (든 중이면 놓을 자리의 임시 기물), 없으면 null

        private CastleLayout layout;
        private IReadOnlyList<FusionRecipe> fusions;   // 합체 목록
        private CastleController castleController;

        #region 준비와 정리

        /// <summary>창고·상점 블록에 마우스를 올린 것을 구독한다.</summary>
        private void Awake()
        {
            hand.OnBlockHovered += HandlePieceHovered;
            shopUI.OnOfferHovered += HandlePieceHovered;
        }

        /// <summary>모델·블록·마우스 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (layout != null) layout.OnChanged -= Refresh;
            pieceMouseInput?.Unbind();
            hand.OnBlockHovered -= HandlePieceHovered;
            shopUI.OnOfferHovered -= HandlePieceHovered;
        }

        /// <summary>창이 열리면 격자 타일과 합체 선을 보이고 지금 쓰는 장치로 조작을 시작한다.</summary>
        private void OnEnable()
        {
            inputManager = Managers.Input;
            uiContainer = Managers.UI;
            inputManager.OnDeviceChanged += SelectInput;
            uiContainer.BackHandler = HandleBack;
            board.SetVisible(true);
            ShowFusions();
            if (layout != null) SelectInput();
        }

        /// <summary>창이 닫히면 든 기물·누름·툴팁을 버리고 격자 타일과 합체 선을 숨긴다.</summary>
        private void OnDisable()
        {
            inputManager.OnDeviceChanged -= SelectInput;
            uiContainer.BackHandler = null;
            pieceInput?.End();
            pieceCarrier?.Release();
            linkedPart = null;
            HideTooltip();
            board.SetVisible(false);
            fusionLinks.Hide();
        }

        /// <summary>다룰 성 조립 모델을 받아 조립판을 만들고 구독한다.</summary>
        /// <param name="target">성 조립 모델</param>
        /// <param name="castleModel">성 모형 (툴팁의 전투 스탯)</param>
        /// <param name="recipes">합체 목록</param>
        public void Bind(CastleLayout target, CastleController castleModel, IReadOnlyList<FusionRecipe> recipes)
        {
            fusions = recipes;
            castleController = castleModel;
            if (layout != null) layout.OnChanged -= Refresh;
            layout = target;
            layout.OnChanged += Refresh;
            board.Bind(layout);
            landExpandUI.Bind(layout);
            pieceMouseInput?.Unbind();
            pieceCarrier = new PieceCarrier(layout, castleController, fusions, board, hand, shopUI);
            pieceCarrier.OnCarryChanged += HandleCarryChanged;
            pieceMouseInput = new PieceMouseInput(layout, pieceCarrier, board, hand, shopUI, dragThreshold);
            piecePadInput = new PiecePadInput(Managers.Input, layout, pieceCarrier, board, hand, shopUI);
            board.SetVisible(isActiveAndEnabled);
            Refresh();
            if (isActiveAndEnabled) SelectInput();
        }

        #endregion

        #region 매 프레임과 다시 그리기

        /// <summary>기물을 들었으면 옮기며 놓았을 때의 효과를, 아니면 커서 아래 기물의 툴팁과 효과를 보인다.</summary>
        private void Update()
        {
            if (layout == null || CheckBlocked()) return;
            if (pieceCarrier.IsCarrying)
            {
                pieceInput.TickCarry();
                if (pieceCarrier.IsCarrying) ShowCarryLinks();
                return;
            }
            PlacedPart hovered = pieceInput.FindHovered();
            ShowLinks(hovered);
            UpdateTooltip(hovered);
            pieceInput.TickHover(hovered);
        }

        /// <summary>조립판 타일과 패를 다시 그린다.</summary>
        private void Refresh()
        {
            linkedPart = null;
            hoverPart = null;   // 떠 있는 툴팁은 다음 프레임에 새 값으로 다시 쓴다
            board.Refresh();
            landExpandUI.Refresh();
            RefreshStorage();
            ShowFusions();
        }

        /// <summary>창이 열려 있으면 대결을 마치면 합체될 재료끼리 선으로 잇는다.</summary>
        private void ShowFusions()
        {
            if (layout == null || !isActiveAndEnabled) return;
            fusionLinks.Show(layout, layout.Fusion.GetGroups(fusions));
        }

        /// <summary>창고 기물을 같은 기물끼리 묶어 패의 블록 하나(첫 창고 번호·개수)으로 그린다.</summary>
        private void RefreshStorage()
        {
            List<StoredPart> seen = new List<StoredPart>();
            for (int i = 0; i < layout.Storage.Count; i++)
            {
                StoredPart stored = layout.Storage[i];
                if (seen.Exists(stored.IsSame)) continue;
                int count = 0;
                foreach (StoredPart other in layout.Storage) if (stored.IsSame(other)) count++;
                PartBlockView block = hand.Get(seen.Count);
                block.Show(stored.Data, count > 1 ? $"×{count}" : string.Empty);
                block.Tag = i;
                seen.Add(stored);
            }
            hand.HideFrom(seen.Count);
        }

        #endregion

        #region 조작 방식 바꾸기

        /// <summary>하던 조작을 멈추고 마지막으로 쓴 장치의 조작 방식으로 바꾼다.</summary>
        private void SelectInput()
        {
            if (layout == null) return;
            StopInput();
            pieceInput = inputManager.IsPad ? piecePadInput : pieceMouseInput;
            isBlocked = false;
            pieceInput.Begin();
        }

        /// <summary>고른 자리와 든 기물과 툴팁을 치운다.</summary>
        private void StopInput()
        {
            pieceInput?.End();
            if (pieceCarrier.IsCarrying) pieceCarrier.Cancel();
            HideTooltip();
        }

        /// <summary>팝업이 떠 있으면 패드 조작을 막는다 (마우스는 팝업이 스스로 가린다).</summary>
        /// <returns>이번 프레임의 조작을 버릴지 (막힌 것이 풀린 프레임 포함)</returns>
        private bool CheckBlocked()
        {
            bool shouldBlock = inputManager.IsPad && uiContainer.IsOpen;
            if (shouldBlock == isBlocked) return isBlocked;
            isBlocked = shouldBlock;
            if (isBlocked) StopInput();
            else pieceInput.Begin();
            return true;
        }

        /// <summary>기물을 들고 있으면 뒤로를 받아 제자리로 되돌린다.</summary>
        /// <returns>뒤로를 받았는지</returns>
        private bool HandleBack()
        {
            if (pieceCarrier == null || !pieceCarrier.IsCarrying) return false;
            pieceCarrier.Cancel();
            pieceInput.Begin();
            return true;
        }

        #endregion

        #region 툴팁

        /// <summary>커서가 머문 기물의 툴팁을 띄우고, 이미 떠 있으면 바로 바꾸며, 벗어나면 닫는다.</summary>
        /// <param name="part">커서 아래 기물, 없으면 null</param>
        private void UpdateTooltip(PlacedPart part)
        {
            if (part == null || !HasInfo(part.Data))
            {
                HideTooltip();
                return;
            }
            if (tooltip != null) tooltip.Pointer = pieceInput.TooltipPosition;
            if (part != hoverPart)
            {
                hoverPart = part;
                if (tooltip != null) ShowTooltip(part);
                else hoverTime = Time.unscaledTime;
            }
            else if (tooltip == null && Time.unscaledTime - hoverTime >= hoverDelay) ShowTooltip(part);
        }

        /// <summary>툴팁에 쓸 것이 있는 기물인지 확인한다 (효과 없는 판자는 뺀다).</summary>
        /// <param name="data">기물</param>
        /// <returns>쓸 것이 있는지</returns>
        private static bool HasInfo(PieceData data)
        {
            return !data.IsPlank || data.Passives.Count > 0 || data.Abilities.Count > 0 || data.Stats.Count > 0 || data.RoundGold > 0f;
        }

        /// <summary>놓인 기물의 스탯 툴팁을 띄운다.</summary>
        /// <param name="part">커서 아래 기물</param>
        private void ShowTooltip(PlacedPart part)
        {
            if (tooltip == null) tooltip = Managers.UI.Popup.Open<PartTooltipUI>();
            tooltip.Pointer = pieceInput.TooltipPosition;
            tooltip.OpenUI(layout, part, castleController);
        }

        /// <summary>떠 있는 툴팁을 닫는다.</summary>
        private void HideTooltip()
        {
            if (tooltip != null && tooltip.IsOpen) Managers.UI.Popup.Close(tooltip);
            tooltip = null;
            hoverPart = null;
        }

        #endregion

        #region 효과·합체 표시

        /// <summary>마우스를 올린 상점·창고 기물과 맞닿으면 합체하는 놓인 기물을 금색으로 알린다.</summary>
        /// <param name="data">마우스를 올린 기물, 벗어났으면 null</param>
        private void HandlePieceHovered(PieceData data)
        {
            if (pieceCarrier.IsCarrying) return;
            linkedPart = null;
            board.SetFusable(data != null ? layout.Fusion.GetFusable(data, fusions) : null);
            board.Refresh();
        }

        /// <summary>기물을 들거나 놓으면 툴팁을 닫고 효과 표시를 새로 그리게 한다.</summary>
        private void HandleCarryChanged()
        {
            HideTooltip();
            linkedPart = null;
        }

        /// <summary>기물과 효과를 주고받는 칸·기물을 보인다 (같은 기물이면 그대로 둔다).</summary>
        /// <param name="part">볼 기물, null이면 표시를 지운다</param>
        private void ShowLinks(PlacedPart part)
        {
            if (linkedPart == part) return;
            linkedPart = part;
            if (part == null) board.Refresh();
            else board.ShowLinks(new PieceLinks(layout.Board, part, pieceCarrier.Placed), part);
        }

        /// <summary>든 기물을 지금 칸에 놓았을 때의 효과를 미리 보인다 (놓을 수 없으면 지운다).</summary>
        private void ShowCarryLinks()
        {
            PieceData data = pieceCarrier.Data;
            Vector2Int cell = pieceCarrier.Cell;
            int rotation = pieceCarrier.Rotation;
            if (!pieceCarrier.IsPlaceable) ShowLinks(null);
            else if (linkedPart == null || linkedPart == pieceCarrier.Placed || linkedPart.Data != data || linkedPart.Position != cell || linkedPart.Rotation != rotation) ShowLinks(new PlacedPart(data, cell, rotation));
        }

        #endregion
    }
}
