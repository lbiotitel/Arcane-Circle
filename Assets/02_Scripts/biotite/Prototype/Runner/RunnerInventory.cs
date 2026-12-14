using System;
using System.Collections.Generic;
using Stats;

namespace Prototype.Runner
{
    // 러너 장비 모델, 끼운 5칸과 주운 장비 대기열을 들고 대기열에서 끼우기(맞바꿈)·버리기를 맡는다
    public class RunnerInventory
    {
        private readonly List<EquipmentData> queue = new List<EquipmentData>();
        private readonly int capacity;

        public EquipmentLoadout Loadout { get; }
        public IReadOnlyList<EquipmentData> Queue => queue;
        public int Capacity => capacity;

        public event Action OnChanged;   // 끼운 장비나 대기열이 바뀜

        /// <summary>장비 수정자를 걸 스탯과 대기열 칸 수를 받아 만든다.</summary>
        /// <param name="stats">플레이어 스탯</param>
        /// <param name="capacity">대기열 최대 칸 수</param>
        public RunnerInventory(StatContainer stats, int capacity)
        {
            Loadout = new EquipmentLoadout(stats);
            this.capacity = capacity;
        }

        /// <summary>대기열에 자리가 있으면 주운 장비를 뒤에 넣는다.</summary>
        /// <param name="data">주운 장비</param>
        /// <returns>넣었는지 (꽉 찼으면 false, 버려짐)</returns>
        public bool TryAdd(EquipmentData data)
        {
            if (queue.Count >= capacity) return false;
            queue.Add(data);
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>대기열 장비를 끼우고, 이전 장비가 있으면 그 자리에 돌려놓는다.</summary>
        /// <param name="index">대기열 칸 번호</param>
        public void EquipFromQueue(int index)
        {
            if (index < 0 || index >= queue.Count) return;
            EquipmentData old = Loadout.Equip(queue[index]);
            if (old != null) queue[index] = old;
            else queue.RemoveAt(index);
            OnChanged?.Invoke();
        }

        /// <summary>대기열 장비를 버린다.</summary>
        /// <param name="index">대기열 칸 번호</param>
        public void Discard(int index)
        {
            if (index < 0 || index >= queue.Count) return;
            queue.RemoveAt(index);
            OnChanged?.Invoke();
        }

        /// <summary>끼운 장비와 대기열을 모두 비운다.</summary>
        public void Clear()
        {
            Loadout.Clear();
            queue.Clear();
            OnChanged?.Invoke();
        }
    }
}
