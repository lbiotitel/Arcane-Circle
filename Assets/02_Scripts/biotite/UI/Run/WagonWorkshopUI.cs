using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using WagonSystem;

namespace UISystem
{
    // 마차 조립 창, 카드 패(창고)와 3D 마차 사이 끌어 놓기(같은 부품 위면 레벨업, 마법은 부품 위에 걸기)·우클릭 회전·떼기를 받아 WagonLayout을 바꾸고, 놓인 부품을 꾹 누르면 툴팁만 띄운다
    public class WagonWorkshopUI : MonoBehaviour
    {
        [SerializeField] private PartHandView hand;      // 창고 카드 패
        [SerializeField] private WagonBoardView board;   // 3D 조립판 (칸 변환·타일·유령)

        [SerializeField, Min(1f)] private float dragThreshold = 8f;   // 놓인 부품을 끌기로 보는 포인터 이동 (화면 픽셀)
        private PlacedPart pressedPart;   // 좌클릭을 누른 놓인 부품, 끌기 전이면 끌기·꾹 누르기 후보
        private Vector2 pressPosition;

        [SerializeField, Min(0f)] private float holdTime = 0.3f;   // 툴팁이 뜰 때까지 누르는 시간 (초)
        private float pressTime;
        private PartTooltipUI tooltip;   // 떠 있는 툴팁, 없으면 null
        private readonly List<EquipmentStat> wagonStats = new List<EquipmentStat>();

        private WagonPartData dragData;     // 끄는 부품, 끄는 중이 아니면 null
        private PlacedPart dragPlaced;      // 마차에서 든 부품, 패의 카드면 null
        private int dragStorageIndex;       // 패의 카드면 그 부품의 창고 번호
        private bool dragFromHand;
        private int dragRotation;
        private Vector2 pointer;

        private WagonLayout layout;
        private RunnerWagon wagon;

        /// <summary>패 이벤트를 구독한다.</summary>
        private void Awake()
        {
            hand.OnCardBeginDragged += HandleCardBeginDrag;
            hand.OnCardDragged += HandleCardDrag;
            hand.OnCardEndDragged += HandleCardEndDrag;
        }

        /// <summary>모델·패 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (layout != null) layout.OnChanged -= Refresh;
            hand.OnCardBeginDragged -= HandleCardBeginDrag;
            hand.OnCardDragged -= HandleCardDrag;
            hand.OnCardEndDragged -= HandleCardEndDrag;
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

        /// <summary>끄는 중이면 회전·유령·놓기를, 아니면 마차 위 부품의 누름·끌기·꾹 누르기를 처리한다 (툴팁이 뜨면 뗄 때까지 끌 수 없다).</summary>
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

