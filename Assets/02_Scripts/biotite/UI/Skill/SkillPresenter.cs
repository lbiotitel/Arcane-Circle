using System;
using System.Collections.Generic;
using UISystem;

namespace Skills.UI
{
    // SkillContainer와 SkillUI를 잇는다: 습득·슬롯 변경 → 화면 갱신, 드래그 → 장착(평타 칸 포함), 슬롯 우클릭 → 해제, 마우스 올림 → 스킬 툴팁
    public class SkillPresenter : IDisposable
    {
        private readonly SkillContainer skills;
        private readonly SkillUI view;
        private readonly List<SkillCellData> listBuffer = new List<SkillCellData>();
        private readonly List<SkillCellData?> slotBuffer = new List<SkillCellData?>();
        private readonly List<SkillData> sortedLearned = new List<SkillData>();   // 목록에 그린 순서 (분류에 맞는 것만, 등급 높은 순)

        private static readonly string[] filterNames = { "전체", "평타", "충전 스킬" };   // 분류 항목 (번호 = ESkillFilter)
        private ESkillFilter filter = ESkillFilter.All;

        private readonly IUIContainer popup;
        private SkillTooltipUI tooltip;   // 열려 있는 툴팁, 없으면 null

        /// <summary>모델·뷰 이벤트를 구독하고 목록과 슬롯을 한 번 그린다.</summary>
        /// <param name="skills">익힌 스킬과 슬롯 모델</param>
        /// <param name="view">스킬 시트</param>
        /// <param name="popup">툴팁을 열 팝업 컨테이너</param>
        public SkillPresenter(SkillContainer skills, SkillUI view, IUIContainer popup)
        {
            this.skills = skills;
            this.view = view;
            this.popup = popup;
            skills.OnLearned += HandleLearned;
            skills.OnSlotsChanged += RefreshSlots;
            view.OnListDroppedOnSlot += HandleListDroppedOnSlot;
            view.OnSlotDroppedOnSlot += HandleSlotDroppedOnSlot;
            view.OnSlotRightClicked += HandleSlotRightClicked;
            view.OnListDroppedOnBasic += HandleListDroppedOnBasic;
            view.OnCellHovered += HandleCellHovered;
            view.OnBasicAttackHovered += HandleBasicAttackHovered;
            view.OnHoverEnded += HideTooltip;
            view.OnFilterChanged += HandleFilterChanged;
            view.SetFilterOptions(filterNames, (int)filter);
            RefreshList();
            RefreshSlots();
        }

        /// <summary>툴팁을 닫고 모델·뷰 구독을 해제한다.</summary>
        public void Dispose()
        {
            HideTooltip();
            skills.OnLearned -= HandleLearned;
            skills.OnSlotsChanged -= RefreshSlots;
            if (view != null)
            {
                view.OnListDroppedOnSlot -= HandleListDroppedOnSlot;
                view.OnSlotDroppedOnSlot -= HandleSlotDroppedOnSlot;
                view.OnSlotRightClicked -= HandleSlotRightClicked;
                view.OnListDroppedOnBasic -= HandleListDroppedOnBasic;
                view.OnCellHovered -= HandleCellHovered;
                view.OnBasicAttackHovered -= HandleBasicAttackHovered;
                view.OnHoverEnded -= HideTooltip;
                view.OnFilterChanged -= HandleFilterChanged;
            }
        }

        /// <summary>마우스를 올린 칸에 스킬이 있으면 스킬 툴팁을 연다.</summary>
        /// <param name="isSlot">슬롯 칸인지 (아니면 목록 칸)</param>
        /// <param name="index">목록 또는 슬롯 번호</param>
        private void HandleCellHovered(bool isSlot, int index)
        {
            ShowTooltip(isSlot ? skills.Slots[index] : sortedLearned[index]);
        }

        /// <summary>평타 칸에 마우스가 올라오면 평타 툴팁을 연다.</summary>
        private void HandleBasicAttackHovered()
        {
            ShowTooltip(skills.BasicAttack);
        }

        /// <summary>스킬 툴팁을 연다. 스킬이 없으면 닫는다.</summary>
        /// <param name="skill">보여 줄 스킬</param>
        private void ShowTooltip(SkillData skill)
        {
            if (skill == null)
            {
                HideTooltip();
                return;
            }
            if (tooltip == null || !tooltip.IsOpen) tooltip = popup.Open<SkillTooltipUI>();
            tooltip.OpenUI(skill);
        }

        /// <summary>열린 툴팁이 있으면 닫는다.</summary>
        private void HideTooltip()
        {
            if (tooltip != null && tooltip.IsOpen)
            {
                popup.Close(tooltip);
            }
            tooltip = null;
        }

