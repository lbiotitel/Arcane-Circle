using System;
using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 병사나 기물 하나에 걸린 상태이상 모음: 걸린 인스턴스를 들고 빠르기·주는 피해·받는 피해 배율과 도트 피해를 모아 준다
    public class StatusHolder
    {
        private const float DOT_INTERVAL = 0.5f;   // 도트 피해를 주는 간격 (초)

        private readonly List<StatusInstance> instances = new List<StatusInstance>();   // 한 번이라도 걸린 종류마다 하나
        private readonly Dictionary<EStatus, float> cooldowns = new Dictionary<EStatus, float>();
        private double burnPending;     // 아직 주지 않은 화상 피해
        private double poisonPending;   // 아직 주지 않은 독 피해
        private float dotWait;

        public event Action<StatusData> OnAdded;     // 없던 상태이상이 걸림 (겹이나 시간만 늘면 알리지 않는다)
        public event Action<StatusData> OnRemoved;   // 걸린 상태이상이 풀림 (시간이 다 되거나 모두 없앰)

        public int LastPoison { get; private set; }        // 마지막으로 모두 없앨 때 쌓여 있던 독 겹 수
        private readonly List<(StatusData data, object source)> lastCleared = new List<(StatusData, object)>();
        public IReadOnlyList<(StatusData data, object source)> LastCleared => lastCleared;   // 마지막으로 모두 없앨 때 걸려 있던 것

        public double CritTakenBonus => Sum(instance => instance.Data.CritTakenBonus);     // 나를 노리는 공격의 크리티컬 확률 증가
        public double ShareRatio => Sum(instance => instance.Data.ShareFromSource);        // 건 쪽이 받는 피해 중 나눠 받는 비율
        public double HealTakenRate => Product(instance => instance.Data.HealTakenRate);   // 받는 회복 배율
        public double PoisonTakenRate => Product(instance => instance.Data.PoisonTakenRate);   // 받는 독 피해 배율

        public float SpeedRate   // 공격·이동 빠르기 배율 (가장 느린 것)
        {
            get
            {
                float rate = 1f;
                foreach (StatusInstance instance in instances) rate = Math.Min(rate, instance.SpeedRate);
                return rate;
            }
        }

        public double DealtRate   // 주는 피해 배율 (걸린 것을 모두 곱함)
        {
            get
            {
                double rate = 1d;
                foreach (StatusInstance instance in instances) rate *= instance.DealtRate;
                return rate;
            }
        }

        public double DamageRate   // 받는 피해 배율 (걸린 것을 모두 곱함)
        {
            get
            {
                double rate = 1d;
                foreach (StatusInstance instance in instances) rate *= instance.DamageRate(this);
                return rate;
            }
        }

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

        /// <summary>마지막으로 모두 없앨 때 그 상태이상이 걸려 있었는지 확인한다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>걸려 있었는지</returns>
        public bool WasCleared(EStatus status)
        {
            foreach ((StatusData data, object _) in lastCleared) if (data.Type == status) return true;
            return false;
        }

        /// <summary>걸려 있는 상태이상 가짓수를 센다.</summary>
        /// <returns>가짓수</returns>
        public int Count()
        {
            int count = 0;
            foreach (StatusInstance instance in instances) if (instance.IsActive) count++;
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

        /// <summary>독을 여러 겹 한꺼번에 건다.</summary>
        /// <param name="stacks">더할 겹</param>
        /// <param name="damagePerSecond">독 1겹의 초당 피해</param>
        /// <param name="attacker">건 기물</param>
        public void AddPoison(int stacks, double damagePerSecond, object attacker)
        {
            if (stacks <= 0) return;
            Apply(EStatus.Poison, stacks, damagePerSecond, attacker, -1f);
        }

        /// <summary>상태이상을 건다 (다시 걸리는 대기 시간이 남았으면 실패).</summary>
        /// <param name="status">상태이상 종류</param>
        /// <param name="damagePerSecond">도트 1겹의 초당 피해</param>
        /// <param name="attacker">건 기물</param>
        /// <param name="duration">지속 시간 (초), 0 이하면 데이터를 따른다</param>
        /// <returns>걸렸는지</returns>
        public bool TryAdd(EStatus status, double damagePerSecond, object attacker, float duration = -1f)
        {
            if (cooldowns.TryGetValue(status, out float wait) && wait > 0f) return false;
            Apply(status, 1, damagePerSecond, attacker, duration);
            return true;
        }

        /// <summary>인스턴스에 겹을 더하고 대기 시간을 남긴다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <param name="stacks">더할 겹</param>
        /// <param name="damagePerSecond">도트 1겹의 초당 피해</param>
        /// <param name="attacker">건 기물</param>
        /// <param name="duration">지속 시간 (초), 0 이하면 데이터를 따른다</param>
        private void Apply(EStatus status, int stacks, double damagePerSecond, object attacker, float duration)
        {
            StatusInstance instance = Find(status);
            if (instance == null)
            {
                instance = StatusFactory.Create(status);
                instances.Add(instance);
            }
            bool added = !instance.IsActive;
            instance.Add(stacks, damagePerSecond, attacker, duration);
            if (instance.Data.Cooldown > 0f) cooldowns[status] = instance.Data.Cooldown;
            if (added) OnAdded?.Invoke(instance.Data);
        }

        /// <summary>시간을 흘려보내고 간격마다 모인 화상·독 피해를 나눠 돌려준다.</summary>
        /// <param name="deltaTime">흐른 시간 (초)</param>
        /// <returns>이번에 줄 피해, 없으면 0</returns>
        public (double burn, double poison) Tick(float deltaTime)
        {
            bool dotting = false;
            foreach (StatusInstance instance in instances)
            {
                bool active = instance.IsActive;
                double dealt = instance.Tick(deltaTime);
                if (instance.Data.Type == EStatus.Poison) poisonPending += dealt * PoisonTakenRate;
                else burnPending += dealt;
                dotting |= instance.Data.DealsDamage && instance.IsActive;
                if (active && !instance.IsActive) OnRemoved?.Invoke(instance.Data);
            }
            if (cooldowns.Count > 0) foreach (EStatus key in new List<EStatus>(cooldowns.Keys)) cooldowns[key] -= deltaTime;
            dotWait -= deltaTime;
            if (burnPending + poisonPending <= 0d || (dotWait > 0f && dotting)) return default;
            (double burn, double poison) due = (burnPending, poisonPending);
            burnPending = 0d;
            poisonPending = 0d;
            dotWait = DOT_INTERVAL;
            return due;
        }

        /// <summary>걸린 것을 모두 없앤다 (독 겹 수는 남겨 둔다).</summary>
        public void Clear()
        {
            LastPoison = Stacks(EStatus.Poison);
            lastCleared.Clear();
            foreach (StatusInstance instance in instances) if (instance.IsActive) lastCleared.Add((instance.Data, instance.Source));
            foreach (StatusInstance instance in instances) instance.Clear();
            cooldowns.Clear();
            burnPending = 0d;
            poisonPending = 0d;
            foreach ((StatusData data, object _) in lastCleared) OnRemoved?.Invoke(data);
        }

        /// <summary>걸린 것마다 값을 더한다.</summary>
        /// <param name="value">인스턴스에서 읽을 값</param>
        /// <returns>합</returns>
        private double Sum(Func<StatusInstance, float> value)
        {
            double sum = 0d;
            foreach (StatusInstance instance in instances) if (instance.IsActive) sum += value(instance);
            return sum;
        }

        /// <summary>걸린 것마다 값을 곱한다.</summary>
        /// <param name="value">인스턴스에서 읽을 값</param>
        /// <returns>곱</returns>
        private double Product(Func<StatusInstance, float> value)
        {
            double rate = 1d;
            foreach (StatusInstance instance in instances) if (instance.IsActive) rate *= value(instance);
            return rate;
        }

        /// <summary>걸린 인스턴스를 찾는다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>인스턴스, 한 번도 안 걸렸으면 null</returns>
        private StatusInstance Find(EStatus status)
        {
            foreach (StatusInstance instance in instances) if (instance.Data.Type == status) return instance;
            return null;
        }
    }
}
