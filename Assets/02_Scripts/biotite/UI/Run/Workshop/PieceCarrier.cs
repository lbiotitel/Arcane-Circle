using System;
using System.Collections.Generic;
using UnityEngine;
using WagonSystem;

namespace UISystem
{
    // 든 기물을 놓을 곳
    public enum EDropTarget
    {
        None,    // 어디도 아님 (마차에서 든 기물이면 꺼낸다)
        Board,
        Hand,
        Shop,
    }

    // 기물을 들고, 돌리고, 옮기고, 놓는다 (무엇으로 조작하는지는 모른다)
    public class PieceCarrier
    {
        private readonly WagonLayout layout;
        private readonly WagonController wagonController;
        private readonly IReadOnlyList<FusionRecipe> fusions;   // 합체 목록

        private readonly WagonBoardView board;
        private readonly PartHandView hand;
        private readonly RunShopUI shopUI;

        private bool isOffer;           // 상점 진열 기물인지 (놓을 때 산다)
        private int index;              // 창고 번호나 진열 칸 번호
        private PartBody liftedBody;    // 들어서 자리에서 숨긴 기물의 몸, 없으면 null

        private EDropTarget target;

        public WagonPartData Data { get; private set; }    // 든 기물, 들지 않았으면 null
        public PlacedPart Placed { get; private set; }     // 마차에서 든 기물, 창고·상점 기물이면 null
        public bool IsCarrying => Data != null;

        public int Rotation { get; private set; }
        public Vector2Int Cell { get; private set; }       // 놓일 왼쪽 위 칸
        public bool IsPlaceable { get; private set; }      // 지금 칸에 놓을 수 있는지

        public event Action OnCarryChanged;   // 기물을 들었거나 내려놓음

        /// <summary>다룰 모델과 놓을 곳들을 받는다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="wagonController">마차 모형</param>
        /// <param name="fusions">합체 목록</param>
        /// <param name="board">3D 조립판</param>
        /// <param name="hand">창고 블록 줄</param>
        /// <param name="shopUI">상점 창</param>
        public PieceCarrier(WagonLayout layout, WagonController wagonController, IReadOnlyList<FusionRecipe> fusions, WagonBoardView board, PartHandView hand, RunShopUI shopUI)
        {
            this.layout = layout;
            this.wagonController = wagonController;
            this.fusions = fusions;
            this.board = board;
            this.hand = hand;
            this.shopUI = shopUI;
        }

        #region 들기

        /// <summary>들 수 있는 놓인 기물이면 마차에서 든다.</summary>
        /// <param name="part">놓인 기물</param>
        public void LiftPlaced(PlacedPart part)
        {
            if (!layout.Board.CanLift(part)) return;
            Lift(part.Data, part, -1, false);
            SetLiftedBody(wagonController.FindBody(part));
        }

        /// <summary>창고 기물을 든다.</summary>
        /// <param name="storageIndex">창고 번호</param>
        public void LiftStored(int storageIndex)
        {
            Lift(layout.Storage[storageIndex].Data, null, storageIndex, false);
        }

        /// <summary>상점 진열 기물을 든다 (놓을 때 산다).</summary>
        /// <param name="data">진열 기물</param>
        /// <param name="offerIndex">진열 칸 번호</param>
        public void LiftOffer(WagonPartData data, int offerIndex)
        {
            Lift(data, null, offerIndex, true);
        }

        /// <summary>든 기물을 정하고, 합체 짝을 금색으로 보이고, 판자면 빈 칸을 보이고, 우리 기물이면 팔 값을 보인다.</summary>
        /// <param name="data">든 기물</param>
        /// <param name="placed">마차에서 든 기물, 창고·상점 기물이면 null</param>
        /// <param name="sourceIndex">창고 번호나 진열 칸 번호</param>
        /// <param name="isFromShop">상점 진열 기물인지</param>
        private void Lift(WagonPartData data, PlacedPart placed, int sourceIndex, bool isFromShop)
        {
            Data = data;
            Placed = placed;
            index = sourceIndex;
            isOffer = isFromShop;
            Rotation = placed != null ? placed.Rotation : 0;
            target = EDropTarget.None;
            Cell = default;
            IsPlaceable = false;
            OnCarryChanged?.Invoke();
            board.SetFusable(layout.Fusion.GetFusable(data, fusions, placed));
            board.SetEmptyVisible(data.IsPlank);
            if (!isOffer) shopUI.ShowSellHint(data, placed != null ? placed.Growth : layout.Storage[index].Growth);
        }

        /// <summary>먼저 든 기물을 되돌리고 새로 든 기물을 자리에서 숨긴다.</summary>
        /// <param name="body">든 기물의 몸, 없으면 되돌리기만 한다</param>
        private void SetLiftedBody(PartBody body)
        {
            if (liftedBody != null) liftedBody.SetLifted(false);
            liftedBody = body;
            if (liftedBody != null) liftedBody.SetLifted(true);
        }

