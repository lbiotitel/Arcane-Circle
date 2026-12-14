using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using WagonSystem;

namespace UISystem
{
    // 마차 조립 창, 카드 패(창고)와 3D 마차 사이 끌어 놓기(같은 부품 위면 레벨업, 마법은 부품 위에 걸기)·우클릭 회전·떼기·클릭 강화를 받아 WagonLayout을 바꾼다
    public class WagonWorkshopUI : MonoBehaviour
    {
        [SerializeField] private PartHandView hand;      // 창고 카드 패
        [SerializeField] private WagonBoardView board;   // 3D 조립판 (칸 변환·타일·유령)

        [SerializeField, Min(1f)] private float dragThreshold = 8f;   // 놓인 부품을 끌기로 보는 포인터 이동 (화면 픽셀)
        private PlacedPart pressedPart;   // 좌클릭을 누른 놓인 부품, 끌기 전이면 클릭 후보
        private Vector2 pressPosition;
        private PlacedPart hoveredPart;

        private WagonPartData dragData;     // 끄는 부품, 끄는 중이 아니면 null
        private PlacedPart dragPlaced;      // 마차에서 든 부품, 패의 카드면 null
        private int dragStorageIndex;       // 패의 카드면 그 부품의 창고 번호
        private bool dragFromHand;
        private int dragRotation;
        private Vector2 pointer;

        [SerializeField] private TMP_Text infoText;
        private readonly List<EquipmentStat> bonusBuffer = new List<EquipmentStat>();

        private WagonLayout layout;

        public event Action<WagonPartData> OnPartSelected;   // 부품을 클릭함 (강화 칸에 보여 줄 부품)

        /// <summary>패 이벤트를 구독한다.</summary>
        private void Awake()
        {
            hand.OnCardClicked += HandleCardClicked;
            hand.OnCardBeginDragged += HandleCardBeginDrag;
            hand.OnCardDragged += HandleCardDrag;
            hand.OnCardEndDragged += HandleCardEndDrag;
            hand.OnCardHovered += HandleCardHovered;
            hand.OnCardUnhovered += HandleCardUnhovered;
        }

        /// <summary>모델·패 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (layout != null) layout.OnChanged -= Refresh;
            hand.OnCardClicked -= HandleCardClicked;
            hand.OnCardBeginDragged -= HandleCardBeginDrag;
            hand.OnCardDragged -= HandleCardDrag;
            hand.OnCardEndDragged -= HandleCardEndDrag;
            hand.OnCardHovered -= HandleCardHovered;
            hand.OnCardUnhovered -= HandleCardUnhovered;
        }

        /// <summary>창이 열리면 격자 타일을 보인다.</summary>
        private void OnEnable()
        {
            board.SetVisible(true);
        }

        /// <summary>창이 닫히면 끌기·누름을 버리고 격자 타일을 숨긴다.</summary>
        private void OnDisable()
        {
            dragData = null;
            dragPlaced = null;
            pressedPart = null;
            hoveredPart = null;
            board.SetVisible(false);
        }

        /// <summary>다룰 마차 조립 모델을 받아 조립판을 만들고 구독한다.</summary>
        /// <param name="target">마차 조립 모델</param>
        public void Bind(WagonLayout target)
        {
            if (layout != null) layout.OnChanged -= Refresh;
            layout = target;
            layout.OnChanged += Refresh;
            board.Bind(layout);
            board.SetVisible(isActiveAndEnabled);
            Refresh();
            ShowHelp();
        }

