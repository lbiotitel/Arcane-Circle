using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using WagonSystem;

namespace UISystem
{
    // 마차 조립 창, 상점·창고 블록과 3D 마차 사이 끌어 놓기(같은 기물 위면 레벨업)·우클릭 회전·꺼내기·상점에 놓아 팔기를 받아 WagonLayout을 바꾸고, 놓인 기물에 커서를 올리면 툴팁과 효과를 주고받는 기물을 보인다
    public class WagonWorkshopUI : MonoBehaviour
    {
        [SerializeField] private PartHandView hand;      // 창고 블록 줄
        [SerializeField] private WagonBoardView board;   // 3D 조립판 (칸 변환·타일·유령)
        [SerializeField] private RunShopUI shopUI;       // 기물을 놓으면 팔 상점 창

        [SerializeField, Min(1f)] private float dragThreshold = 8f;   // 놓인 기물을 끌기로 보는 포인터 이동 (화면 픽셀)
        private PlacedPart pressedPart;   // 좌클릭을 누른 놓인 기물, 끌기 전이면 끌기 후보
        private Vector2 pressPosition;

        [SerializeField, Min(0f)] private float hoverDelay = 0.1f;   // 툴팁이 뜰 때까지 커서가 머무는 시간 (초)
        private PlacedPart hoverPart;    // 툴팁을 보일 커서 아래 기물, 없으면 null
        private float hoverTime;         // 커서가 올라온 시각
        private PartTooltipUI tooltip;   // 떠 있는 툴팁, 없으면 null

        // 끄는 기물이 나온 곳
        private enum EDragSource
        {
            Placed,
            Hand,
            Shop,
        }

        private WagonPartData dragData;     // 끄는 기물, 끄는 중이 아니면 null
        private EDragSource dragSource;
        private PlacedPart dragPlaced;      // 마차에서 든 기물, 블록이면 null
        private int dragIndex;              // 창고 번호나 진열 칸 번호
        private int dragLevel;
        private int dragRotation;
        private Vector2 pointer;

        private PlacedPart linkedPart;   // 효과 표시를 띄운 기물 (끄는 중이면 놓을 자리의 임시 기물), 없으면 null

        private WagonLayout layout;
        private IReadOnlyList<FusionRecipe> fusions;   // 합체 목록
        private RunnerWagon wagon;

        /// <summary>패 이벤트를 구독한다.</summary>
        private void Awake()
        {
            hand.OnBlockBeginDragged += HandleBlockBeginDrag;
            hand.OnBlockDragged += HandleBlockDrag;
            hand.OnBlockEndDragged += HandleBlockEndDrag;
            shopUI.OnOfferBeginDragged += HandleOfferBeginDrag;
            shopUI.OnOfferDragged += HandleBlockDrag;
            shopUI.OnOfferEndDragged += HandleBlockEndDrag;
            shopUI.OnOfferHovered += HandleOfferHovered;
        }

        /// <summary>모델·패 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (layout != null) layout.OnChanged -= Refresh;
            hand.OnBlockBeginDragged -= HandleBlockBeginDrag;
            hand.OnBlockDragged -= HandleBlockDrag;
            hand.OnBlockEndDragged -= HandleBlockEndDrag;
            shopUI.OnOfferBeginDragged -= HandleOfferBeginDrag;
            shopUI.OnOfferDragged -= HandleBlockDrag;
            shopUI.OnOfferEndDragged -= HandleBlockEndDrag;
            shopUI.OnOfferHovered -= HandleOfferHovered;
        }

        /// <summary>창이 열리면 격자 타일을 보인다.</summary>
        private void OnEnable()
        {
            board.SetVisible(true);
        }

        /// <summary>창이 닫히면 끌기·누름·툴팁을 버리고 격자 타일을 숨긴다.</summary>
        private void OnDisable()
        {
            dragData = null;
            dragPlaced = null;
            pressedPart = null;
            linkedPart = null;
            shopUI.HideSellHint();
            hand.ShowDropZone(false, false);
            if (wagon != null) wagon.SetLifted(null);
            HideTooltip();
            board.SetVisible(false);
        }

