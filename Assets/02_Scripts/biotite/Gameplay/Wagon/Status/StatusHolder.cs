using System;
using UnityEngine;

namespace WagonSystem
{
    // 병사나 기물 하나에 걸린 상태이상: 남은 시간을 재고 빠르기·받는 피해 배율·화상 피해를 알려 준다
    public class StatusHolder
    {
        private const float BURN_DURATION = 3f;
        private const float SLOW_DURATION = 3f;
        private const float CORRODE_DURATION = 4f;
        private const float STUN_DURATION = 1f;
        private const float SEAL_DURATION = 3f;
        private const float BLIND_DURATION = 4f;

        private const int MAX_BURN_STACKS = 3;       // 화상이 쌓이는 최대 횟수
        private const float BURN_INTERVAL = 0.5f;    // 화상 피해를 주는 간격 (초)
        private int burnStacks;
        private double burnPerSecond;   // 화상 1중첩의 초당 피해
        private double burnPending;     // 아직 주지 않은 화상 피해
        private float burnWait;

        private const float SLOW_RATE = 0.7f;        // 둔화 때 공격·이동 빠르기
        private const double CORRODE_RATE = 1.2d;    // 부식 때 받는 피해 배율

        private const float STUN_COOLDOWN = 5f;      // 기절이 다시 걸릴 때까지 시간 (초)
        private float stunWait;

        private readonly float[] remaining = new float[Enum.GetValues(typeof(EStatus)).Length];   // EStatus 순서 남은 시간 (초)

        public object BurnAttacker { get; private set; }   // 화상을 마지막으로 건 기물
        public float SpeedRate => Has(EStatus.Stun) ? 0f : Has(EStatus.Slow) ? SLOW_RATE : 1f;   // 공격·이동 빠르기 배율
        public double DamageRate => Has(EStatus.Corrode) ? CORRODE_RATE : 1d;                    // 받는 피해 배율

        /// <summary>상태이상이 걸려 있는지 본다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>걸려 있는지</returns>
        public bool Has(EStatus status)
        {
            return remaining[(int)status] > 0f;
        }

        /// <summary>상태이상을 걸거나 시간을 다시 채운다, 화상은 한 겹 쌓고 기절은 쉬는 시간이면 걸리지 않는다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <param name="damagePerSecond">화상 1중첩의 초당 피해</param>
        /// <param name="attacker">건 기물</param>
        /// <returns>걸렸는지</returns>
        public bool TryAdd(EStatus status, double damagePerSecond, object attacker)
        {
            if (status == EStatus.Stun)
            {
                if (stunWait > 0f) return false;
                stunWait = STUN_COOLDOWN;
            }
            if (status == EStatus.Burn)
            {
                burnPerSecond = Has(EStatus.Burn) ? Math.Max(burnPerSecond, damagePerSecond) : damagePerSecond;
                burnStacks = Mathf.Min(MAX_BURN_STACKS, burnStacks + 1);
                BurnAttacker = attacker;
            }
            remaining[(int)status] = GetDuration(status);
            return true;
        }

        /// <summary>남은 시간을 줄이고 지금 줄 화상 피해를 준다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        /// <returns>화상 피해, 줄 때가 아니면 0</returns>
        public double Tick(float deltaTime)
        {
            stunWait -= deltaTime;
            burnPending += burnPerSecond * burnStacks * Mathf.Min(deltaTime, Mathf.Max(0f, remaining[(int)EStatus.Burn]));
            for (int i = 0; i < remaining.Length; i++) if (remaining[i] > 0f) remaining[i] -= deltaTime;
            if (!Has(EStatus.Burn)) burnStacks = 0;
            burnWait -= deltaTime;
            if (burnPending <= 0d || (burnWait > 0f && Has(EStatus.Burn))) return 0d;
            double due = burnPending;
            burnPending = 0d;
            burnWait = BURN_INTERVAL;
            return due;
        }

        /// <summary>걸린 것을 모두 없앤다.</summary>
        public void Clear()
        {
            Array.Clear(remaining, 0, remaining.Length);
            burnStacks = 0;
            burnPending = 0d;
            stunWait = 0f;
        }

        /// <summary>상태이상이 이어지는 시간을 준다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>시간 (초)</returns>
        public static float GetDuration(EStatus status)
        {
            return status switch
            {
                EStatus.Burn => BURN_DURATION,
                EStatus.Slow => SLOW_DURATION,
                EStatus.Corrode => CORRODE_DURATION,
                EStatus.Seal => SEAL_DURATION,
                EStatus.Blind => BLIND_DURATION,
                _ => STUN_DURATION,
            };
        }
    }
}
