using System;
using System.Collections.Generic;

namespace Skills
{
    // 플레이어가 익힌 스킬 목록과 장착 슬롯, 배우지 않은 스킬은 모두 배울 수 있다
    public class SkillContainer
    {
        public const int SLOT_COUNT = 4;   // 기본 슬롯 수, 스탯 연동은 나중에

        private readonly List<SkillData> learned = new List<SkillData>();
        private readonly SkillData[] slots = new SkillData[SLOT_COUNT];   // 빈 슬롯은 null

        public IReadOnlyList<SkillData> Learned => learned;
        public IReadOnlyList<SkillData> Slots => slots;

        public event Action<SkillData> OnLearned;   // 새로 익힌 스킬
        public event Action OnSlotsChanged;         // 슬롯 장착·해제

        /// <summary>아직 배우지 않은 스킬이면 익힌다.</summary>
        /// <param name="skill">배울 스킬</param>
        /// <returns>새로 익혔는지 (null이거나 이미 배웠으면 false)</returns>
        public bool TryLearn(SkillData skill)
        {
            if (skill == null || learned.Contains(skill))
            {
                return false;
            }
            learned.Add(skill);
            OnLearned?.Invoke(skill);
            return true;
        }

        /// <summary>익힌 스킬을 슬롯에 장착한다. 다른 슬롯에 있던 스킬이면 두 슬롯을 맞바꾼다.</summary>
        /// <param name="slotIndex">장착할 슬롯 번호</param>
        /// <param name="skill">장착할 스킬</param>
        /// <returns>슬롯이 바뀌었는지</returns>
        public bool Equip(int slotIndex, SkillData skill)
        {
            if (!IsValidSlot(slotIndex) || skill == null || !learned.Contains(skill))
            {
                return false;
            }
            int current = Array.IndexOf(slots, skill);
            if (current == slotIndex)
            {
                return false;
            }
            if (current >= 0)
            {
                slots[current] = slots[slotIndex];
            }
            slots[slotIndex] = skill;
            OnSlotsChanged?.Invoke();
            return true;
        }

        /// <summary>슬롯을 비운다.</summary>
        /// <param name="slotIndex">비울 슬롯 번호</param>
        /// <returns>비웠는지 (이미 비어 있으면 false)</returns>
        public bool Unequip(int slotIndex)
        {
            if (!IsValidSlot(slotIndex) || slots[slotIndex] == null)
            {
                return false;
            }
            slots[slotIndex] = null;
            OnSlotsChanged?.Invoke();
            return true;
        }

        /// <summary>슬롯 번호가 범위 안인지 검사한다.</summary>
        /// <param name="slotIndex">검사할 슬롯 번호</param>
        /// <returns>유효한지</returns>
        private static bool IsValidSlot(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < SLOT_COUNT;
        }
    }
}