        /// <summary>다룰 마차 조립 모델을 받아 조립판을 만들고 구독한다.</summary>
        /// <param name="target">마차 조립 모델</param>
        /// <param name="wagonModel">마차 모형 (툴팁의 전투 스탯)</param>
        /// <param name="recipes">합체 목록</param>
        public void Bind(WagonLayout target, RunnerWagon wagonModel, IReadOnlyList<FusionRecipe> recipes)
        {
            fusions = recipes;
            wagon = wagonModel;
            if (layout != null) layout.OnChanged -= Refresh;
            layout = target;
            layout.OnChanged += Refresh;
            board.Bind(layout);
            board.SetVisible(isActiveAndEnabled);
            Refresh();
        }

        /// <summary>끄는 중이면 회전·유령·놓기를, 아니면 커서 아래 기물의 툴팁·효과 표시와 우클릭 꺼내기·Alt 클릭 합체 잠금·끌기를 처리한다.</summary>
        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || layout == null) return;
            Vector2 position = mouse.position.ReadValue();
            if (dragData != null)
            {
                if (mouse.rightButton.wasPressedThisFrame) dragRotation = (dragRotation + 1) % 4;
                if (dragSource == EDragSource.Placed) pointer = position;
                UpdateGhost();
                if (dragSource == EDragSource.Placed && mouse.leftButton.wasReleasedThisFrame) FinishDrag(position);
                return;
            }
            PlacedPart hovered = PartAt(position);
            ShowLinks(hovered);
            UpdateTooltip(hovered);
            if (mouse.rightButton.wasPressedThisFrame)
            {
                if (hovered != null) layout.TryUninstall(hovered);
                pressedPart = null;
                return;
            }
            if (mouse.leftButton.wasPressedThisFrame && Keyboard.current != null && Keyboard.current.altKey.isPressed)
            {
                if (hovered != null) layout.ToggleLock(hovered);
                return;
            }
            if (mouse.leftButton.wasPressedThisFrame)
            {
                pressedPart = hovered;
                pressPosition = position;
            }
            if (pressedPart != null && mouse.leftButton.isPressed && (position - pressPosition).magnitude > dragThreshold)
            {
                BeginPlacedDrag(pressedPart, position);
                pressedPart = null;
                return;
            }
            if (mouse.leftButton.wasReleasedThisFrame) pressedPart = null;
        }

        /// <summary>커서가 머문 기물의 툴팁을 띄우고, 이미 떠 있으면 바로 바꾸며, 벗어나면 닫는다.</summary>
        /// <param name="part">커서 아래 기물, 없으면 null</param>
        private void UpdateTooltip(PlacedPart part)
        {
            if (part == null || !HasInfo(part.Data))
            {
                HideTooltip();
                return;
            }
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
        private static bool HasInfo(WagonPartData data)
        {
            return data.Kind != EWagonPartKind.Plank || data.Rules.Count > 0 || data.Abilities.Count > 0 || data.Stats.Count > 0 || data.RoundGold > 0f;
        }

        /// <summary>놓인 기물의 레벨·스탯 툴팁을 띄운다.</summary>
        /// <param name="part">커서 아래 기물</param>
        private void ShowTooltip(PlacedPart part)
        {
            if (tooltip == null) tooltip = Managers.UI.Popup.Open<PartTooltipUI>();
            tooltip.OpenUI(layout, part, wagon);
        }

        /// <summary>떠 있는 툴팁을 닫는다.</summary>
        private void HideTooltip()
        {
            if (tooltip != null && tooltip.IsOpen) Managers.UI.Popup.Close(tooltip);
            tooltip = null;
            hoverPart = null;
        }

        /// <summary>조립판 타일과 패를 다시 그린다.</summary>
        private void Refresh()
        {
            linkedPart = null;
            hoverPart = null;   // 떠 있는 툴팁은 다음 프레임에 새 값으로 다시 쓴다
            board.Refresh();
            RefreshStorage();
        }

        /// <summary>창고 기물을 같은 기물·레벨끼리 묶어 패의 블록 하나(첫 창고 번호·개수)으로 그린다.</summary>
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
                block.Show(stored.Data, stored.Level, Badge(stored.Level, count));
                block.Tag = i;
                seen.Add(stored);
            }
            hand.HideFrom(seen.Count);
        }

        /// <summary>창고 블록 아래 글을 만든다 (레벨 1과 한 개는 쓰지 않는다).</summary>
        /// <param name="level">레벨</param>
        /// <param name="count">개수</param>
        /// <returns>"Lv3 ×2" 같은 글</returns>
        private static string Badge(int level, int count)
        {
            string levelText = level > 1 ? $"<color=#FFD54A>Lv{level}</color>" : string.Empty;
            string countText = count > 1 ? $"×{count}" : string.Empty;
            return $"{levelText} {countText}".Trim();
        }

        /// <summary>들 수 있는 놓인 기물이면 끌기를 시작한다.</summary>
        /// <param name="part">누른 기물</param>
        /// <param name="position">포인터 화면 좌표</param>
        private void BeginPlacedDrag(PlacedPart part, Vector2 position)
        {
            if (!layout.CanLift(part)) return;
            pointer = position;
            StartDrag(EDragSource.Placed, part.Data, part, -1, part.Level);
            wagon.SetLifted(part);
        }

        /// <summary>패의 블록 끌기를 시작한다.</summary>
        /// <param name="block">끌기 시작한 블록</param>
        private void HandleBlockBeginDrag(PartBlockView block)
        {
            StartDrag(EDragSource.Hand, block.Data, null, block.Tag, layout.Storage[block.Tag].Level);
        }

        /// <summary>상점 진열 기물 끌기를 시작한다 (놓을 때 산다).</summary>
        /// <param name="block">끌기 시작한 블록</param>
        private void HandleOfferBeginDrag(PartBlockView block)
        {
            StartDrag(EDragSource.Shop, block.Data, null, block.Tag, 1);
        }

        /// <summary>마우스를 올린 상점 기물과 합칠 수 있는 놓인 기물을 알린다.</summary>
        /// <param name="data">마우스를 올린 진열 기물, 벗어났으면 null</param>
        private void HandleOfferHovered(WagonPartData data)
        {
            linkedPart = null;
            if (data == null) board.Refresh();
            else board.ShowMergeable(layout.GetMergeable(data, fusions));
        }

        /// <summary>끄는 기물을 정하고, 판자면 빈 칸을 보이고, 우리 기물이면 팔 값을 보인다.</summary>
        /// <param name="source">나온 곳</param>
        /// <param name="data">끄는 기물</param>
        /// <param name="placed">마차에서 든 기물, 블록이면 null</param>
        /// <param name="index">창고 번호나 진열 칸 번호</param>
        /// <param name="level">레벨</param>
        private void StartDrag(EDragSource source, WagonPartData data, PlacedPart placed, int index, int level)
        {
            dragData = data;
            dragPlaced = placed;
            dragSource = source;
            dragIndex = index;
            dragLevel = level;
            dragRotation = placed != null ? placed.Rotation : 0;
            HideTooltip();
            linkedPart = null;
            board.SetEmptyVisible(data.Kind == EWagonPartKind.Plank);
            if (source != EDragSource.Shop) shopUI.ShowSellHint(data, level, placed != null ? placed.Growth : layout.Storage[index].Growth);
        }

        /// <summary>블록을 끄는 포인터를 기억한다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleBlockDrag(Vector2 screenPosition)
        {
            pointer = screenPosition;
        }

        /// <summary>블록 끌기를 끝낸다.</summary>
        /// <param name="block">끌던 블록</param>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void HandleBlockEndDrag(PartBlockView block, Vector2 screenPosition)
        {
            if (dragData != null && dragSource != EDragSource.Placed) FinishDrag(screenPosition);
        }

        /// <summary>든 기물을 그 칸에 놓으면 마차에서 꺼내는 것인지 확인한다 (놓을 수 없고 모두 바닥 밖).</summary>
        /// <param name="cell">왼쪽 위 칸</param>
        /// <returns>꺼내는 것인지</returns>
        private bool IsTakingOut(Vector2Int cell)
        {
            return !layout.CanPlace(dragData, cell, dragRotation, dragPlaced) && layout.IsOffDeck(dragData, cell, dragRotation, dragPlaced);
        }

        /// <summary>마차 위면 놓일 칸이나 겹칠 기물에 유령을, 그 밖이면 포인터에 든 모형을 띄우고, 창고나 거북 위면 그곳을 밝힌다.</summary>
        private void UpdateGhost()
        {
            bool overHand = hand.IsOverDropZone(pointer);
            bool overShop = shopUI.IsOverSellArea(pointer);
            hand.ShowDropZone(true, overHand);
            shopUI.SetSellHovered(overShop && dragSource != EDragSource.Shop);
            Vector2Int size = dragData.GetSize(dragRotation);
            Vector2Int cell = default;
            bool onBoard = !overHand && !overShop && TryGetBoardCell(pointer, size, out cell);
            PlacedPart target = onBoard ? MergeTarget(pointer) : null;
            if (target == null && dragPlaced != null && onBoard) onBoard = !IsTakingOut(cell);
            bool placeable = target == null && onBoard && layout.CanPlace(dragData, cell, dragRotation, dragPlaced);
            if (target != null) board.ShowGhost(target.Cells, target.Position, true);
            else if (onBoard) board.ShowGhost(dragData.GetCells(dragRotation), cell, placeable, dragData.GetModel(dragLevel), size, dragRotation);
            else board.ShowHeld(pointer, dragData, dragLevel, dragRotation);
            ShowDragLinks(cell, placeable);
        }

        /// <summary>기물과 효과를 주고받는 칸·기물을 보인다 (같은 기물이면 그대로 둔다).</summary>
        /// <param name="part">볼 기물, null이면 표시를 지운다</param>
        private void ShowLinks(PlacedPart part)
        {
            if (linkedPart == part) return;
            linkedPart = part;
            if (part == null) board.Refresh();
            else board.ShowLinks(new PieceLinks(layout, part, dragPlaced), part);
        }

        /// <summary>끄는 기물을 그 자리에 놓았을 때의 효과를 미리 보인다.</summary>
        /// <param name="cell">왼쪽 위 칸</param>
        /// <param name="placeable">놓을 수 있는 자리인지, 아니면 표시를 지운다</param>
        private void ShowDragLinks(Vector2Int cell, bool placeable)
        {
            if (!placeable) ShowLinks(null);
            else if (linkedPart == null || linkedPart == dragPlaced || linkedPart.Data != dragData || linkedPart.Position != cell || linkedPart.Rotation != dragRotation) ShowLinks(new PlacedPart(dragData, cell, dragRotation));
        }

        /// <summary>끌기를 끝내고 놓은 곳에 따라 팔거나, 창고에 넣거나, 마차에 놓거나 겹친다.</summary>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void FinishDrag(Vector2 screenPosition)
        {
            PlacedPart mergeTarget = MergeTarget(screenPosition);
            WagonPartData data = dragData;
            PlacedPart placed = dragPlaced;
            bool onBoard = TryGetBoardCell(screenPosition, data.GetSize(dragRotation), out Vector2Int cell);
            bool takingOut = placed != null && (!onBoard || IsTakingOut(cell));
            dragData = null;
            dragPlaced = null;
            wagon.SetLifted(null);
            linkedPart = null;
            board.SetEmptyVisible(false);
            hand.ShowDropZone(false, false);
            shopUI.HideSellHint();
            if (shopUI.IsOverSellArea(screenPosition)) SellDragged(placed);
            else if (hand.IsOverDropZone(screenPosition)) StoreDragged(placed);
            else if (mergeTarget != null) MergeDragged(placed, mergeTarget);
            else if (takingOut) layout.TryUninstall(placed);
            else if (onBoard) PlaceDragged(data, placed, cell);
            board.HideGhost();
        }

        /// <summary>우리 기물이면 팔고 든 모형을 상인에게 준다 (상점 기물이면 사지 않는다).</summary>
        /// <param name="placed">마차에서 든 기물, 블록이면 null</param>
        private void SellDragged(PlacedPart placed)
        {
            if (dragSource != EDragSource.Shop && shopUI.Sell(placed, dragIndex)) shopUI.TakeIn(board.ReleaseModel());
        }

        /// <summary>상점 기물이면 사고 놓인 기물이면 떼어 창고에 넣는다.</summary>
        /// <param name="placed">마차에서 든 기물, 블록이면 null</param>
        private void StoreDragged(PlacedPart placed)
        {
            if (dragSource == EDragSource.Shop) shopUI.TryBuy(dragIndex);
            else if (placed != null) layout.TryUninstall(placed);
        }

        /// <summary>같은 기물 위에 겹쳐 레벨을 올린다 (상점 기물이면 먼저 산다).</summary>
        /// <param name="placed">마차에서 든 기물, 블록이면 null</param>
        /// <param name="target">겹칠 기물</param>
        private void MergeDragged(PlacedPart placed, PlacedPart target)
        {
            if (placed != null) layout.TryMergePlaced(placed, target);
            else if (TryTakeBlock()) layout.TryMergeFromStorage(dragIndex, target);
        }

        /// <summary>그 칸에 놓거나 옮긴다 (상점 기물이면 놓을 수 있을 때만 산다).</summary>
        /// <param name="data">끌던 기물</param>
        /// <param name="placed">마차에서 든 기물, 블록이면 null</param>
        /// <param name="cell">왼쪽 위 칸</param>
        private void PlaceDragged(WagonPartData data, PlacedPart placed, Vector2Int cell)
        {
            if (placed != null) layout.TryMove(placed, cell, dragRotation);
            else if (layout.CanPlace(data, cell, dragRotation) && TryTakeBlock()) layout.TryInstall(dragIndex, cell, dragRotation);
        }

        /// <summary>상점 기물이면 사서 창고 번호로 바꾼다.</summary>
        /// <returns>창고에 있는 기물이 되었는지</returns>
        private bool TryTakeBlock()
        {
            if (dragSource != EDragSource.Shop) return true;
            if (!shopUI.TryBuy(dragIndex)) return false;
            dragIndex = layout.Storage.Count - 1;
            return true;
        }

        /// <summary>포인터 아래 놓인 기물이 끄는 기물과 같아 겹칠 수 있으면 그 기물을 돌려준다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        /// <returns>겹칠 기물, 없으면 null</returns>
        private PlacedPart MergeTarget(Vector2 screenPosition)
        {
            if (dragData == null || !TryGetBoardCell(screenPosition, Vector2Int.one, out Vector2Int cell)) return null;
            PlacedPart target = layout.GetTopAt(cell);
            return target != dragPlaced && layout.CanMerge(dragData, target) ? target : null;
        }

        /// <summary>포인터 아래 칸의 윗층 기물, 없으면 그 칸의 판자를 찾는다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        /// <returns>기물, 없으면 null</returns>
        private PlacedPart PartAt(Vector2 screenPosition)
        {
            return TryGetBoardCell(screenPosition, Vector2Int.one, out Vector2Int cell) ? layout.GetPartAt(cell) : null;
        }

        /// <summary>포인터가 UI 위가 아니면 조립판에서 칸을 구한다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        /// <param name="size">기물 감싸는 크기</param>
        /// <param name="cell">왼쪽 위 칸</param>
        /// <returns>마차 격자 위인지</returns>
        private bool TryGetBoardCell(Vector2 screenPosition, Vector2Int size, out Vector2Int cell)
        {
            cell = default;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return false;
            return board.TryGetCell(screenPosition, size, out cell);
        }
    }
}
