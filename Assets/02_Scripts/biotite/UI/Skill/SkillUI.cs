using System;
using System.Collections.Generic;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace Skills.UI
{
    // 스킬 시트, 위는 익힌 스킬 목록·아래는 슬롯을 그리고 드래그는 장착 요청, 슬롯 우클릭은 해제 요청 이벤트로 내보낸다
    public class SkillUI : UIBase
    {
        [SerializeField] private SkillCellView cellPrefab;
        [SerializeField] private RectTransform listContent;   // 목록 칸이 생성될 부모 (Grid)
        [SerializeField] private SkillCellView[] slotCells;
        [SerializeField] private SkillCellView dragGhost;     // 드래그 중 포인터를 따라다니는 칸 (레이캐스트 막지 않음)
        [SerializeField] private Button closeButton;

        private readonly List<SkillCellView> listCells = new List<SkillCellView>();
        private SkillCellView dragSource;   // 지금 끌고 있는 칸

        public event Action<int, int> OnListDroppedOnSlot;   // (목록 번호, 슬롯 번호)
        public event Action<int, int> OnSlotDroppedOnSlot;   // (원래 슬롯 번호, 놓은 슬롯 번호)
        public event Action<int> OnSlotRightClicked;         // 우클릭한 슬롯 번호 (스킬이 있을 때만)

        /// <summary>슬롯 칸 번호를 정하고 드래그·우클릭 입력과 닫기 버튼을 연결한다.</summary>
        private void Awake()
        {
            for (int i = 0; i < slotCells.Length; i++)
            {
                slotCells[i].Bind(true, i);
                Subscribe(slotCells[i]);
            }
            dragGhost.gameObject.SetActive(false);
            closeButton.onClick.AddListener(CloseSelf);
        }

        /// <summary>닫기 버튼 연결을 해제한다.</summary>
        private void OnDestroy()
        {
            closeButton.onClick.RemoveListener(CloseSelf);
        }

        /// <summary>익힌 스킬 목록을 그린다. 모자란 칸은 만들고 남는 칸은 끈다.</summary>
        /// <param name="items">목록 순서대로 그릴 값</param>
        public void SetList(IReadOnlyList<SkillCellData> items)
        {
            while (listCells.Count < items.Count)
            {
                SkillCellView cell = Instantiate(cellPrefab, listContent);
                cell.Bind(false, listCells.Count);
                Subscribe(cell);
                listCells.Add(cell);
            }
            for (int i = 0; i < listCells.Count; i++)
            {
                bool used = i < items.Count;
                listCells[i].gameObject.SetActive(used);
                if (used)
                {
                    listCells[i].Show(items[i]);
                }
            }
        }

        /// <summary>슬롯을 그린다.</summary>
        /// <param name="items">슬롯 순서대로 그릴 값, 빈 슬롯은 null</param>
        public void SetSlots(IReadOnlyList<SkillCellData?> items)
        {
            for (int i = 0; i < slotCells.Length; i++)
            {
                slotCells[i].Show(i < items.Count ? items[i] : null);
            }
        }

        /// <summary>칸의 드래그·우클릭 이벤트를 구독한다.</summary>
        /// <param name="cell">구독할 칸</param>
        private void Subscribe(SkillCellView cell)
        {
            cell.OnBeginDragged += HandleBeginDrag;
            cell.OnDragged += HandleDrag;
            cell.OnEndDragged += HandleEndDrag;
            cell.OnDropped += HandleDrop;
            cell.OnRightClicked += HandleRightClick;
        }

        /// <summary>스킬이 있는 슬롯 칸을 우클릭했으면 해제 요청을 보낸다.</summary>
        /// <param name="cell">우클릭한 칸</param>
        private void HandleRightClick(SkillCellView cell)
        {
            if (cell.IsSlot && cell.Data.HasValue)
            {
                OnSlotRightClicked?.Invoke(cell.Index);
            }
        }

        /// <summary>스킬이 있는 칸이면 드래그를 시작하고 고스트를 띄운다.</summary>
        /// <param name="cell">드래그를 시작한 칸</param>
        private void HandleBeginDrag(SkillCellView cell)
        {
            if (!cell.Data.HasValue)
            {
                return;
            }
            dragSource = cell;
            dragGhost.Show(cell.Data);
            dragGhost.gameObject.SetActive(true);
            dragGhost.transform.SetAsLastSibling();
        }

        /// <summary>고스트를 포인터 위치로 옮긴다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleDrag(Vector2 screenPosition)
        {
            if (dragSource != null)
            {
                dragGhost.transform.position = screenPosition;
            }
        }

        /// <summary>슬롯 위에 놓였으면 출발 칸에 따라 장착 요청을 보낸다.</summary>
        /// <param name="target">놓인 칸</param>
        private void HandleDrop(SkillCellView target)
        {
            if (dragSource == null || !target.IsSlot)
            {
                return;
            }
            if (dragSource.IsSlot)
            {
                OnSlotDroppedOnSlot?.Invoke(dragSource.Index, target.Index);
            }
            else
            {
                OnListDroppedOnSlot?.Invoke(dragSource.Index, target.Index);
            }
        }

        /// <summary>드래그를 끝내고 고스트를 숨긴다.</summary>
        /// <param name="cell">드래그를 시작한 칸</param>
        private void HandleEndDrag(SkillCellView cell)
        {
            if (dragSource == null)
            {
                return;
            }
            dragSource = null;
            dragGhost.gameObject.SetActive(false);
        }
    }
}