        /// <summary>끄는 중이면 회전·유령·놓기를, 아니면 마차 위 부품의 누름·끌기·클릭·마우스 올림을 처리한다.</summary>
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
            PlacedPart under = PartAt(position);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                pressedPart = under;
                pressPosition = position;
            }
            if (pressedPart != null && mouse.leftButton.isPressed && (position - pressPosition).magnitude > dragThreshold)
            {
                BeginPlacedDrag(pressedPart, position);
                pressedPart = null;
                return;
            }
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                if (pressedPart != null && under == pressedPart) OnPartSelected?.Invoke(pressedPart.Data);
                pressedPart = null;
            }
            Hover(under);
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

        /// <summary>마우스를 올린 부품이 바뀌면 설명을 바꾼다.</summary>
        /// <param name="part">포인터 아래 부품, 없으면 null</param>
        private void Hover(PlacedPart part)
        {
            if (part == hoveredPart) return;
            hoveredPart = part;
            if (part != null) ShowInfo(part.Data, part);
            else ShowHelp();
        }

        /// <summary>들 수 있는 놓인 부품이면 끌기를 시작한다.</summary>
        /// <param name="part">누른 부품</param>
        /// <param name="position">포인터 화면 좌표</param>
        private void BeginPlacedDrag(PlacedPart part, Vector2 position)
        {
            if (!layout.CanLift(part))
            {
                infoText.text = "위에 부품이 있거나 떼면 바닥이 끊기는 판자는 들 수 없다";
                return;
            }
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
            hoveredPart = null;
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

        /// <summary>마법·겹치기 대상이면 그 부품에, 아니면 포인터 칸에 유령을 띄우고, 패의 카드는 마차 위에서 숨긴다.</summary>
        private void UpdateGhost()
        {
            PlacedPart target = EnchantTarget(pointer) ?? MergeTarget(pointer);
            bool onBoard = TryGetBoardCell(pointer, dragData.GetSize(dragRotation), out Vector2Int cell);
            if (dragFromHand) hand.SetDraggedVisible(!onBoard);
            if (target != null) board.ShowGhost(target.Cells, target.Position, true);
            else if (onBoard) board.ShowGhost(dragData.GetCells(dragRotation), cell, layout.CanPlace(dragData, cell, dragRotation, dragPlaced));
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

        /// <summary>패의 카드를 누르면 강화 칸에 보이도록 알린다.</summary>
        /// <param name="card">누른 카드</param>
        private void HandleCardClicked(PartCardView card)
        {
            OnPartSelected?.Invoke(card.Data);
        }

        /// <summary>패의 카드에 마우스를 올리면 설명을 쓴다.</summary>
        /// <param name="card">마우스를 올린 카드</param>
        private void HandleCardHovered(PartCardView card)
        {
            ShowInfo(card.Data, null);
        }

        /// <summary>패의 카드에서 마우스가 나가면 사용법으로 되돌린다.</summary>
        /// <param name="card">나간 카드</param>
        private void HandleCardUnhovered(PartCardView card)
        {
            if (dragData == null) ShowHelp();
        }

        /// <summary>끄는 중이 아니면 부품 이름·종류·스탯·이웃 보너스(놓인 부품은 레벨·마법·받는 보너스까지)를 쓴다.</summary>
        /// <param name="data">부품</param>
        /// <param name="placed">놓인 자리, 패의 카드면 null</param>
        private void ShowInfo(WagonPartData data, PlacedPart placed)
        {
            if (dragData != null) return;
            StringBuilder text = new StringBuilder($"<b>{data.DisplayName}</b>");
            if (placed != null) text.Append($"  Lv{placed.Level}/{WagonLayout.MAX_LEVEL} (레벨마다 +50%)");
            if (placed != null && placed.Enchant != null) text.Append($"  <color=#C99CFF>✦ {placed.Enchant.DisplayName}</color>");
            text.Append($"\n{EquipmentText.PartSummary(data)}");
            if (placed != null)
            {
                bonusBuffer.Clear();
                layout.GetReceivedBonuses(placed, bonusBuffer);
                foreach (EquipmentStat stat in bonusBuffer) text.Append($"\n<color=#5CD65C>받는 보너스 {EquipmentText.Line(stat)}</color>");
            }
            infoText.text = text.ToString();
        }

        /// <summary>사용법을 쓴다.</summary>
        private void ShowHelp()
        {
            infoText.text = "아래 카드를 마차 위로 끌어 붙인다\n같은 카드 위면 레벨업 · 마법은 부품 위에 놓아 건다\n끄는 중 우클릭 회전\n성은 마부 자리(노란 칸)에만 · 판자는 바닥에 맞닿게\n부품을 마차 밖으로 끌면 패로 돌아온다\n부품을 클릭하면 강화";
        }
    }
}
