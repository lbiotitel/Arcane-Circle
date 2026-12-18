namespace WagonSystem
{
    // 대상 하나에 걸려 있는 상태이상 한 종류: 자기 데이터로 시간·겹·도트·배율을 처리한다
    public class StatusInstance
    {
        public StatusData Data { get; }
        public float Remaining { get; private set; }
        public int Stacks { get; private set; }
        public double DamagePerSecond { get; private set; }
        public object Source { get; private set; }
        public bool IsActive => Remaining > 0f;
        public float SpeedRate => IsActive ? Data.SpeedRate : 1f;
        public double DealtRate => IsActive ? System.Math.Max(0d, 1d - Data.DealtCutPerStack * Stacks) : 1d;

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

        /// <summary>받는 피해 배율을 구한다 (조합 상태이상이 함께 걸렸으면 더 곱한다).</summary>
        /// <param name="holder">함께 걸린 상태이상을 볼 모음</param>
        /// <returns>배율</returns>
        public double DamageRate(StatusHolder holder)
        {
            if (!IsActive) return 1d;
            double rate = Data.DamageRate;
            if (Data.HasCombo && holder.Has(Data.ComboWith)) rate *= Data.ComboDamageRate;
            return rate;
        }

        /// <summary>시간을 흘려보내고 그동안 준 도트 피해를 구한다.</summary>
        /// <param name="deltaTime">흐른 시간 (초)</param>
        /// <returns>이번에 쌓인 피해</returns>
        public double Tick(float deltaTime)
        {
            if (!IsActive) return 0d;
            double damage = Data.DealsDamage ? DamagePerSecond * Stacks * System.Math.Min(deltaTime, Remaining) : 0d;
            Remaining -= deltaTime;
            if (!IsActive) Stacks = 0;
            return damage;
        }

        /// <summary>걸린 것을 없앤다.</summary>
        public void Clear()
        {
            Remaining = 0f;
            Stacks = 0;
        }
    }
}