        /// <summary>놓인 부품의 레벨·마법·스탯 툴팁을 띄운다.</summary>
        /// <param name="part">꾹 누른 부품</param>
        private void ShowTooltip(PlacedPart part)
        {
            WagonStatApplier.CollectWagonStats(layout, part, wagonStats);
            tooltip = Managers.UI.Popup.Open<PartTooltipUI>();
            tooltip.OpenUI(part, wagon.GetCombatStats(part), wagonStats);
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

        /// <summary>창고 부품을 종류별로 묶어 패의 카드 한 장(첫 창고 번호·개수)으로 그린다.</summary>
        private void RefreshStorage()
        {
            List<WagonPartData> seen = new List<WagonPartData>();
            int index = 0;
            for (int i = 0; i < layout.Storage.Count; i++)
            {
                WagonPartData data = layout.Storage[i];
                if (seen.Contains(data)) continue;
                seen.Add(data);
                int count = 0;
                foreach (WagonPartData other in layout.Storage) if (other == data) count++;
                PartCardView card = hand.Get(index++);
                card.Show(data, count > 1 ? $"×{count}" : string.Empty);
                card.Tag = i;
            }
            hand.HideFrom(index);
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

        /// <summary>패의 카드 끌기를 시작한다.</summary>
        /// <param name="card">끌기 시작한 카드</param>
        private void HandleCardBeginDrag(PartCardView card)
        {
            StartDrag(card.Data, null, card.Tag, true);
        }

        /// <summary>끄는 부품을 정한다.</summary>
        /// <param name="data">끄는 부품</param>
        /// <param name="placed">마차에서 든 부품, 패의 카드면 null</param>
        /// <param name="storageIndex">패의 카드면 창고 번호</param>
        /// <param name="fromHand">패의 카드인지</param>
        private void StartDrag(WagonPartData data, PlacedPart placed, int storageIndex, bool fromHand)
        {
            dragData = data;
            dragPlaced = placed;
            dragStorageIndex = storageIndex;
            dragFromHand = fromHand;
            dragRotation = placed != null ? placed.Rotation : 0;
        }

        /// <summary>패의 카드를 끄는 포인터를 기억한다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleCardDrag(Vector2 screenPosition)
        {
            pointer = screenPosition;
        }

        /// <summary>패의 카드 끌기를 끝낸다.</summary>
        /// <param name="card">끌던 카드</param>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void HandleCardEndDrag(PartCardView card, Vector2 screenPosition)
        {
            if (dragData != null && dragFromHand) FinishDrag(screenPosition);
        }

        /// <summary>마법·겹치기 대상이면 그 부품에 칸 유령을, 아니면 포인터 칸에 복셀 모형 유령을 띄우고, 패의 카드는 마차 위에서 숨긴다.</summary>
        private void UpdateGhost()
        {
            PlacedPart target = EnchantTarget(pointer) ?? MergeTarget(pointer);
            bool onBoard = TryGetBoardCell(pointer, dragData.GetSize(dragRotation), out Vector2Int cell);
            if (dragFromHand) hand.SetDraggedVisible(!onBoard);
            if (target != null) board.ShowGhost(target.Cells, target.Position, true);
            else if (onBoard) board.ShowGhost(dragData.GetCells(dragRotation), cell, layout.CanPlace(dragData, cell, dragRotation, dragPlaced), dragData.GetModel(dragPlaced != null ? dragPlaced.Level : 1), dragData.GetSize(dragRotation), dragRotation);
            else board.HideGhost();
        }

        /// <summary>마법은 부품에 걸고, 같은 부품 위면 겹쳐 레벨을 올리고, 마차 위면 놓거나 옮기고, 마차 밖이면 놓인 부품을 떼어 패로 보낸다.</summary>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void FinishDrag(Vector2 screenPosition)
        {
            PlacedPart enchantTarget = EnchantTarget(screenPosition);
            PlacedPart mergeTarget = MergeTarget(screenPosition);
            WagonPartData data = dragData;
            PlacedPart placed = dragPlaced;
            int storageIndex = dragStorageIndex;
            int rotation = dragRotation;
            dragData = null;
            dragPlaced = null;
            board.HideGhost();
            if (data.Kind == EWagonPartKind.Spell)
            {
                if (enchantTarget != null) layout.TryEnchantFromStorage(storageIndex, enchantTarget);
                return;
            }
            if (mergeTarget != null)
            {
                if (placed == null) layout.TryMergeFromStorage(storageIndex, mergeTarget);
                else layout.TryMergePlaced(placed, mergeTarget);
            }
            else if (TryGetBoardCell(screenPosition, data.GetSize(rotation), out Vector2Int target))
            {
                if (placed == null) layout.TryInstall(storageIndex, target, rotation);
                else layout.TryMove(placed, target, rotation);
            }
            else if (placed != null)
            {
                layout.TryUninstall(placed);
            }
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

        /// <summary>끄는 카드가 마법이고 포인터 아래 놓인 부품에 걸 수 있으면 그 부품을 돌려준다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        /// <returns>걸 부품, 없으면 null</returns>
        private PlacedPart EnchantTarget(Vector2 screenPosition)
        {
            if (dragData == null || dragData.Kind != EWagonPartKind.Spell) return null;
            PlacedPart target = PartAt(screenPosition);
            return layout.CanEnchant(dragData, target) ? target : null;
        }

        /// <summary>포인터 아래 칸의 윗층 부품, 없으면 그 칸의 판자를 찾는다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        /// <returns>부품, 없으면 null</returns>
        private PlacedPart PartAt(Vector2 screenPosition)
        {
            if (!TryGetBoardCell(screenPosition, Vector2Int.one, out Vector2Int cell)) return null;
            PlacedPart top = layout.GetTopAt(cell);
            if (top != null) return top;
            foreach (PlacedPart part in layout.Placed) if (part.Covers(cell)) return part;
            return null;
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
