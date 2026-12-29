using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using CastleSystem;

namespace UISystem
{
    // 마우스 끌기·우클릭을 기물 들기·회전·놓기·꺼내기로 바꾼다
    public class PieceMouseInput : IPieceInput
    {
        private readonly CastleLayout layout;
        private readonly PieceCarrier pieceCarrier;

        private readonly CastleBoardView board;
        private readonly PartHandView hand;
        private readonly RunShopUI shopUI;

        private readonly float dragThreshold;   // 놓인 기물을 끌기로 보는 포인터 이동 (화면 픽셀)
        private PlacedPart pressedPart;         // 좌클릭을 누른 놓인 기물, 끌기 전이면 끌기 후보
        private Vector2 pressPosition;
        private Vector2 grabOffset;             // 누른 자리에서 기물 가운데까지 (화면 픽셀), 블록을 끌면 0

        private Vector2 pointer;   // 끄는 포인터 화면 좌표

        public Vector2 TooltipPosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

        /// <summary>조작할 대상을 받고 창고·상점 블록의 끌기를 구독한다.</summary>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="pieceCarrier">기물을 들고 놓는 것</param>
        /// <param name="board">3D 조립판</param>
        /// <param name="hand">창고 블록 줄</param>
        /// <param name="shopUI">상점 창</param>
        /// <param name="dragThreshold">끌기로 보는 포인터 이동 (화면 픽셀)</param>
        public PieceMouseInput(CastleLayout layout, PieceCarrier pieceCarrier, CastleBoardView board, PartHandView hand, RunShopUI shopUI, float dragThreshold)
        {
            this.layout = layout;
            this.pieceCarrier = pieceCarrier;
            this.board = board;
            this.hand = hand;
            this.shopUI = shopUI;
            this.dragThreshold = dragThreshold;
            hand.OnBlockBeginDragged += HandleBlockBeginDrag;
            hand.OnBlockDragged += HandleBlockDrag;
            hand.OnBlockEndDragged += HandleBlockEndDrag;
            shopUI.OnOfferBeginDragged += HandleOfferBeginDrag;
            shopUI.OnOfferDragged += HandleBlockDrag;
            shopUI.OnOfferEndDragged += HandleBlockEndDrag;
        }

        /// <summary>창고·상점 블록 구독을 푼다.</summary>
        public void Unbind()
        {
            hand.OnBlockBeginDragged -= HandleBlockBeginDrag;
            hand.OnBlockDragged -= HandleBlockDrag;
            hand.OnBlockEndDragged -= HandleBlockEndDrag;
            shopUI.OnOfferBeginDragged -= HandleOfferBeginDrag;
            shopUI.OnOfferDragged -= HandleBlockDrag;
            shopUI.OnOfferEndDragged -= HandleBlockEndDrag;
        }

        #region 매 프레임

        /// <summary>기물을 든 동안 우클릭 회전, 포인터 따라가기, 성에서 든 기물 놓기를 처리한다.</summary>
        public void TickCarry()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            if (mouse.rightButton.wasPressedThisFrame) pieceCarrier.Rotate();
            bool isFromBoard = pieceCarrier.Placed != null;   // 창고·상점 블록은 끌기 이벤트가 포인터와 놓기를 알린다
            if (isFromBoard) pointer = mouse.position.ReadValue();
            MoveToPointer();
            if (isFromBoard && mouse.leftButton.wasReleasedThisFrame) pieceCarrier.Drop();
        }

        /// <summary>기물을 들지 않은 동안 우클릭 꺼내기, 놓인 기물 끌기 시작을 처리한다.</summary>
        /// <param name="hovered">커서 아래 기물, 없으면 null</param>
        public void TickHover(PlacedPart hovered)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 position = mouse.position.ReadValue();
            if (mouse.rightButton.wasPressedThisFrame)
            {
                if (hovered != null) layout.TryUninstall(hovered);
                pressedPart = null;
                return;
            }
            if (mouse.leftButton.wasPressedThisFrame)
            {
                pressedPart = hovered;
                pressPosition = position;
                if (hovered != null) grabOffset = board.ToScreen(hovered.Position + (Vector2)(hovered.Size - Vector2Int.one) * 0.5f) - position;
            }
            if (pressedPart != null && mouse.leftButton.isPressed && (position - pressPosition).magnitude > dragThreshold)
            {
                pieceCarrier.LiftPlaced(pressedPart);
                pressedPart = null;
                return;
            }
            if (mouse.leftButton.wasReleasedThisFrame) pressedPart = null;
        }

        /// <summary>커서가 곧 고른 자리라 따로 보일 것이 없다.</summary>
        public void Begin()
        {
        }

        /// <summary>누르고 있던 기물을 잊는다.</summary>
        public void End()
        {
            pressedPart = null;
        }

        #endregion

        #region 창고·상점 블록 끌기

        /// <summary>끌기 시작한 창고 블록의 기물을 든다.</summary>
        /// <param name="block">끌기 시작한 블록</param>
        private void HandleBlockBeginDrag(PartBlockView block)
        {
            grabOffset = Vector2.zero;
            pieceCarrier.LiftStored(block.Tag);
        }

        /// <summary>끌기 시작한 상점 진열 기물을 든다.</summary>
        /// <param name="block">끌기 시작한 블록</param>
        private void HandleOfferBeginDrag(PartBlockView block)
        {
            grabOffset = Vector2.zero;
            pieceCarrier.LiftOffer(block.Data, block.Tag);
        }

        /// <summary>블록을 끄는 포인터를 기억한다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleBlockDrag(Vector2 screenPosition)
        {
            pointer = screenPosition;
        }

        /// <summary>끌던 블록의 기물을 놓은 자리에 놓는다.</summary>
        /// <param name="block">끌던 블록</param>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void HandleBlockEndDrag(PartBlockView block, Vector2 screenPosition)
        {
            if (!pieceCarrier.IsCarrying || pieceCarrier.Placed != null) return;
            pointer = screenPosition;
            MoveToPointer();
            pieceCarrier.Drop();
        }

        #endregion

        #region 포인터 아래 찾기

        /// <summary>커서 아래에 보이는 기물을 찾는다 (UI 위면 없음).</summary>
        /// <returns>기물, 없으면 null</returns>
        public PlacedPart FindHovered()
        {
            return Mouse.current != null && !IsOverUi() ? board.FindPart(Mouse.current.position.ReadValue()) : null;
        }

        /// <summary>포인터 아래가 상점·창고·조립판 중 어디인지 찾아, 잡은 자리를 지키며 든 기물을 옮긴다.</summary>
        private void MoveToPointer()
        {
            Vector2Int cell = default;
            Vector2 center = pointer + grabOffset;   // 든 기물 가운데가 놓일 화면 좌표
            EDropTarget target = EDropTarget.None;
            if (shopUI.IsOverSellArea(pointer)) target = EDropTarget.Shop;
            else if (hand.IsOverDropZone(pointer)) target = EDropTarget.Hand;
            else if (!IsOverUi() && board.TryGetCell(center, pieceCarrier.Data.GetSize(pieceCarrier.Rotation), out cell)) target = EDropTarget.Board;
            pieceCarrier.MoveTo(target, cell, center);
        }

        /// <summary>포인터가 UI 위인지 확인한다.</summary>
        /// <returns>UI 위인지</returns>
        private static bool IsOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        #endregion
    }
}
