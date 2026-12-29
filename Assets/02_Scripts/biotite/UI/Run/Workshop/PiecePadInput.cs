using System.Collections.Generic;
using GameInput;
using UnityEngine;
using UnityEngine.EventSystems;
using CastleSystem;

namespace UISystem
{
    // 패드로 상점·조립판·창고를 오가며 칸과 블록을 골라 기물 들기·회전·놓기·꺼내기·사기·상점 잠금을 한다
    public class PiecePadInput : IPieceInput
    {
        private const float SIDE_WEIGHT = 2f;   // 다음 블록을 고를 때 옆으로 벗어난 거리를 더 멀게 치는 비율

        // 고르는 곳, LB/RB로 이 순서대로 오간다
        private enum EZone
        {
            Shop,
            Board,
            Hand,
        }

        private static readonly Vector2Int[] steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        private readonly InputManager inputManager;
        private readonly CastleLayout layout;
        private readonly PieceCarrier pieceCarrier;

        private readonly CastleBoardView board;
        private readonly PartHandView hand;
        private readonly RunShopUI shopUI;

        private EZone zone = EZone.Board;
        private Vector2Int cell;        // 조립판에서 고른 칸, 든 동안은 놓일 왼쪽 위 칸
        private PartBlockView block;    // 상점·창고에서 고른 블록, 없으면 null

        private bool isLifted;          // 패드로 든 기물이 있는지
        private EZone sourceZone;       // 기물을 든 곳

        public Vector2 TooltipPosition => board.ToScreen(cell + Vector2.right * 0.5f);

        /// <summary>입력과 조작할 대상을 받고 조립판 가운데를 고른다.</summary>
        /// <param name="inputManager">게임 입력</param>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="pieceCarrier">기물을 들고 놓는 것</param>
        /// <param name="board">3D 조립판</param>
        /// <param name="hand">창고 블록 줄</param>
        /// <param name="shopUI">상점 창</param>
        public PiecePadInput(InputManager inputManager, CastleLayout layout, PieceCarrier pieceCarrier, CastleBoardView board, PartHandView hand, RunShopUI shopUI)
        {
            this.inputManager = inputManager;
            this.layout = layout;
            this.pieceCarrier = pieceCarrier;
            this.board = board;
            this.hand = hand;
            this.shopUI = shopUI;
            cell = layout.GridSize / 2;
            pieceCarrier.OnCarryChanged += HandleCarryChanged;
        }

        #region 고른 자리 보이기

