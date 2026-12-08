using System;
using System.Collections.Generic;
using Items;
using UnityEngine;

namespace Skills.UI
{
    // SkillContainer와 SkillUI를 잇는다: 습득·슬롯 변경 → 화면 갱신, 드래그 → 장착, 슬롯 우클릭 → 해제
    public class SkillPresenter : IDisposable
    {
        private readonly SkillContainer skills;
        private readonly SkillUI view;
        private readonly List<SkillCellData> listBuffer = new List<SkillCellData>();
        private readonly List<SkillCellData?> slotBuffer = new List<SkillCellData?>();

        /// <summary>모델·뷰 이벤트를 구독하고 목록과 슬롯을 한 번 그린다.</summary>
        /// <param name="skills">익힌 스킬과 슬롯 모델</param>
        /// <param name="view">스킬 시트</param>
        public SkillPresenter(SkillContainer skills, SkillUI view)
        {
            this.skills = skills;
            this.view = view;
            skills.OnLearned += HandleLearned;
            skills.OnSlotsChanged += RefreshSlots;
            view.OnListDroppedOnSlot += HandleListDroppedOnSlot;
            view.OnSlotDroppedOnSlot += HandleSlotDroppedOnSlot;
            view.OnSlotRightClicked += HandleSlotRightClicked;
            RefreshList();
            RefreshSlots();
        }

        /// <summary>모델·뷰 구독을 해제한다.</summary>
        public void Dispose()
        {
            skills.OnLearned -= HandleLearned;
            skills.OnSlotsChanged -= RefreshSlots;
            if (view != null)
            {
                view.OnListDroppedOnSlot -= HandleListDroppedOnSlot;
                view.OnSlotDroppedOnSlot -= HandleSlotDroppedOnSlot;
                view.OnSlotRightClicked -= HandleSlotRightClicked;
            }
        }

        /// <summary>새로 익힌 스킬이 생기면 목록을 다시 그린다.</summary>
        /// <param name="skill">새로 익힌 스킬</param>
        private void HandleLearned(SkillData skill)
        {
            RefreshList();
        }

        /// <summary>익힌 스킬 목록을 뷰에 넣는다.</summary>
        private void RefreshList()
        {
            listBuffer.Clear();
            foreach (SkillData skill in skills.Learned)
            {
                listBuffer.Add(ToCell(skill));
            }
            view.SetList(listBuffer);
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
            skills.Equip(slotIndex, skills.Learned[listIndex]);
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
            return new SkillCellData(skill.Icon, name, GetGradeColor(skill.Grade));
        }

        /// <summary>등급별 이름 색을 반환한다.</summary>
        /// <param name="grade">스킬 등급</param>
        /// <returns>글자색</returns>
        private static Color GetGradeColor(EItemGrade grade)
        {
            switch (grade)
            {
                case EItemGrade.Rare:
                    return new Color(0.15f, 0.35f, 0.85f);
                case EItemGrade.Unique:
                    return new Color(0.55f, 0.2f, 0.75f);
                case EItemGrade.Legend:
                    return new Color(0.9f, 0.5f, 0.05f);
                case EItemGrade.Mythic:
                    return new Color(0.85f, 0.1f, 0.15f);
                default:
                    return new Color(0.25f, 0.15f, 0.05f);
            }
        }
    }
}