        /// <summary>새로 익힌 스킬이 생기면 목록을 다시 그린다.</summary>
        /// <param name="skill">새로 익힌 스킬</param>
        private void HandleLearned(SkillData skill)
        {
            RefreshList();
        }

        /// <summary>고른 분류로 목록을 다시 그린다.</summary>
        /// <param name="index">고른 분류 번호</param>
        private void HandleFilterChanged(int index)
        {
            filter = (ESkillFilter)index;
            RefreshList();
        }

        /// <summary>분류에 맞는 익힌 스킬을 등급 높은 순, 원소, 이름 순으로 정렬해 뷰에 넣는다.</summary>
        private void RefreshList()
        {
            sortedLearned.Clear();
            foreach (SkillData skill in skills.Learned)
            {
                if (MatchesFilter(skill)) sortedLearned.Add(skill);
            }
            sortedLearned.Sort(CompareForList);
            listBuffer.Clear();
            foreach (SkillData skill in sortedLearned)
            {
                listBuffer.Add(ToCell(skill));
            }
            view.SetList(listBuffer);
        }

        /// <summary>스킬이 고른 분류에 맞는지 검사한다.</summary>
        /// <param name="skill">검사할 스킬</param>
        /// <returns>목록에 보일지</returns>
        private bool MatchesFilter(SkillData skill)
        {
            return filter switch
            {
                ESkillFilter.BasicAttack => skill is BasicAttackSkillData,
                ESkillFilter.Charge => skill is CooldownSkillData,
                _ => true,
            };
        }

        /// <summary>목록 정렬 순서를 비교한다: 등급 높은 순, 같으면 원소 순, 같으면 이름 순.</summary>
        /// <param name="a">비교할 스킬</param>
        /// <param name="b">비교할 스킬</param>
        /// <returns>a가 앞이면 음수</returns>
        private static int CompareForList(SkillData a, SkillData b)
        {
            if (a.Grade != b.Grade) return b.Grade.CompareTo(a.Grade);
            if (a.Element != b.Element) return a.Element.CompareTo(b.Element);
            return string.CompareOrdinal(a.DisplayName, b.DisplayName);
        }

        /// <summary>슬롯·평타 칸 상태를 뷰에 넣는다.</summary>
        private void RefreshSlots()
        {
            view.SetBasicAttack(skills.BasicAttack != null ? ToCell(skills.BasicAttack) : (SkillCellData?)null);
            slotBuffer.Clear();
            foreach (SkillData skill in skills.Slots)
            {
                slotBuffer.Add(skill != null ? ToCell(skill) : (SkillCellData?)null);
            }
            view.SetSlots(slotBuffer);
        }

        /// <summary>목록의 스킬을 놓은 슬롯에 장착한다.</summary>
        /// <param name="listIndex">목록 번호</param>
        /// <param name="slotIndex">슬롯 번호</param>
        private void HandleListDroppedOnSlot(int listIndex, int slotIndex)
        {
            skills.Equip(slotIndex, sortedLearned[listIndex]);
        }

        /// <summary>목록의 스킬이 평타면 평타 칸에 끼운다.</summary>
        /// <param name="listIndex">목록 번호</param>
        private void HandleListDroppedOnBasic(int listIndex)
        {
            if (sortedLearned[listIndex] is BasicAttackSkillData basicAttack) skills.EquipBasicAttack(basicAttack);
        }

        /// <summary>슬롯의 스킬을 다른 슬롯으로 옮긴다 (있던 스킬과 맞바꾼다).</summary>
        /// <param name="fromSlot">원래 슬롯 번호</param>
        /// <param name="toSlot">놓은 슬롯 번호</param>
        private void HandleSlotDroppedOnSlot(int fromSlot, int toSlot)
        {
            skills.Equip(toSlot, skills.Slots[fromSlot]);
        }

        /// <summary>우클릭한 슬롯을 비운다.</summary>
        /// <param name="slotIndex">슬롯 번호</param>
        private void HandleSlotRightClicked(int slotIndex)
        {
            skills.Unequip(slotIndex);
        }

        /// <summary>스킬을 칸에 그릴 값으로 바꾼다.</summary>
        /// <param name="skill">바꿀 스킬</param>
        /// <returns>칸 값</returns>
        private static SkillCellData ToCell(SkillData skill)
        {
            string name = string.IsNullOrEmpty(skill.DisplayName) ? skill.name : skill.DisplayName;
            return new SkillCellData(skill.Icon, name, GradeStyle.GetColor(skill.Grade));
        }
    }
}
