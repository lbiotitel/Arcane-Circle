namespace WagonSystem
{
    // 대상 하나에 걸려 있는 상태이상 한 종류: 자기 데이터로 시간·겹·도트를 처리한다
    public class StatusInstance
    {
        public StatusData Data { get; }
        public float Remaining { get; private set; }
        public int Stacks { get; private set; }
        public double DamagePerSecond { get; private set; }
        public object Source { get; private set; }
        public bool IsActive => Remaining > 0f;

        public double Pending { get; private set; }   // 쌓였지만 아직 주지 않은 도트 피해

        /// <summary>데이터를 정해 빈 상태로 만든다.</summary>
        /// <param name="data">상태이상 데이터</param>
        public StatusInstance(StatusData data)
        {
            Data = data;
        }

        /// <summary>겹을 더하고 시간을 늘리며 더 센 피해와 건 기물을 남긴다.</summary>
        /// <param name="stacks">더할 겹</param>
        /// <param name="damagePerSecond">겹당 초당 피해</param>
        /// <param name="source">건 기물</param>
        /// <param name="duration">지속 시간 (초), 0 이하면 데이터를 따른다</param>
        public void Add(int stacks, double damagePerSecond, object source, float duration)
        {
            if (!IsActive) Stacks = 0;
            DamagePerSecond = IsActive ? System.Math.Max(DamagePerSecond, damagePerSecond) : damagePerSecond;
            Stacks = Data.MaxStacks > 0 ? System.Math.Min(Data.MaxStacks, Stacks + stacks) : Stacks + stacks;
            Remaining = System.Math.Max(Remaining, duration > 0f ? duration : Data.Duration);
            Source = source;
        }

        /// <summary>시간을 흘려보내고 그동안의 도트 피해를 쌓는다.</summary>
        /// <param name="deltaTime">흐른 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (!IsActive) return;
            if (Data.DealsDamage) Pending += DamagePerSecond * Stacks * System.Math.Min(deltaTime, Remaining);
            Remaining -= deltaTime;
            if (!IsActive) Stacks = 0;
        }

        /// <summary>쌓인 도트 피해를 꺼내고 비운다.</summary>
        /// <returns>꺼낸 피해</returns>
        public double TakePending()
        {
            double pending = Pending;
            Pending = 0d;
            return pending;
        }

        /// <summary>걸린 것을 없앤다 (이미 쌓인 피해는 남는다).</summary>
        public void Clear()
        {
            Remaining = 0f;
            Stacks = 0;
        }
    }
}
