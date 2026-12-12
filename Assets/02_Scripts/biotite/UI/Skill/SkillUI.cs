using System;
using System.Collections.Generic;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace Skills.UI
{
    // 스킬 시트, 위는 익힌 스킬 목록·아래는 평타 칸과 슬롯을 그리고 드래그는 장착 요청, 슬롯 우클릭은 해제 요청, 마우스 올림은 툴팁 요청 이벤트로 내보낸다
    public class SkillUI : UIBase
    {
        [SerializeField] private SkillCellView cellPrefab;
        [SerializeField] private RectTransform listContent;   // 목록 칸이 생성될 부모 (Grid)
        [SerializeField] private TMP_Dropdown filterDropdown;   // 목록 분류 (전체·평타·충전 스킬)
        [SerializeField] private SkillCellView[] slotCells;
        [SerializeField] private SkillCellView basicAttackCell;   // 평타 칸, 목록에서 놓아 바꾸기만 하고 비우거나 꺼낼 수 없다
        [SerializeField] private SkillCellView dragGhost;     // 드래그 중 포인터를 따라다니는 칸 (레이캐스트 막지 않음)
        [SerializeField] private Button closeButton;
        [SerializeField] private Button treeTabButton;        // 패시브 트리 탭으로 바꾸는 버튼
        [SerializeField] private Button bestiaryTabButton;    // 몬스터 도감 탭으로 바꾸는 버튼

        private readonly List<SkillCellView> listCells = new List<SkillCellView>();
        private SkillCellView dragSource;   // 지금 끌고 있는 칸

        public event Action<int, int> OnListDroppedOnSlot;   // (목록 번호, 슬롯 번호)
        public event Action<int, int> OnSlotDroppedOnSlot;   // (원래 슬롯 번호, 놓은 슬롯 번호)
        public event Action<int> OnSlotRightClicked;         // 우클릭한 슬롯 번호 (스킬이 있을 때만)
        public event Action<int> OnListDroppedOnBasic;       // 평타 칸에 놓은 목록 번호
        public event Action<int> OnFilterChanged;            // 고른 분류 번호

        public event Action<bool, int> OnCellHovered;        // (슬롯인지, 번호), 스킬이 있는 칸에 마우스가 올라옴
        public event Action OnBasicAttackHovered;            // 평타가 있는 평타 칸에 마우스가 올라옴
        public event Action OnHoverEnded;                    // 툴팁을 닫아야 함 (칸에서 나감·드래그 시작·시트 닫힘)

        /// <summary>슬롯·평타 칸 번호를 정하고 드래그·우클릭 입력과 닫기·탭 버튼을 연결한다.</summary>
        private void Awake()
        {
            for (int i = 0; i < slotCells.Length; i++)
            {
                slotCells[i].Bind(true, i);
                Subscribe(slotCells[i]);
            }
            basicAttackCell.Bind(true, -1);
            Subscribe(basicAttackCell);
            filterDropdown.onValueChanged.AddListener(HandleFilterChanged);
            dragGhost.gameObject.SetActive(false);
            closeButton.onClick.AddListener(CloseSelf);
            treeTabButton.onClick.AddListener(HandleTreeTabClicked);
            bestiaryTabButton.onClick.AddListener(HandleBestiaryTabClicked);
        }

        /// <summary>닫기·탭 버튼 연결을 해제한다.</summary>
        private void OnDestroy()
        {
            closeButton.onClick.RemoveListener(CloseSelf);
            filterDropdown.onValueChanged.RemoveListener(HandleFilterChanged);
            treeTabButton.onClick.RemoveListener(HandleTreeTabClicked);
            bestiaryTabButton.onClick.RemoveListener(HandleBestiaryTabClicked);
        }

        /// <summary>분류 항목 이름을 넣고 고른 항목을 정한다 (이벤트는 보내지 않음).</summary>
        /// <param name="options">항목 이름</param>
        /// <param name="selected">고른 항목 번호</param>
        public void SetFilterOptions(IReadOnlyList<string> options, int selected)
        {
            filterDropdown.ClearOptions();
            filterDropdown.AddOptions(new List<string>(options));
            filterDropdown.SetValueWithoutNotify(selected);
        }

        /// <summary>고른 분류를 알린다.</summary>
        /// <param name="index">고른 항목 번호</param>
        private void HandleFilterChanged(int index)
        {
            OnFilterChanged?.Invoke(index);
        }

        /// <summary>패시브 트리 탭으로 바꿔 달라고 요청한다.</summary>
        private void HandleTreeTabClicked()
        {
            Managers.Event.Publish(new GameEvents.SkillTreeOpenRequestedEvent());
        }

        /// <summary>몬스터 도감 탭으로 바꿔 달라고 요청한다.</summary>
        private void HandleBestiaryTabClicked()
        {
            Managers.Event.Publish(new GameEvents.BestiaryOpenRequestedEvent());
        }

        /// <summary>시트가 닫히면 툴팁도 닫게 알린다.</summary>
        protected override void OnClose()
        {
            OnHoverEnded?.Invoke();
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

        /// <summary>열린 슬롯을 그리고 슬롯 수를 넘는 칸은 자물쇠로 잠근다.</summary>
        /// <param name="items">열린 슬롯 순서대로 그릴 값, 빈 슬롯은 null</param>
        public void SetSlots(IReadOnlyList<SkillCellData?> items)
        {
            for (int i = 0; i < slotCells.Length; i++)
            {
                bool unlocked = i < items.Count;
                slotCells[i].Show(unlocked ? items[i] : null);
                slotCells[i].SetLocked(!unlocked);
            }
        }

        /// <summary>평타 칸을 그린다.</summary>
        /// <param name="item">평타 칸 값, 비었으면 null</param>
        public void SetBasicAttack(SkillCellData? item)
        {
            basicAttackCell.Show(item);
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
            cell.OnHoverEntered += HandleHoverEnter;
            cell.OnHoverExited += HandleHoverExit;
        }

        /// <summary>드래그 중이 아니고 스킬이 있는 칸이면 툴팁 요청을 보낸다.</summary>
        /// <param name="cell">마우스가 올라온 칸</param>
        private void HandleHoverEnter(SkillCellView cell)
        {
            if (dragSource != null || !cell.Data.HasValue) return;
            if (cell == basicAttackCell) OnBasicAttackHovered?.Invoke();
            else OnCellHovered?.Invoke(cell.IsSlot, cell.Index);
        }

        /// <summary>칸에서 나가면 툴팁을 닫게 알린다.</summary>
        /// <param name="cell">마우스가 나간 칸</param>
        private void HandleHoverExit(SkillCellView cell)
        {
            OnHoverEnded?.Invoke();
        }

        /// <summary>스킬이 있는 슬롯 칸을 우클릭했으면 해제 요청을 보낸다.</summary>
        /// <param name="cell">우클릭한 칸</param>
        private void HandleRightClick(SkillCellView cell)
        {
            if (cell.IsSlot && cell != basicAttackCell && cell.Data.HasValue)
            {
                OnSlotRightClicked?.Invoke(cell.Index);
            }
        }

        /// <summary>스킬이 있는 칸이면 드래그를 시작하고 고스트를 띄운다 (평타 칸은 꺼낼 수 없다).</summary>
        /// <param name="cell">드래그를 시작한 칸</param>
        private void HandleBeginDrag(SkillCellView cell)
        {
            if (!cell.Data.HasValue || cell == basicAttackCell)
            {
                return;
            }
            OnHoverEnded?.Invoke();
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

        /// <summary>슬롯·평타 칸 위에 놓였으면 출발 칸에 따라 장착 요청을 보낸다.</summary>
        /// <param name="target">놓인 칸</param>
        private void HandleDrop(SkillCellView target)
        {
            if (dragSource == null || !target.IsSlot || target.IsLocked)
            {
                return;
            }
            if (target == basicAttackCell)
            {
                if (!dragSource.IsSlot) OnListDroppedOnBasic?.Invoke(dragSource.Index);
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