        #endregion

        #region 돌리고 옮기기

        /// <summary>든 기물을 90도 돌린다.</summary>
        public void Rotate()
        {
            Rotation = (Rotation + 1) % 4;
        }

        /// <summary>놓을 곳을 바꾼다. 조립판이면 놓일 칸에 유령을, 그 밖이면 든 모형을 띄우고, 창고나 상점이면 그곳을 밝힌다.</summary>
        /// <param name="dropTarget">놓을 곳</param>
        /// <param name="cell">조립판이면 왼쪽 위 칸</param>
        /// <param name="screenPosition">조립판이 아니면 모형을 띄울 화면 좌표</param>
        public void MoveTo(EDropTarget dropTarget, Vector2Int cell, Vector2 screenPosition)
        {
            target = dropTarget;
            Cell = cell;
            hand.ShowDropZone(true, target == EDropTarget.Hand);
            shopUI.SetSellHovered(target == EDropTarget.Shop && !isOffer);
            bool isOnBoard = target == EDropTarget.Board && !IsTakingOut();
            IsPlaceable = isOnBoard && layout.CanPlace(Data, Cell, Rotation, Placed);
            if (isOnBoard) board.ShowGhost(Data.GetCells(Rotation), Cell, IsPlaceable, Data.Model, Data.GetSize(Rotation), Rotation);
            else board.ShowHeld(screenPosition, Data, Rotation);
        }

        /// <summary>지금 놓으면 마차에서 꺼내는 것인지 확인한다 (조립판 밖이거나, 놓을 수 없고 모두 바닥 밖).</summary>
        /// <returns>꺼내는 것인지</returns>
        private bool IsTakingOut()
        {
            if (Placed == null) return false;
            if (target != EDropTarget.Board) return true;
            return !layout.CanPlace(Data, Cell, Rotation, Placed) && layout.Board.IsOffDeck(Data, Cell, Rotation, Placed);
        }

        #endregion

        #region 놓기

        /// <summary>든 기물을 지금 놓을 곳에 따라 팔거나, 창고에 넣거나, 마차에서 꺼내거나, 마차에 놓는다.</summary>
        public void Drop()
        {
            WagonPartData data = Data;
            PlacedPart placed = Placed;
            bool isTakingOut = IsTakingOut();
            Release();
            board.SetFusable(null);
            board.SetEmptyVisible(false);
            if (target == EDropTarget.Shop) Sell(placed);
            else if (target == EDropTarget.Hand) Store(placed);
            else if (isTakingOut) layout.TryUninstall(placed);
            else if (target == EDropTarget.Board) Place(data, placed);
            board.HideGhost();
        }

        /// <summary>든 기물을 제자리로 되돌리고 창고·상점 표시를 끈다.</summary>
        public void Release()
        {
            Data = null;
            Placed = null;
            SetLiftedBody(null);
            hand.ShowDropZone(false, false);
            shopUI.HideSellHint();
            OnCarryChanged?.Invoke();
        }

        /// <summary>놓지 않고 제자리로 되돌리며 조립판의 표시까지 지운다.</summary>
        public void Cancel()
        {
            Release();
            board.SetFusable(null);
            board.SetEmptyVisible(false);
            board.HideGhost();
        }

        /// <summary>우리 기물이면 팔고 든 모형을 상인에게 준다 (상점 기물이면 사지 않는다).</summary>
        /// <param name="placed">마차에서 든 기물, 창고·상점 기물이면 null</param>
        private void Sell(PlacedPart placed)
        {
            if (!isOffer && shopUI.Sell(placed, index)) shopUI.TakeIn(board.ReleaseModel());
        }

        /// <summary>상점 기물이면 사고 놓인 기물이면 떼어 창고에 넣는다.</summary>
        /// <param name="placed">마차에서 든 기물, 창고·상점 기물이면 null</param>
        private void Store(PlacedPart placed)
        {
            if (isOffer) shopUI.TryBuy(index);
            else if (placed != null) layout.TryUninstall(placed);
        }

        /// <summary>지금 칸에 놓거나 옮긴다 (상점 기물이면 놓을 수 있을 때만 산다).</summary>
        /// <param name="data">들었던 기물</param>
        /// <param name="placed">마차에서 든 기물, 창고·상점 기물이면 null</param>
        private void Place(WagonPartData data, PlacedPart placed)
        {
            if (placed != null) layout.TryMove(placed, Cell, Rotation);
            else if (layout.CanPlace(data, Cell, Rotation) && TryTake()) layout.TryInstall(index, Cell, Rotation);
        }

        /// <summary>상점 기물이면 사서 창고 번호로 바꾼다.</summary>
        /// <returns>창고에 있는 기물이 되었는지</returns>
        private bool TryTake()
        {
            if (!isOffer) return true;
            if (!shopUI.TryBuy(index)) return false;
            index = layout.Storage.Count - 1;
            return true;
        }

        #endregion
    }
}
