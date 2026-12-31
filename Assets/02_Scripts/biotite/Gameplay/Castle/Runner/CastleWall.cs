using System;

namespace CastleSystem
{
    // 성벽의 체력: 깎이고, 처음으로 10% 줄 때마다 알리며, 0이 되면 부서진다 (회복하지 않는다)
    public class CastleWall
    {
        private const double STEP = 0.1d;        // 이만큼 줄 때마다 한 번 알린다 (최대 체력 비율)
        private const int MAX_STEPS = 9;         // 한 대결에서 알리는 최대 횟수 (0이 되면 대결이 끝난다)
        private const int HALF_STEP = 5;         // 절반이 되는 횟수
        private const double ROUNDING = 1e-6d;   // 정확히 10%씩 줄 때 소수 오차로 빠지지 않게 더하는 값

        public double MaxHp { get; private set; }
        public double Hp { get; private set; }
        public bool IsBroken => Hp <= 0d;

        private int steps;                 // 이번 대결에서 지나간 10% 수
        public event Action OnStepped;     // 체력이 처음으로 10% 더 줄어듦
        public event Action OnHalved;      // 체력이 처음으로 절반이 됨

        /// <summary>대결 전으로 되돌려 가득 채운다.</summary>
        /// <param name="maxHp">최대 체력</param>
        public void Refill(double maxHp)
        {
            MaxHp = maxHp;
            Hp = maxHp;
            steps = 0;
        }

        /// <summary>남이 계산한 체력을 그대로 보인다, 줄어든 것을 알리지 않는다.</summary>
        /// <param name="hp">남은 체력</param>
        /// <param name="maxHp">최대 체력</param>
        public void Show(double hp, double maxHp)
        {
            Hp = hp;
            MaxHp = maxHp;
        }

        /// <summary>잃은 만큼은 그대로 두고 최대 체력을 바꾼다, 부서진 성벽은 되살아나지 않는다.</summary>
        /// <param name="maxHp">새 최대 체력</param>
        public void Resize(double maxHp)
        {
            if (!IsBroken) Hp = Math.Max(1d, Hp + maxHp - MaxHp);
            MaxHp = maxHp;
        }

        /// <summary>체력을 잃고, 처음으로 10%씩 더 줄어든 만큼 알린다.</summary>
        /// <param name="amount">잃을 양</param>
        public void Lose(double amount)
        {
            if (IsBroken) return;
            Hp = Math.Max(0d, Hp - amount);
            int passed = Math.Min(MAX_STEPS, (int)Math.Floor((1d - Hp / MaxHp) / STEP + ROUNDING));
            while (steps < passed)
            {
                steps++;
                OnStepped?.Invoke();
                if (steps == HALF_STEP) OnHalved?.Invoke();
            }
        }
    }
}
