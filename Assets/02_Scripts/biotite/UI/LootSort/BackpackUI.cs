using System;
using System.Collections.Generic;
using DG.Tweening;
using Items;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UISystem
{
    // 전투 화면 오른쪽의 상시 가방 창, 열린 칸·잠긴 칸과 든 전리품(모양대로)을 그리고, 방이 끝나 정리 중일 때만 왼쪽 획득 목록에서 끌어 넣기·옮기기·회전(90°씩)·꺼내기를 받는다
    public class BackpackUI : MonoBehaviour
    {
        private const string FINISH_TEXT = "정리 끝 (남은 짐은 버림)";
        private const string PICK_FIRST_TEXT = "카드를 먼저 고르세요";

        [SerializeField] private GameObject panel;                     // 오른쪽 가방 창, 전투 중에만 켠다

        [SerializeField] private RectTransform gridRoot;               // 가방 칸 부모, 피벗 왼쪽 위
        [SerializeField] private Image tileTemplate;                   // 꺼 둔 빈 칸 템플릿, 자식 "Lock"은 잠긴 칸에 켠다
        private readonly List<Image> tiles = new List<Image>();
        [SerializeField] private float cellSize = 64f;
        [SerializeField] private LootDragCell itemTemplate;            // 꺼 둔 가방 자리 템플릿
        private readonly List<LootDragCell> itemCells = new List<LootDragCell>();
        private bool gridBuilt;

        [SerializeField] private GameObject sortPanel;                 // 전투 화면 가운데 획득 목록 창, 정리 중에만 켠다
        [SerializeField] private float sortPopDuration = 0.25f;
        [SerializeField] private RectTransform listContent;            // 획득 목록 칸 부모
        [SerializeField] private LootDragCell listTemplate;            // 꺼 둔 획득 목록 칸 템플릿
        private readonly List<LootDragCell> listCells = new List<LootDragCell>();

        [SerializeField] private LootDragCell dragGhost;               // 드래그 중 포인터를 따라다니는 칸 (레이캐스트 막지 않음)
        [SerializeField] private Color validColor = Color.white;
        [SerializeField] private Color invalidColor = new Color(1f, 0.4f, 0.4f, 0.8f);
        private LootDragCell dragSource;
        private int dragRotation;   // 드래그 중 회전 단계 (우클릭마다 시계 방향 90°)
        private Vector2 pointer;

        [SerializeField] private Button takeButton;   // 진행하기, 닫으면 남은 획득 목록은 버려진다
        [SerializeField] private TMP_Text takeLabel;

        private readonly ItemTooltipOpener tooltip = new ItemTooltipOpener();
        private BattleRun run;          // 그리는 판, 전투 중에만 있다
        private Action onSorted;        // 정리 중이면 끝났을 때 부를 콜백, 아니면 null
        private bool Sorting => onSorted != null;

        /// <summary>진행하기 버튼을 연결하고 템플릿·창·고스트를 끈다.</summary>
        private void Awake()
        {
            takeButton.onClick.AddListener(FinishSorting);
            tileTemplate.gameObject.SetActive(false);
            itemTemplate.gameObject.SetActive(false);
            listTemplate.gameObject.SetActive(false);
            dragGhost.gameObject.SetActive(false);
            sortPanel.SetActive(false);
            panel.SetActive(false);
        }

        /// <summary>진행하기 버튼 연결과 판 구독을 해제한다.</summary>
        private void OnDestroy()
        {
            takeButton.onClick.RemoveListener(FinishSorting);
            Unbind();
        }

        /// <summary>전투에 들어가면 그 판의 가방을 그리며 창을 켠다.</summary>
        /// <param name="target">가방을 가진 이번 판</param>
        public void Show(BattleRun target)
        {
            Unbind();
            run = target;
            run.Backpack.OnChanged += RefreshBackpack;
            run.RoomLoot.OnLootChanged += HandleLootChanged;
            BuildGrid();
            RefreshBackpack();
            panel.SetActive(true);
        }

        /// <summary>전투에서 나가면 정리를 콜백 없이 그만두고 창을 끈다.</summary>
        public void Hide()
        {
            onSorted = null;
            StopSortingView();
            Unbind();
            panel.SetActive(false);
        }

        /// <summary>방이 끝나면 가운데 획득 목록을 띄우고 가방 조작을 받는다.</summary>
        /// <param name="sorted">"진행하기"를 눌러 정리가 끝나면 부를 콜백</param>
        public void BeginSorting(Action sorted)
        {
            if (run == null) return;
            onSorted = sorted;
            RefreshList();
            sortPanel.SetActive(true);
            Transform sortTransform = sortPanel.transform;
            sortTransform.DOKill();
            sortTransform.localScale = Vector3.one * 0.9f;
            sortTransform.DOScale(1f, sortPopDuration).SetEase(Ease.OutBack).SetUpdate(true).SetLink(sortPanel);
        }

        /// <summary>진행하기 버튼을 누를 수 있는지 정하고 글자를 맞춘다.</summary>
        /// <param name="on">누를 수 있는지 (카드를 골랐는지)</param>
        public void SetFinishable(bool on)
        {
            takeButton.interactable = on;
            takeLabel.text = on ? FINISH_TEXT : PICK_FIRST_TEXT;
        }

        /// <summary>남은 획득 목록을 버리고 목록 창을 닫은 뒤 콜백을 한 번 부른다.</summary>
        private void FinishSorting()
        {
            if (!Sorting) return;
            Action sorted = onSorted;
            onSorted = null;
            StopSortingView();
            run.FinishSorting();
            sorted();
        }

        /// <summary>툴팁·드래그·목록 창을 정리한다.</summary>
        private void StopSortingView()
        {
            tooltip.Hide();
            EndDrag();
            sortPanel.transform.DOKill(true);
            sortPanel.SetActive(false);
        }

        /// <summary>판 구독을 해제한다.</summary>
        private void Unbind()
        {
            if (run == null) return;
            run.Backpack.OnChanged -= RefreshBackpack;
            run.RoomLoot.OnLootChanged -= HandleLootChanged;
            run = null;
        }

        /// <summary>드래그 중 우클릭이면 시계 방향으로 90° 돌리고, 고스트 색을 놓기 가능 여부로 바꾼다.</summary>
        private void Update()
        {
            if (dragSource == null) return;
            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            {
                dragRotation = (dragRotation + 1) % 4;
                ShapeGhost();
            }
            UpdateGhostTint();
        }

        /// <summary>가방 최대 크기만큼 빈 칸을 한 번 깐다.</summary>
        private void BuildGrid()
        {
            if (gridBuilt) return;
            gridBuilt = true;
            gridRoot.sizeDelta = new Vector2(run.Backpack.Width, run.Backpack.Height) * cellSize;
            for (int y = 0; y < run.Backpack.Height; y++)
            {
                for (int x = 0; x < run.Backpack.Width; x++)
                {
                    Image tile = Instantiate(tileTemplate, gridRoot);
                    tile.gameObject.SetActive(true);
                    Place(tile.rectTransform, new Vector2Int(x, y), Vector2Int.one);
                    tiles.Add(tile);
                }
            }
        }

        /// <summary>칸마다 열림·잠김을 그린다 (잠긴 칸은 자물쇠).</summary>
        private void RefreshTiles()
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                bool locked = !run.Backpack.IsUnlocked(new Vector2Int(i % run.Backpack.Width, i / run.Backpack.Width));
                Transform lockIcon = tiles[i].transform.Find("Lock");
                if (lockIcon != null) lockIcon.gameObject.SetActive(locked);
            }
        }

        /// <summary>정리 중에 획득 목록이 바뀌면 다시 그린다.</summary>
        /// <param name="loot">바뀐 전리품</param>
        /// <param name="oldCount">이전 개수</param>
        /// <param name="newCount">새 개수</param>
        private void HandleLootChanged(LootData loot, int oldCount, int newCount)
        {
            if (Sorting) RefreshList();
        }

        /// <summary>획득 목록 칸을 개수와 함께 그린다.</summary>
        private void RefreshList()
        {
            int index = 0;
            foreach (KeyValuePair<LootData, int> pair in run.RoomLoot.Counts)
            {
                LootDragCell cell = GetCell(listCells, listTemplate, listContent, index++);
                cell.Show(pair.Key, pair.Value, null);
            }
            for (int i = index; i < listCells.Count; i++) listCells[i].gameObject.SetActive(false);
        }

        /// <summary>열린 칸과 가방 자리를 칸 위치와 크기에 맞춰 그린다.</summary>
        private void RefreshBackpack()
        {
            RefreshTiles();
            IReadOnlyList<BackpackItem> items = run.Backpack.Items;
            for (int i = 0; i < items.Count; i++)
            {
                LootDragCell cell = GetCell(itemCells, itemTemplate, gridRoot, i);
                cell.transform.SetAsLastSibling();
                cell.Show(items[i].Loot, items[i].Count, items[i]);
                cell.SetShape(items[i].Cells, cellSize);
                Place(cell.Rect, items[i].Position, items[i].Size);
            }
            for (int i = items.Count; i < itemCells.Count; i++) itemCells[i].gameObject.SetActive(false);
        }

        /// <summary>목록의 index번 칸을 꺼내 켠다. 모자라면 템플릿으로 만들고 이벤트를 연결한다.</summary>
        /// <param name="cells">칸 목록</param>
        /// <param name="template">복제할 템플릿</param>
        /// <param name="parent">부모</param>
        /// <param name="index">칸 번호</param>
        /// <returns>켜진 칸</returns>
        private LootDragCell GetCell(List<LootDragCell> cells, LootDragCell template, RectTransform parent, int index)
        {
            while (cells.Count <= index)
            {
                LootDragCell created = Instantiate(template, parent);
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

        /// <summary>가방 칸 좌표와 크기에 맞게 놓는다 (피벗 왼쪽 위).</summary>
        /// <param name="rect">놓을 RectTransform</param>
        /// <param name="cell">왼쪽 위 칸</param>
        /// <param name="size">차지하는 칸 수</param>
        private void Place(RectTransform rect, Vector2Int cell, Vector2Int size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(cell.x * cellSize, -cell.y * cellSize);
            rect.sizeDelta = new Vector2(size.x, size.y) * cellSize;
        }

        /// <summary>정리 중이면 드래그를 시작해 고스트를 띄우고 툴팁을 닫는다 (전투 중에는 가방을 만질 수 없다).</summary>
        /// <param name="cell">끌기 시작한 칸</param>
        private void BeginDrag(LootDragCell cell)
        {
            if (!Sorting) return;
            tooltip.Hide();
            dragSource = cell;
            dragRotation = cell.Item != null ? cell.Item.Rotation : 0;
            dragGhost.Show(cell.Loot, cell.Item != null ? cell.Item.Count : run.RoomLoot.Get(cell.Loot), null);
            dragGhost.gameObject.SetActive(true);
            dragGhost.transform.SetAsLastSibling();
            ShapeGhost();
        }

        /// <summary>고스트를 포인터 위치로 옮긴다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleDrag(Vector2 screenPosition)
        {
            if (dragSource == null) return;
            pointer = screenPosition;
            dragGhost.transform.position = screenPosition;
        }

        /// <summary>가방 위에 놓았으면 넣거나 옮기고, 가방 자리를 밖에 놓았으면 획득 목록으로 꺼낸다 (성공하면 전리품 이동음).</summary>
        /// <param name="cell">끌던 칸</param>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void HandleEndDrag(LootDragCell cell, Vector2 screenPosition)
        {
            if (dragSource != cell) return;
            LootData loot = cell.Loot;
            BackpackItem item = cell.Item;
            int rotation = dragRotation;
            EndDrag();
            if (TryGetCell(screenPosition, loot.GetSize(rotation), out Vector2Int target))
            {
                bool placed = item == null ? run.Pack(loot, target, rotation) > 0 : run.MoveInBackpack(item, target, rotation);
                if (placed) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_LOOT_MOVE);
            }
            else if (item != null)
            {
                run.Unpack(item);
                Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_LOOT_MOVE);
            }
        }

        /// <summary>드래그 상태와 고스트를 끈다.</summary>
        private void EndDrag()
        {
            dragSource = null;
            dragGhost.gameObject.SetActive(false);
        }

        /// <summary>고스트를 전리품 모양과 회전에 맞춰 칸마다 그린다 (가운데가 포인터).</summary>
        private void ShapeGhost()
        {
            Vector2Int size = dragSource.Loot.GetSize(dragRotation);
            RectTransform rect = dragGhost.Rect;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size.x, size.y) * cellSize;
            dragGhost.SetShape(dragSource.Loot.GetCells(dragRotation), cellSize);
        }

        /// <summary>지금 위치에 놓을 수 있으면 기본색, 아니면 붉게 칠한다 (가방 밖은 기본색).</summary>
        private void UpdateGhostTint()
        {
            if (!TryGetCell(pointer, dragSource.Loot.GetSize(dragRotation), out Vector2Int cell))
            {
                dragGhost.SetTint(validColor);
                return;
            }
            BackpackGrid backpack = run.Backpack;
            bool valid = backpack.CanPlace(dragSource.Loot, cell, dragRotation, dragSource.Item)
                || backpack.FindStackTarget(dragSource.Loot, cell, dragRotation, dragSource.Item) != null;
            dragGhost.SetTint(valid ? validColor : invalidColor);
        }

        /// <summary>포인터가 가방 위면 고스트 왼쪽 위가 닿는 칸을 구한다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표 (고스트 가운데)</param>
        /// <param name="size">고스트 칸 크기</param>
        /// <param name="cell">왼쪽 위 칸</param>
        /// <returns>가방 위인지</returns>
        private bool TryGetCell(Vector2 screenPosition, Vector2Int size, out Vector2Int cell)
        {
            cell = default;
            Canvas canvas = gridRoot.GetComponentInParent<Canvas>().rootCanvas;
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(gridRoot, screenPosition, cam, out Vector2 local)) return false;
            Rect area = gridRoot.rect;
            float x = (local.x - area.xMin) / cellSize;   // 피벗과 상관없이 격자 왼쪽 위에서 잰다
            float y = (area.yMax - local.y) / cellSize;
            if (x < 0f || y < 0f || x >= run.Backpack.Width || y >= run.Backpack.Height) return false;
            cell = new Vector2Int(Mathf.FloorToInt(x - size.x * 0.5f + 0.5f), Mathf.FloorToInt(y - size.y * 0.5f + 0.5f));
            return true;
        }

        /// <summary>드래그 중이 아니면 전리품 툴팁을 연다.</summary>
        /// <param name="cell">마우스를 올린 칸</param>
        private void HandleHoverEntered(LootDragCell cell)
        {
            if (dragSource == null) tooltip.Show(cell.Loot);
        }

        /// <summary>칸에서 나가면 툴팁을 닫는다.</summary>
        /// <param name="cell">마우스가 나간 칸</param>
        private void HandleHoverExited(LootDragCell cell)
        {
            tooltip.Hide();
        }
    }
}