        /// <inheritdoc/>
        public void Begin()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);   // 마우스로 누른 버튼이 A에 또 눌리지 않게
            KeepBlock();
            ShowFocus();
        }

        /// <inheritdoc/>
        public void End()
        {
            board.HideCursor();
            hand.Focus(null);
            shopUI.Focus(null);
        }

        /// <summary>고른 칸이나 블록만 밝힌다 (든 동안은 유령이 대신 보인다).</summary>
        private void ShowFocus()
        {
            End();
            if (pieceCarrier.IsCarrying) return;
            if (zone == EZone.Board) board.ShowCursor(cell);
            else if (zone == EZone.Hand) hand.Focus(block);
            else shopUI.Focus(block);
        }

        /// <summary>고른 블록이 사라졌으면 같은 곳의 첫 블록을, 그것도 없으면 조립판을 고른다.</summary>
        private void KeepBlock()
        {
            if (zone == EZone.Board || pieceCarrier.IsCarrying || IsShown(block)) return;
            block = FirstBlock(zone);
            if (block == null) zone = EZone.Board;
        }

        #endregion

        #region 들지 않은 동안

        /// <inheritdoc/>
        public PlacedPart FindHovered()
        {
            return zone == EZone.Board ? layout.Board.GetPartAt(cell) : null;
        }

        /// <inheritdoc/>
        public void TickHover(PlacedPart hovered)
        {
            bool isMissing = zone != EZone.Board && !IsShown(block);
            if (!isMissing && !HandleHoverInput(hovered)) return;
            KeepBlock();
            ShowFocus();
        }

        /// <summary>눌린 버튼 하나를 처리한다.</summary>
        /// <param name="hovered">고른 칸의 기물, 없으면 null</param>
        /// <returns>처리한 것이 있는지</returns>
        private bool HandleHoverInput(PlacedPart hovered)
        {
            if (inputManager.Move != Vector2Int.zero) MoveFocus(inputManager.Move, hovered);
            else if (inputManager.WasPressed(EPadButton.PreviousZone)) ChangeZone(-1);
            else if (inputManager.WasPressed(EPadButton.NextZone)) ChangeZone(1);
            else if (inputManager.WasPressed(EPadButton.Reroll)) shopUI.Reroll();
            else if (inputManager.WasPressed(EPadButton.Confirm) && zone == EZone.Board && hovered == null) ExpandLand();
            else if (inputManager.WasPressed(EPadButton.Confirm)) Lift(hovered);
            else if (inputManager.WasPressed(EPadButton.Turn)) TakeOutOrBuy(hovered);
            else if (inputManager.WasPressed(EPadButton.Lock) && zone == EZone.Shop) shopUI.ToggleLock(block);
            else return false;
            return true;
        }

        /// <summary>고른 기물을 들고, 상점·창고에서 들었으면 조립판으로 넘어간다.</summary>
        /// <param name="hovered">고른 칸의 기물, 없으면 null</param>
        private void Lift(PlacedPart hovered)
        {
            sourceZone = zone;
            if (zone == EZone.Board && hovered != null) pieceCarrier.LiftPlaced(hovered);
            else if (zone == EZone.Hand) pieceCarrier.LiftStored(block.Tag);
            else if (zone == EZone.Shop && block.IsInteractable) pieceCarrier.LiftOffer(block.Data, block.Tag);
            if (!pieceCarrier.IsCarrying) return;
            isLifted = true;
            if (zone == EZone.Board) cell = hovered.Position;
            if (zone == EZone.Hand) hand.SetHeld(block);
            if (zone == EZone.Shop) shopUI.SetHeld(block.Tag);
            zone = EZone.Board;
            ClampCarried();
        }

        /// <summary>고른 칸이 땅 바로 옆이면 확장권을 써서 그쪽으로 땅을 넓힌다.</summary>
        private void ExpandLand()
        {
            RectInt land = layout.Board.Land;
            Vector2Int side = cell - Vector2Int.Max(land.min, Vector2Int.Min(cell, land.max - Vector2Int.one));
            if (side.sqrMagnitude == 1) layout.TryExpand(side);
        }

        /// <summary>조립판이면 고른 기물을 창고로 꺼내고, 상점이면 바로 사서 창고에 넣는다.</summary>
        /// <param name="hovered">고른 칸의 기물, 없으면 null</param>
        private void TakeOutOrBuy(PlacedPart hovered)
        {
            if (zone == EZone.Board && hovered != null) layout.TryUninstall(hovered);
            else if (zone == EZone.Shop && block.IsInteractable) shopUI.TryBuy(block.Tag);
        }

        #endregion

        #region 든 동안

        /// <inheritdoc/>
        public void TickCarry()
        {
            if (inputManager.WasPressed(EPadButton.Turn)) pieceCarrier.Rotate();
            if (inputManager.WasPressed(EPadButton.PreviousZone)) ChangeZone(-1);
            else if (inputManager.WasPressed(EPadButton.NextZone)) ChangeZone(1);
            if (zone == EZone.Board && inputManager.Move != Vector2Int.zero) cell += ToGridStep(inputManager.Move);
            ClampCarried();
            if (zone == EZone.Board) pieceCarrier.MoveTo(EDropTarget.Board, cell, board.ToScreen(cell));
            else if (zone == EZone.Hand) pieceCarrier.MoveTo(EDropTarget.Hand, default, hand.DropPosition);
            else pieceCarrier.MoveTo(EDropTarget.Shop, default, shopUI.SellPosition);
            if (inputManager.WasPressed(EPadButton.Confirm)) Drop();
        }

        /// <summary>든 기물을 놓는다, 조립판의 놓을 수 없는 칸이면 계속 든다.</summary>
        private void Drop()
        {
            bool isOnBoard = zone == EZone.Board;
            if (isOnBoard && !pieceCarrier.IsPlaceable) return;
            Vector2Int placed = cell + pieceCarrier.Data.GetCells(pieceCarrier.Rotation)[0];
            pieceCarrier.Drop();
            if (isOnBoard)
            {
                zone = EZone.Board;
                cell = placed;
            }
            Begin();
        }

        /// <summary>패드로 든 기물을 내려놓았으면 숨긴 블록을 되돌리고 든 곳으로 돌아간다.</summary>
        private void HandleCarryChanged()
        {
            if (pieceCarrier.IsCarrying || !isLifted) return;
            isLifted = false;
            hand.SetHeld(null);
            shopUI.SetHeld(-1);
            zone = sourceZone;
        }

        /// <summary>든 기물이 격자를 벗어나지 않게 칸을 안으로 당긴다.</summary>
        private void ClampCarried()
        {
            Vector2Int size = pieceCarrier.Data.GetSize(pieceCarrier.Rotation);
            cell = Vector2Int.Max(Vector2Int.zero, Vector2Int.Min(cell, layout.GridSize - size));
        }

        #endregion

        #region 옮겨 다니기

        /// <summary>다음 곳으로 넘어간다 (들지 않았으면 고를 블록이 없는 곳은 건너뛴다).</summary>
        /// <param name="step">순서에서 옮길 방향 (1이나 -1)</param>
        private void ChangeZone(int step)
        {
            const int COUNT = 3;
            do zone = (EZone)(((int)zone + step + COUNT) % COUNT);
            while (!pieceCarrier.IsCarrying && zone != EZone.Board && FirstBlock(zone) == null);
            block = zone == EZone.Board ? null : FirstBlock(zone);
        }

        /// <summary>조립판이면 옆 칸이나 옆 기물로, 상점·창고면 그쪽의 가까운 블록으로 옮긴다.</summary>
        /// <param name="direction">화면에서의 방향 (위가 +y)</param>
        /// <param name="hovered">고른 칸의 기물, 없으면 null</param>
        private void MoveFocus(Vector2Int direction, PlacedPart hovered)
        {
            if (zone != EZone.Board)
            {
                List<PartBlockView> shown = new List<PartBlockView>();
                foreach (PartBlockView candidate in BlocksOf(zone)) if (IsShown(candidate)) shown.Add(candidate);
                int next = FindNext(shown.ConvertAll(candidate => (Vector2)candidate.Rect.position), shown.IndexOf(block), direction);
                if (next >= 0) block = shown[next];
                return;
            }
            Vector2Int step = ToGridStep(direction);
            Vector2Int target = cell + step;
            bool isPiece = hovered != null && !hovered.Data.IsPlank;   // 큰 기물은 한 번에 지나간다
            while (isPiece && IsInGrid(target) && layout.Board.GetPartAt(target) == hovered) target += step;
            if (IsInGrid(target)) cell = target;
        }

        /// <summary>그 방향에 있는 것 중 가장 가까운 자리를 찾는다 (옆으로 벗어난 만큼 멀게 친다).</summary>
        /// <param name="positions">자리들의 화면 좌표</param>
        /// <param name="current">지금 자리 번호</param>
        /// <param name="direction">방향 (위가 +y)</param>
        /// <returns>찾은 번호, 없으면 -1</returns>
        public static int FindNext(IReadOnlyList<Vector2> positions, int current, Vector2Int direction)
        {
            if (current < 0) return -1;
            int found = -1;
            float best = float.MaxValue;
            for (int i = 0; i < positions.Count; i++)
            {
                Vector2 offset = positions[i] - positions[current];
                float forward = Vector2.Dot(offset, direction);
                float side = Mathf.Abs(offset.x * direction.y - offset.y * direction.x);
                if (i == current || forward <= 1f || forward + side * SIDE_WEIGHT >= best) continue;
                best = forward + side * SIDE_WEIGHT;
                found = i;
            }
            return found;
        }

        /// <summary>화면에서의 방향과 가장 비슷하게 보이는 격자 방향을 구한다.</summary>
        /// <param name="direction">화면에서의 방향 (위가 +y)</param>
        /// <returns>격자에서 옮길 한 칸</returns>
        private Vector2Int ToGridStep(Vector2Int direction)
        {
            Vector2 origin = board.ToScreen(cell);
            Vector2Int found = Vector2Int.zero;
            float best = float.MinValue;
            foreach (Vector2Int step in steps)
            {
                float match = Vector2.Dot((board.ToScreen(cell + step) - origin).normalized, direction);
                if (match <= best) continue;
                best = match;
                found = step;
            }
            return found;
        }

        /// <summary>격자 안의 칸인지 본다.</summary>
        /// <param name="target">칸</param>
        /// <returns>격자 안인지</returns>
        private bool IsInGrid(Vector2Int target)
        {
            return target.x >= 0 && target.y >= 0 && target.x < layout.GridSize.x && target.y < layout.GridSize.y;
        }

        #endregion

        #region 블록 찾기

        /// <summary>그곳의 블록 목록을 준다.</summary>
        /// <param name="target">상점이나 창고</param>
        /// <returns>블록 목록 (꺼진 블록 포함)</returns>
        private IReadOnlyList<PartBlockView> BlocksOf(EZone target)
        {
            return target == EZone.Shop ? shopUI.Blocks : hand.Blocks;
        }

        /// <summary>그곳에 보이는 첫 블록을 찾는다.</summary>
        /// <param name="target">상점이나 창고</param>
        /// <returns>블록, 없으면 null</returns>
        private PartBlockView FirstBlock(EZone target)
        {
            foreach (PartBlockView candidate in BlocksOf(target)) if (IsShown(candidate)) return candidate;
            return null;
        }

        /// <summary>블록이 화면에 보이는지 본다.</summary>
        /// <param name="target">블록</param>
        /// <returns>보이는지</returns>
        private static bool IsShown(PartBlockView target)
        {
            return target != null && target.gameObject.activeInHierarchy;
        }

        #endregion
    }
}
