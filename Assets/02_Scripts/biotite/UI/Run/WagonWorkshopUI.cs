using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using WagonSystem;

namespace UISystem
{
    // 마차 조립 창, 창고 블록 줄과 3D 마차 사이 끌어 놓기(같은 부품 위면 레벨업)·우클릭 회전·꺼내기를 받아 WagonLayout을 바꾸고, 놓인 부품을 꾹 누르면 툴팁만 띄운다
    public class WagonWorkshopUI : MonoBehaviour
    {
        [SerializeField] private PartHandView hand;      // 창고 블록 줄
        [SerializeField] private WagonBoardView board;   // 3D 조립판 (칸 변환·타일·유령)

        [SerializeField, Min(1f)] private float dragThreshold = 8f;   // 놓인 부품을 끌기로 보는 포인터 이동 (화면 픽셀)
        private PlacedPart pressedPart;   // 좌클릭을 누른 놓인 부품, 끌기 전이면 끌기·꾹 누르기 후보
        private Vector2 pressPosition;

        [SerializeField, Min(0f)] private float holdTime = 0.3f;   // 툴팁이 뜰 때까지 누르는 시간 (초)
        private float pressTime;
        private PartTooltipUI tooltip;   // 떠 있는 툴팁, 없으면 null

        private WagonPartData dragData;     // 끄는 부품, 끄는 중이 아니면 null
        private PlacedPart dragPlaced;      // 마차에서 든 부품, 패의 블록이면 null
        private int dragStorageIndex;       // 패의 블록이면 그 부품의 창고 번호
        private bool dragFromHand;
        private int dragRotation;
        private Vector2 pointer;

        private WagonLayout layout;
        private RunnerWagon wagon;

        /// <summary>패 이벤트를 구독한다.</summary>
        private void Awake()
        {
            hand.OnBlockBeginDragged += HandleBlockBeginDrag;
            hand.OnBlockDragged += HandleBlockDrag;
            hand.OnBlockEndDragged += HandleBlockEndDrag;
        }

        /// <summary>모델·패 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (layout != null) layout.OnChanged -= Refresh;
            hand.OnBlockBeginDragged -= HandleBlockBeginDrag;
            hand.OnBlockDragged -= HandleBlockDrag;
            hand.OnBlockEndDragged -= HandleBlockEndDrag;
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
            HideTooltip();
            board.SetVisible(false);
        }

        /// <summary>다룰 마차 조립 모델을 받아 조립판을 만들고 구독한다.</summary>
        /// <param name="target">마차 조립 모델</param>
        /// <param name="wagonModel">마차 모형 (툴팁의 전투 스탯)</param>
        public void Bind(WagonLayout target, RunnerWagon wagonModel)
        {
            wagon = wagonModel;
            if (layout != null) layout.OnChanged -= Refresh;
            layout = target;
            layout.OnChanged += Refresh;
            board.Bind(layout);
            board.SetVisible(isActiveAndEnabled);
            Refresh();
        }

