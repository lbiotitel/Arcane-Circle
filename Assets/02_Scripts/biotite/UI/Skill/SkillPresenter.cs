using System;
using System.Collections.Generic;
using Items;
using UISystem;

namespace Skills.UI
{
    // SkillContainer와 SkillUI를 잇는다: 습득·슬롯 변경 → 화면 갱신, 드래그 → 장착, 슬롯 우클릭 → 해제, 마우스 올림 → 마법서 툴팁
    public class SkillPresenter : IDisposable
    {
        private readonly SkillContainer skills;
        private readonly SkillUI view;
        private readonly List<SkillCellData> listBuffer = new List<SkillCellData>();
        private readonly List<SkillCellData?> slotBuffer = new List<SkillCellData?>();
        private readonly List<SkillData> sortedLearned = new List<SkillData>();   // 목록에 그린 순서 (등급 높은 순)

        private readonly IUIContainer popup;
        private readonly Dictionary<SkillData, SpellBookData> bookBySkill = new Dictionary<SkillData, SpellBookData>();   // 툴팁에 보일 스킬의 마법서
        private SpellBookTooltipUI tooltip;   // 열려 있는 툴팁, 없으면 null

        /// <summary>모델·뷰 이벤트를 구독하고 목록과 슬롯을 한 번 그린다.</summary>
        /// <param name="skills">익힌 스킬과 슬롯 모델</param>
        /// <param name="view">스킬 시트</param>
        /// <param name="books">스킬별 마법서를 찾을 마법서 목록</param>
        /// <param name="popup">툴팁을 열 팝업 컨테이너</param>
        public SkillPresenter(SkillContainer skills, SkillUI view, IReadOnlyList<SpellBookData> books, IUIContainer popup)
        {
            this.skills = skills;
            this.view = view;
            this.popup = popup;
            foreach (SpellBookData book in books)
            {
                if (book.Skill != null)
                {
                    bookBySkill[book.Skill] = book;
                }
            }
            skills.OnLearned += HandleLearned;
            skills.OnSlotsChanged += RefreshSlots;
            view.OnListDroppedOnSlot += HandleListDroppedOnSlot;
            view.OnSlotDroppedOnSlot += HandleSlotDroppedOnSlot;
            view.OnSlotRightClicked += HandleSlotRightClicked;
            view.OnCellHovered += HandleCellHovered;
            view.OnHoverEnded += HideTooltip;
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
                view.OnCellHovered -= HandleCellHovered;
                view.OnHoverEnded -= HideTooltip;
            }
        }

        /// <summary>마우스를 올린 칸의 스킬에 마법서가 있으면 마법서 툴팁을 연다.</summary>
        /// <param name="isSlot">슬롯 칸인지 (아니면 목록 칸)</param>
        /// <param name="index">목록 또는 슬롯 번호</param>
        private void HandleCellHovered(bool isSlot, int index)
        {
            SkillData skill = isSlot ? skills.Slots[index] : sortedLearned[index];
            if (skill == null || !bookBySkill.TryGetValue(skill, out SpellBookData book))
            {
                HideTooltip();
                return;
            }
            tooltip = popup.Open<SpellBookTooltipUI>();
            tooltip.OpenUI(book);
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

        /// <summary>익힌 스킬을 등급 높은 순, 원소, 이름 순으로 정렬해 뷰에 넣는다.</summary>
        private void RefreshList()
        {
            sortedLearned.Clear();
            sortedLearned.AddRange(skills.Learned);
            sortedLearned.Sort(CompareForList);
            listBuffer.Clear();
            foreach (SkillData skill in sortedLearned)
            {
                listBuffer.Add(ToCell(skill));
            }
            view.SetList(listBuffer);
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

        /// <summary>슬롯 상태를 뷰에 넣는다.</summary>
        private void RefreshSlots()
        {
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
