using System;
using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 병사나 기물 하나에 걸린 상태이상 모음: 걸린 인스턴스를 들고 시간을 재며 도트 피해를 모아 준다 (스탯 변화는 StatusStatApplier가 건다)
    public class StatusHolder
    {
        private const float DOT_INTERVAL = 0.5f;   // 도트 피해를 주는 간격 (초)

        private readonly List<StatusInstance> instances = new List<StatusInstance>();   // 한 번이라도 걸린 종류마다 하나
        public IReadOnlyList<StatusInstance> Instances => instances;
        private readonly Dictionary<EStatus, float> cooldowns = new Dictionary<EStatus, float>();

        private readonly List<StatusInstance> dueDots = new List<StatusInstance>();   // 이번에 피해를 줄 인스턴스, Tick마다 다시 채운다
        private float dotWait;

        public event Action OnChanged;               // 걸리거나 풀리거나 겹·시간이 바뀜 (걸림·풀림보다 먼저 알린다)
        public event Action<StatusData> OnAdded;     // 없던 상태이상이 걸림 (겹이나 시간만 늘면 알리지 않는다)
        public event Action<StatusData> OnRemoved;   // 걸린 상태이상이 풀림 (시간이 다 되거나 없앰)

        private readonly List<(StatusData data, object source, int stacks)> lastCleared = new List<(StatusData, object, int)>();
        public IReadOnlyList<(StatusData data, object source, int stacks)> LastCleared => lastCleared;   // 마지막으로 모두 없앨 때 걸려 있던 것

        #region 걸고 지우기

        /// <summary>상태이상을 건다 (다시 걸리는 대기 시간이 남았으면 실패).</summary>
        /// <param name="status">상태이상 종류</param>
        /// <param name="damagePerSecond">도트 1겹의 초당 피해</param>
        /// <param name="attacker">건 기물</param>
        /// <param name="duration">지속 시간 (초), 0 이하면 데이터를 따른다</param>
        /// <param name="stacks">한 번에 거는 겹 수 (1 이상)</param>
        /// <param name="maxStacks">거는 쪽이 늘린 최대 겹, 데이터보다 작으면 데이터를 따른다</param>
        /// <returns>걸렸는지</returns>
        public bool TryAdd(EStatus status, double damagePerSecond, object attacker, float duration = -1f, int stacks = 1, int maxStacks = 0)
        {
            if (cooldowns.TryGetValue(status, out float wait) && wait > 0f) return false;
            StatusInstance instance = Find(status);
            if (instance == null)
            {
                instance = StatusFactory.Create(status);
                instances.Add(instance);
            }
            bool isAdded = !instance.IsActive;
            instance.Add(stacks, damagePerSecond, attacker, duration, maxStacks);
            if (instance.Data.Cooldown > 0f) cooldowns[status] = instance.Data.Cooldown;
            OnChanged?.Invoke();
            if (isAdded) OnAdded?.Invoke(instance.Data);
            return true;
        }

        /// <summary>시간을 흘려보내고 간격이 되면 도트 피해가 쌓인 인스턴스를 돌려준다.</summary>
        /// <param name="deltaTime">흐른 시간 (초)</param>
        /// <returns>피해를 줄 인스턴스 (다음 Tick에서 다시 채우니 바로 쓴다), 없으면 빈 목록</returns>
        public IReadOnlyList<StatusInstance> Tick(float deltaTime)
        {
            dueDots.Clear();
            bool isDotting = false;
            double pending = 0d;
            foreach (StatusInstance instance in instances)
            {
                bool isActive = instance.IsActive;
                instance.Tick(deltaTime);
                pending += instance.Pending;
                isDotting |= instance.Data.IsDamageOverTime && instance.IsActive;
                if (!isActive || instance.IsActive) continue;
                OnChanged?.Invoke();
                OnRemoved?.Invoke(instance.Data);
            }
            if (cooldowns.Count > 0) foreach (EStatus key in new List<EStatus>(cooldowns.Keys)) cooldowns[key] -= deltaTime;
            dotWait -= deltaTime;
            if (pending <= 0d || (dotWait > 0f && isDotting)) return dueDots;
            foreach (StatusInstance instance in instances) if (instance.Pending > 0d) dueDots.Add(instance);
            dotWait = DOT_INTERVAL;
            return dueDots;
        }

        /// <summary>걸려 있으면 그 상태이상만 없앤다.</summary>
        /// <param name="status">상태이상 종류</param>
        public void Remove(EStatus status)
        {
            StatusInstance instance = Find(status);
            if (instance == null || !instance.IsActive) return;
            instance.Clear();
            OnChanged?.Invoke();
            OnRemoved?.Invoke(instance.Data);
        }

        /// <summary>걸린 것을 모두 없애고 무엇이 몇 겹 걸려 있었는지 남겨 둔다.</summary>
        public void Clear()
        {
            lastCleared.Clear();
            foreach (StatusInstance instance in instances) if (instance.IsActive) lastCleared.Add((instance.Data, instance.Source, instance.Stacks));
            foreach (StatusInstance instance in instances)
            {
                instance.Clear();
                instance.TakePending();
            }
            cooldowns.Clear();
            OnChanged?.Invoke();
            foreach ((StatusData data, object _, int _) in lastCleared) OnRemoved?.Invoke(data);
        }

        #endregion

        #region 지금 걸린 것 보기

        /// <summary>그 상태이상이 걸려 있는지 확인한다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>걸려 있는지</returns>
        public bool Has(EStatus status)
        {
            StatusInstance instance = Find(status);
            return instance != null && instance.IsActive;
        }

        /// <summary>그 상태이상의 겹 수를 구한다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>겹 수, 안 걸렸으면 0</returns>
        public int Stacks(EStatus status)
        {
            StatusInstance instance = Find(status);
            return instance != null && instance.IsActive ? instance.Stacks : 0;
        }

        /// <summary>그 상태이상을 마지막으로 건 기물을 찾는다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>건 기물, 걸린 적이 없으면 null</returns>
        public object SourceOf(EStatus status)
        {
            return Find(status)?.Source;
        }

        /// <summary>걸린 것 중 그 동작을 막거나 바꾸는 것이 있는지 확인한다.</summary>
        /// <param name="flag">동작</param>
        /// <returns>있는지</returns>
        public bool HasFlag(EStatusFlag flag)
        {
            foreach (StatusInstance instance in instances) if (instance.IsActive && (instance.Data.Flags & flag) != 0) return true;
            return false;
        }

        /// <summary>걸려 있는 해로운 상태이상 가짓수를 센다.</summary>
        /// <returns>가짓수</returns>
        public int Count()
        {
            int count = 0;
            foreach (StatusInstance instance in instances) if (instance.IsActive && !instance.Data.IsBuff) count++;
            return count;
        }

        /// <summary>걸려 있는 상태이상을 순서가 앞선 것부터 모은다.</summary>
        /// <param name="result">비우고 담을 목록</param>
        public void CollectActive(List<StatusData> result)
        {
            result.Clear();
            foreach (StatusInstance instance in instances)
            {
                if (!instance.IsActive) continue;
                int index = result.FindIndex(data => data.ColorPriority < instance.Data.ColorPriority);
                result.Insert(index < 0 ? result.Count : index, instance.Data);
            }
        }

        /// <summary>걸린 것 중 색 순서가 가장 앞선 데이터를 찾는다.</summary>
        /// <returns>데이터, 없으면 null</returns>
        public StatusData FindTop()
        {
            StatusData top = null;
            foreach (StatusInstance instance in instances) if (instance.IsActive && (top == null || instance.Data.ColorPriority > top.ColorPriority)) top = instance.Data;
            return top;
        }

        /// <summary>걸린 인스턴스를 찾는다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>인스턴스, 한 번도 안 걸렸으면 null</returns>
        private StatusInstance Find(EStatus status)
        {
            foreach (StatusInstance instance in instances) if (instance.Data.Type == status) return instance;
            return null;
        }

        #endregion

        #region 방금 지워진 것 보기

        /// <summary>마지막으로 모두 없앨 때 그 상태이상이 걸려 있었는지 확인한다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>걸려 있었는지</returns>
        public bool WasCleared(EStatus status)
        {
            return ClearedStacks(status) > 0;
        }

        /// <summary>마지막으로 모두 없앨 때 쌓여 있던 그 상태이상의 겹 수를 구한다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>겹 수, 안 걸려 있었으면 0</returns>
        public int ClearedStacks(EStatus status)
        {
            foreach ((StatusData data, object _, int stacks) in lastCleared) if (data.Type == status) return stacks;
            return 0;
        }

        #endregion
    }
}
