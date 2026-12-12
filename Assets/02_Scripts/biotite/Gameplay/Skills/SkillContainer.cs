using System;
using System.Collections.Generic;

namespace Skills
{
    // 플레이어가 익힌 스킬 목록과 장착 슬롯·평타 슬롯, 배우지 않은 스킬은 모두 배울 수 있다
    public class SkillContainer
    {
        public const int DEFAULT_SLOT_COUNT = 4;   // 스탯을 적용하기 전 슬롯 수
        public const int MAX_SLOT_COUNT = 8;

        private readonly List<SkillData> learned = new List<SkillData>();
        private readonly List<SkillData> slots = new List<SkillData>(new SkillData[DEFAULT_SLOT_COUNT]);   // 빈 슬롯은 null

        public IReadOnlyList<SkillData> Learned => learned;
        public IReadOnlyList<SkillData> Slots => slots;
        public BasicAttackSkillData BasicAttack { get; private set; }   // 평타 슬롯, 비었으면 null

        public event Action<SkillData> OnLearned;   // 새로 익힌 스킬
        public event Action OnSlotsChanged;         // 슬롯·평타 장착·해제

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

        /// <summary>슬롯 수를 바꾼다. 줄어들면 넘친 슬롯의 스킬은 해제된다.</summary>
        /// <param name="count">새 슬롯 수 (1~MAX_SLOT_COUNT로 맞춘다)</param>
        public void SetSlotCount(int count)
        {
            count = Math.Clamp(count, 1, MAX_SLOT_COUNT);
            if (count == slots.Count) return;
            while (slots.Count > count) slots.RemoveAt(slots.Count - 1);
            while (slots.Count < count) slots.Add(null);
            OnSlotsChanged?.Invoke();
        }

        /// <summary>익힌 충전 스킬을 슬롯에 장착한다. 다른 슬롯에 있던 스킬이면 두 슬롯을 맞바꾼다.</summary>
        /// <param name="slotIndex">장착할 슬롯 번호</param>
        /// <param name="skill">장착할 스킬 (충전 스킬만)</param>
        /// <returns>슬롯이 바뀌었는지</returns>
        public bool Equip(int slotIndex, SkillData skill)
        {
            if (!IsValidSlot(slotIndex) || !(skill is CooldownSkillData) || !learned.Contains(skill))
            {
                return false;
            }
            int current = slots.IndexOf(skill);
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

        /// <summary>익힌 평타를 평타 슬롯에 끼운다.</summary>
        /// <param name="basicAttack">끼울 평타</param>
        /// <returns>바뀌었는지 (같은 평타이거나 익히지 않았으면 false)</returns>
        public bool EquipBasicAttack(BasicAttackSkillData basicAttack)
        {
            if (basicAttack == null || basicAttack == BasicAttack || !learned.Contains(basicAttack)) return false;
            BasicAttack = basicAttack;
            OnSlotsChanged?.Invoke();
            return true;
        }

        /// <summary>슬롯 번호가 범위 안인지 검사한다.</summary>
        /// <param name="slotIndex">검사할 슬롯 번호</param>
        /// <returns>유효한지</returns>
        private bool IsValidSlot(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < slots.Count;
        }
    }
}
