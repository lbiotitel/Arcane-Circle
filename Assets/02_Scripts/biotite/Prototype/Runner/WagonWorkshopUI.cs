using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Prototype.Runner
{
    // 마차 조립 창, 위에서 본 격자에 차대·판자·부품을 그리고 창고와 오가는 끌어 놓기(같은 부품 위면 레벨업, 마법은 부품 위에 걸기)·우클릭 회전·떼기를 받아 WagonLayout을 바꾼다 (위가 마차 앞)
    public class WagonWorkshopUI : MonoBehaviour
    {
        private const float STORAGE_CELL = 64f;   // 창고 칸 한 변 (UI 단위)

        [SerializeField] private RectTransform gridRoot;   // 격자 부모, 피벗 왼쪽 위
        [SerializeField, Min(8f)] private float cellSize = 36f;
        [SerializeField] private Image tileTemplate;       // 꺼 둔 빈 칸 원본
        [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.06f);
        [SerializeField] private Color chassisColor = new Color(0.36f, 0.24f, 0.13f);
        [SerializeField] private Color driverColor = new Color(0.9f, 0.75f, 0.3f);
        private readonly List<Image> tiles = new List<Image>();

        [SerializeField] private PartDragCell partTemplate;   // 꺼 둔 놓인 부품 원본
        private readonly List<PartDragCell> placedCells = new List<PartDragCell>();

        [SerializeField] private RectTransform storageContent;
        [SerializeField] private PartDragCell storageTemplate;   // 꺼 둔 창고 칸 원본
        private readonly List<PartDragCell> storageCells = new List<PartDragCell>();

        [SerializeField] private PartDragCell dragGhost;   // 포인터를 따라다니는 칸 (레이캐스트 막지 않음)
        [SerializeField] private Color validColor = Color.white;
        [SerializeField] private Color invalidColor = new Color(1f, 0.35f, 0.35f, 0.8f);
        private PartDragCell dragSource;
        private int dragRotation;
        private Vector2 pointer;

        [SerializeField] private TMP_Text infoText;
        private readonly List<EquipmentStat> bonusBuffer = new List<EquipmentStat>();

        private WagonLayout layout;

        public event Action<WagonPartData> OnPartSelected;   // 부품 칸을 클릭함 (강화 칸에 보여 줄 부품)

        /// <summary>원본 칸들을 숨긴다.</summary>
        private void Awake()
        {
            tileTemplate.gameObject.SetActive(false);
            partTemplate.gameObject.SetActive(false);
            storageTemplate.gameObject.SetActive(false);
            dragGhost.gameObject.SetActive(false);
        }

        /// <summary>모델 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (layout != null) layout.OnChanged -= Refresh;
        }

        /// <summary>그릴 마차 조립 모델을 받아 격자를 만들고 구독한다.</summary>
        /// <param name="target">마차 조립 모델</param>
        public void Bind(WagonLayout target)
        {
            if (layout != null) layout.OnChanged -= Refresh;
            layout = target;
            layout.OnChanged += Refresh;
            BuildGrid();
            Refresh();
            HandleHoverExited(null);
        }

        /// <summary>끄는 중이면 우클릭으로 돌리고 놓거나 겹칠 수 있는지에 따라 칸 색을 바꾼다.</summary>
        private void Update()
        {
            if (dragSource == null) return;
            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            {
                dragRotation = (dragRotation + 1) % 4;
                ShapeGhost();
            }
            bool valid = EnchantTarget(pointer) != null || MergeTarget(pointer) != null || TryGetCell(pointer, dragSource.Data.GetSize(dragRotation), out Vector2Int cell) && layout.CanPlace(dragSource.Data, cell, dragRotation, dragSource.Placed);
            dragGhost.SetTint(valid ? validColor : invalidColor);
        }

        /// <summary>격자 칸 바탕을 한 번 만든다.</summary>
        private void BuildGrid()
        {
            gridRoot.sizeDelta = new Vector2(layout.GridSize.x, layout.GridSize.y) * cellSize;
            for (int y = 0; y < layout.GridSize.y; y++)
            {
                for (int x = 0; x < layout.GridSize.x; x++)
                {
                    Image tile = Instantiate(tileTemplate, gridRoot);
                    tile.gameObject.SetActive(true);
                    Place(tile.rectTransform, new Vector2Int(x, y), Vector2Int.one);
                    tiles.Add(tile);
                }
            }
        }

        /// <summary>칸 바탕 색, 놓인 부품(판자 먼저), 창고(같은 부품은 묶어서)를 다시 그린다.</summary>
        private void Refresh()
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                Vector2Int cell = new Vector2Int(i % layout.GridSize.x, i / layout.GridSize.x);
                tiles[i].color = cell == layout.DriverCell ? driverColor : layout.IsChassis(cell) ? chassisColor : emptyColor;
            }
            int index = 0;
            foreach (PlacedPart part in layout.Placed) if (part.Data.Kind == EWagonPartKind.Plank) ShowPlaced(index++, part);
            foreach (PlacedPart part in layout.Placed) if (part.Data.Kind != EWagonPartKind.Plank) ShowPlaced(index++, part);
            for (int i = index; i < placedCells.Count; i++) placedCells[i].gameObject.SetActive(false);
            RefreshStorage();
        }

        /// <summary>놓인 부품 하나를 자리·모양대로 그린다.</summary>
        /// <param name="index">칸 번호</param>
        /// <param name="part">놓인 부품</param>
        private void ShowPlaced(int index, PlacedPart part)
        {
            PartDragCell cell = GetCell(placedCells, partTemplate, gridRoot, index);
            cell.transform.SetAsLastSibling();
            string label = (part.Level > 1 ? $"Lv{part.Level}" : string.Empty) + (part.Enchant != null ? "✦" : string.Empty);
            cell.Show(part.Data, part, -1, label);
            cell.SetShape(part.Cells, cellSize, part.Data.Color);
            Place(cell.Rect, part.Position, part.Size);
        }

        /// <summary>창고 부품을 종류별로 묶어 첫 창고 번호와 개수로 그린다.</summary>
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
                PartDragCell cell = GetCell(storageCells, storageTemplate, storageContent, index++);
                cell.Show(data, null, i, count > 1 ? $"×{count}" : string.Empty);
                Vector2Int size = data.GetSize(0);
                float small = STORAGE_CELL / Mathf.Max(size.x, size.y);
                cell.SetShape(data.GetCells(0), small, data.Color);
            }
            for (int i = index; i < storageCells.Count; i++) storageCells[i].gameObject.SetActive(false);
        }

        /// <summary>칸이 모자라면 원본을 복사해 이벤트를 붙이고 그 칸을 켠다.</summary>
        /// <param name="cells">칸 목록</param>
        /// <param name="template">원본</param>
        /// <param name="parent">부모</param>
        /// <param name="index">칸 번호</param>
        /// <returns>켠 칸</returns>
        private PartDragCell GetCell(List<PartDragCell> cells, PartDragCell template, RectTransform parent, int index)
        {
            while (cells.Count <= index)
            {
                PartDragCell created = Instantiate(template, parent);
                created.OnClicked += HandleClicked;
                created.OnBeginDragged += BeginDrag;
                created.OnDragged += HandleDrag;
                created.OnEndDragged += HandleEndDrag;
                created.OnHoverEntered += HandleHoverEntered;
                created.OnHoverExited += HandleHoverExited;
                cells.Add(created);
            }
            cells[index].gameObject.SetActive(true);
            return cells[index];
        }

        /// <summary>격자 왼쪽 위 기준으로 칸 위치·크기를 맞춘다.</summary>
        /// <param name="rect">맞출 칸</param>
        /// <param name="cell">왼쪽 위 칸</param>
        /// <param name="size">칸 수</param>
        private void Place(RectTransform rect, Vector2Int cell, Vector2Int size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(cell.x * cellSize, -cell.y * cellSize);
            rect.sizeDelta = new Vector2(size.x, size.y) * cellSize;
        }

        /// <summary>클릭한 부품을 강화 칸에 보이도록 알린다.</summary>
        /// <param name="cell">클릭한 칸</param>
        private void HandleClicked(PartDragCell cell)
        {
            OnPartSelected?.Invoke(cell.Data);
        }

        /// <summary>들 수 있는 부품이면 끌기를 시작하고 유령 칸을 띄운다.</summary>
        /// <param name="cell">끌기 시작한 칸</param>
        private void BeginDrag(PartDragCell cell)
        {
            if (cell.Placed != null && !layout.CanLift(cell.Placed))
            {
                infoText.text = "위에 부품이 있거나 떼면 바닥이 끊기는 판자는 들 수 없다";
                return;
            }
            dragSource = cell;
            dragRotation = cell.Placed != null ? cell.Placed.Rotation : 0;
            dragGhost.Show(cell.Data, null, -1, string.Empty);
            dragGhost.gameObject.SetActive(true);
            dragGhost.transform.SetAsLastSibling();
            ShapeGhost();
        }

        /// <summary>유령 칸이 포인터를 따라가게 한다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleDrag(Vector2 screenPosition)
        {
            if (dragSource == null) return;
            pointer = screenPosition;
            dragGhost.transform.position = screenPosition;
        }

        /// <summary>같은 부품 위면 겹쳐 레벨을 올리고, 격자 위면 놓거나 옮기고, 격자 밖이면 놓인 부품을 떼어 창고로 보낸다.</summary>
        /// <param name="cell">끌던 칸</param>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void HandleEndDrag(PartDragCell cell, Vector2 screenPosition)
        {
            if (dragSource != cell) return;
            int rotation = dragRotation;
            dragSource = null;
            dragGhost.gameObject.SetActive(false);
            if (cell.Data.Kind == EWagonPartKind.Spell)
            {
                PlacedPart enchantTarget = EnchantTarget(screenPosition, cell);
                if (enchantTarget != null) layout.TryEnchantFromStorage(cell.StorageIndex, enchantTarget);
                return;
            }
            PlacedPart mergeTarget = MergeTarget(screenPosition, cell);
            if (mergeTarget != null)
            {
                if (cell.Placed == null) layout.TryMergeFromStorage(cell.StorageIndex, mergeTarget);
                else layout.TryMergePlaced(cell.Placed, mergeTarget);
            }
            else if (TryGetCell(screenPosition, cell.Data.GetSize(rotation), out Vector2Int target))
            {
                if (cell.Placed == null) layout.TryInstall(cell.StorageIndex, target, rotation);
                else layout.TryMove(cell.Placed, target, rotation);
            }
            else if (cell.Placed != null)
            {
                layout.TryUninstall(cell.Placed);
            }
        }

        /// <summary>포인터 아래 칸의 놓인 부품이 끄는 부품과 같아 겹칠 수 있으면 그 부품을 돌려준다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        /// <param name="source">끄는 칸, 없으면 지금 끄는 칸</param>
        /// <returns>겹칠 부품, 없으면 null</returns>
        private PlacedPart MergeTarget(Vector2 screenPosition, PartDragCell source = null)
        {
            source ??= dragSource;
            if (source == null || !TryGetCell(screenPosition, Vector2Int.one, out Vector2Int cell)) return null;
            PlacedPart target = layout.GetTopAt(cell);
            return target != source.Placed && layout.CanMerge(source.Data, target) ? target : null;
        }

        /// <summary>끄는 카드가 마법이고 포인터 아래 놓인 부품에 걸 수 있으면 그 부품을 돌려준다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        /// <param name="source">끄는 칸, 없으면 지금 끄는 칸</param>
        /// <returns>걸 부품, 없으면 null</returns>
        private PlacedPart EnchantTarget(Vector2 screenPosition, PartDragCell source = null)
        {
            source ??= dragSource;
            if (source == null || source.Data.Kind != EWagonPartKind.Spell || !TryGetCell(screenPosition, Vector2Int.one, out Vector2Int cell)) return null;
            PlacedPart target = layout.GetTopAt(cell);
            if (target == null)
            {
                foreach (PlacedPart part in layout.Placed) if (part.Covers(cell)) target = part;
            }
            return layout.CanEnchant(source.Data, target) ? target : null;
        }

        /// <summary>유령 칸을 회전한 모양으로 만든다.</summary>
        private void ShapeGhost()
        {
            Vector2Int size = dragSource.Data.GetSize(dragRotation);
            RectTransform rect = dragGhost.Rect;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size.x, size.y) * cellSize;
            dragGhost.SetShape(dragSource.Data.GetCells(dragRotation), cellSize, dragSource.Data.Color);
        }

        /// <summary>화면 좌표를 감싸는 크기 가운데 기준 왼쪽 위 칸으로 바꾼다.</summary>
        /// <param name="screenPosition">화면 좌표</param>
        /// <param name="size">부품 감싸는 크기</param>
        /// <param name="cell">왼쪽 위 칸</param>
        /// <returns>격자 위인지</returns>
        private bool TryGetCell(Vector2 screenPosition, Vector2Int size, out Vector2Int cell)
        {
            cell = default;
            Canvas canvas = gridRoot.GetComponentInParent<Canvas>().rootCanvas;
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(gridRoot, screenPosition, cam, out Vector2 local)) return false;
            Rect area = gridRoot.rect;
            float x = (local.x - area.xMin) / cellSize;
            float y = (area.yMax - local.y) / cellSize;
            if (x < 0f || y < 0f || x >= layout.GridSize.x || y >= layout.GridSize.y) return false;
            cell = new Vector2Int(Mathf.FloorToInt(x - size.x * 0.5f + 0.5f), Mathf.FloorToInt(y - size.y * 0.5f + 0.5f));
            return true;
        }

        /// <summary>끄는 중이 아니면 부품 이름·종류·스탯·이웃 보너스(놓인 부품은 레벨·성장·받는 보너스까지)를 쓴다.</summary>
        /// <param name="cell">마우스를 올린 칸</param>
        private void HandleHoverEntered(PartDragCell cell)
        {
            if (dragSource != null) return;
            WagonPartData data = cell.Data;
            StringBuilder text = new StringBuilder($"<b>{data.DisplayName}</b>");
            if (cell.Placed != null) text.Append($"  Lv{cell.Placed.Level}/{WagonLayout.MAX_LEVEL} (레벨마다 +50%)");
            if (cell.Placed != null && cell.Placed.Enchant != null) text.Append($"  <color=#C99CFF>✦ {cell.Placed.Enchant.DisplayName}</color>");
            text.Append($"  ·  {EquipmentText.PartSummary(data).Replace("\n", "  ·  ")}");
            if (cell.Placed != null)
            {
                bonusBuffer.Clear();
                layout.GetReceivedBonuses(cell.Placed, bonusBuffer);
                foreach (EquipmentStat stat in bonusBuffer) text.Append($"\n<color=#5CD65C>받는 보너스 {EquipmentText.Line(stat)}</color>");
            }
            infoText.text = text.ToString();
        }

        /// <summary>마우스가 나가면 사용법으로 되돌린다.</summary>
        /// <param name="cell">나간 칸</param>
        private void HandleHoverExited(PartDragCell cell)
        {
            infoText.text = "카드를 끌어 마차에 붙인다 · 같은 카드 위면 레벨업 · 마법은 부품 위에 놓아 건다 · 우클릭 회전\n성은 마부 자리(노란 칸)에만 · 판자는 바닥에 맞닿게 · 마차 밖에 놓으면 뗀다 · 클릭하면 강화";
        }
    }
}