        /// <summary>끄는 중이면 회전·유령·놓기를, 아니면 마차 위 부품의 우클릭 꺼내기·누름·끌기·꾹 누르기를 처리한다 (툴팁이 뜨면 뗄 때까지 끌 수 없다).</summary>
        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || layout == null) return;
            Vector2 position = mouse.position.ReadValue();
            if (dragData != null)
            {
                if (mouse.rightButton.wasPressedThisFrame) dragRotation = (dragRotation + 1) % 4;
                if (!dragFromHand) pointer = position;
                UpdateGhost();
                if (!dragFromHand && mouse.leftButton.wasReleasedThisFrame) FinishDrag(position);
                return;
            }
            if (mouse.rightButton.wasPressedThisFrame && tooltip == null)
            {
                PlacedPart part = PartAt(position);
                if (part != null) layout.TryUninstall(part);
                pressedPart = null;
                return;
            }
            if (mouse.leftButton.wasPressedThisFrame)
            {
                pressedPart = PartAt(position);
                pressPosition = position;
                pressTime = Time.unscaledTime;
            }
            if (pressedPart != null && tooltip == null && mouse.leftButton.isPressed && (position - pressPosition).magnitude > dragThreshold)
            {
                BeginPlacedDrag(pressedPart, position);
                pressedPart = null;
                return;
            }
            if (pressedPart != null && tooltip == null && mouse.leftButton.isPressed && Time.unscaledTime - pressTime >= holdTime) ShowTooltip(pressedPart);
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                pressedPart = null;
                HideTooltip();
            }
        }

        /// <summary>놓인 부품의 레벨·스탯 툴팁을 띄운다.</summary>
        /// <param name="part">꾹 누른 부품</param>
        private void ShowTooltip(PlacedPart part)
        {
            tooltip = Managers.UI.Popup.Open<PartTooltipUI>();
            tooltip.OpenUI(layout, part, wagon);
        }

        /// <summary>떠 있는 툴팁을 닫는다.</summary>
        private void HideTooltip()
        {
            if (tooltip != null && tooltip.IsOpen) Managers.UI.Popup.Close(tooltip);
            tooltip = null;
        }

        /// <summary>조립판 타일과 패를 다시 그린다.</summary>
        private void Refresh()
        {
            board.Refresh();
            RefreshStorage();
        }

        /// <summary>창고 부품을 같은 부품·레벨끼리 묶어 패의 블록 한 장(첫 창고 번호·개수)으로 그린다.</summary>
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

        /// <summary>들 수 있는 놓인 부품이면 끌기를 시작한다.</summary>
        /// <param name="part">누른 부품</param>
        /// <param name="position">포인터 화면 좌표</param>
        private void BeginPlacedDrag(PlacedPart part, Vector2 position)
        {
            if (!layout.CanLift(part)) return;
            pointer = position;
            StartDrag(part.Data, part, -1, false);
        }

        /// <summary>패의 블록 끌기를 시작한다.</summary>
        /// <param name="block">끌기 시작한 블록</param>
        private void HandleBlockBeginDrag(PartBlockView block)
        {
            StartDrag(block.Data, null, block.Tag, true);
        }

        /// <summary>끄는 부품을 정한다.</summary>
        /// <param name="data">끄는 부품</param>
        /// <param name="placed">마차에서 든 부품, 패의 블록이면 null</param>
        /// <param name="storageIndex">패의 블록이면 창고 번호</param>
        /// <param name="fromHand">패의 블록인지</param>
        private void StartDrag(WagonPartData data, PlacedPart placed, int storageIndex, bool fromHand)
        {
            dragData = data;
            dragPlaced = placed;
            dragStorageIndex = storageIndex;
            dragFromHand = fromHand;
            dragRotation = placed != null ? placed.Rotation : 0;
        }

        /// <summary>패의 블록을 끄는 포인터를 기억한다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleBlockDrag(Vector2 screenPosition)
        {
            pointer = screenPosition;
        }

        /// <summary>패의 블록 끌기를 끝낸다.</summary>
        /// <param name="block">끌던 블록</param>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void HandleBlockEndDrag(PartBlockView block, Vector2 screenPosition)
        {
            if (dragData != null && dragFromHand) FinishDrag(screenPosition);
        }

        /// <summary>든 부품을 그 칸에 놓으면 마차에서 꺼내는 것인지 확인한다 (놓을 수 없고 모두 바닥 밖).</summary>
        /// <param name="cell">왼쪽 위 칸</param>
        /// <returns>꺼내는 것인지</returns>
        private bool IsTakingOut(Vector2Int cell)
        {
            return !layout.CanPlace(dragData, cell, dragRotation, dragPlaced) && layout.IsOffDeck(dragData, cell, dragRotation, dragPlaced);
        }

        /// <summary>겹치기 대상이면 그 부품에 칸 유령을, 아니면 포인터 칸에 복셀 모형 유령을 띄우며(꺼내는 자리면 끈다), 패의 블록은 마차 위에서 숨긴다.</summary>
        private void UpdateGhost()
        {
            PlacedPart target = MergeTarget(pointer);
            bool onBoard = TryGetBoardCell(pointer, dragData.GetSize(dragRotation), out Vector2Int cell);
            if (dragFromHand)
            {
                hand.SetDraggedVisible(!onBoard);
                hand.SetDraggedRotation(dragRotation);
            }
            bool takingOut = dragPlaced != null && onBoard && IsTakingOut(cell);
            if (target != null) board.ShowGhost(target.Cells, target.Position, true);
            else if (onBoard && !takingOut) board.ShowGhost(dragData.GetCells(dragRotation), cell, layout.CanPlace(dragData, cell, dragRotation, dragPlaced), dragData.GetModel(dragPlaced != null ? dragPlaced.Level : layout.Storage[dragStorageIndex].Level), dragData.GetSize(dragRotation), dragRotation);
            else board.HideGhost();
        }

        /// <summary>같은 부품 위면 겹쳐 레벨을 올리고, 마차 위면 놓거나 옮기고, 바닥 밖이면 놓인 부품을 꺼내 패로 보낸다.</summary>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void FinishDrag(Vector2 screenPosition)
        {
            PlacedPart mergeTarget = MergeTarget(screenPosition);
            WagonPartData data = dragData;
            PlacedPart placed = dragPlaced;
            int storageIndex = dragStorageIndex;
            int rotation = dragRotation;
            bool onBoard = TryGetBoardCell(screenPosition, data.GetSize(rotation), out Vector2Int target);
            bool takingOut = placed != null && (!onBoard || IsTakingOut(target));
            dragData = null;
            dragPlaced = null;
            board.HideGhost();
            if (mergeTarget != null)
            {
                if (placed == null) layout.TryMergeFromStorage(storageIndex, mergeTarget);
                else layout.TryMergePlaced(placed, mergeTarget);
            }
            else if (takingOut) layout.TryUninstall(placed);
            else if (onBoard && placed == null) layout.TryInstall(storageIndex, target, rotation);
            else if (onBoard) layout.TryMove(placed, target, rotation);
        }

        /// <summary>포인터 아래 놓인 부품이 끄는 부품과 같아 겹칠 수 있으면 그 부품을 돌려준다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        /// <returns>겹칠 부품, 없으면 null</returns>
        private PlacedPart MergeTarget(Vector2 screenPosition)
        {
            if (dragData == null || !TryGetBoardCell(screenPosition, Vector2Int.one, out Vector2Int cell)) return null;
            PlacedPart target = layout.GetTopAt(cell);
            return target != dragPlaced && layout.CanMerge(dragData, target) ? target : null;
        }

        /// <summary>포인터 아래 칸의 윗층 부품, 없으면 그 칸의 판자를 찾는다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        /// <returns>부품, 없으면 null</returns>
        private PlacedPart PartAt(Vector2 screenPosition)
        {
            return TryGetBoardCell(screenPosition, Vector2Int.one, out Vector2Int cell) ? layout.GetPartAt(cell) : null;
        }

        /// <summary>포인터가 UI 위가 아니면 조립판에서 칸을 구한다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        /// <param name="size">부품 감싸는 크기</param>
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
