using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 마차 체력: 기물과 차체에 나눠 갖고 깎고 채우며, 그 합을 마차 체력 스탯에 맞춘다
    public class WagonHealth
    {
        private readonly PartLineup lineup;
        private StatContainer stats;   // 마차 스탯

        private double chassisBase;   // 차체 기본 체력 (기물 체력과 같은 기준)
        private double chassisHp;
        private double chassisMax;
        public bool HasChassis => chassisHp > 0d;

        private double hpScale = 1d;      // 기물 체력에 곱해 나눈 배율
        private double partHpSum;         // 가득 채울 때 기물 체력의 합
        private readonly object duelHpSource = new object();   // 싸우는 중 바뀐 기물 최대 체력의 출처

        public double Shield { get; private set; }   // 기물 보호막의 합
        public event Action OnShieldChanged;

        public event Action<PartBody> OnPartBroken;   // 기물 체력이 0이 됨

        #region 준비

        /// <summary>체력을 나눠 가질 기물 모음을 받아 만든다.</summary>
        /// <param name="lineup">기물 모음</param>
        public WagonHealth(PartLineup lineup)
        {
            this.lineup = lineup;
        }

        /// <summary>합을 맞출 마차 스탯과 차체 기본 체력을 정한다.</summary>
        /// <param name="stats">마차 스탯</param>
        /// <param name="chassisBase">차체 기본 체력</param>
        public void Init(StatContainer stats, double chassisBase)
        {
            this.stats = stats;
            this.chassisBase = chassisBase;
        }

        /// <summary>조립이 바뀌면 체력을 나눠 가질 기물을 바꾼다.</summary>
        /// <param name="bodies">놓인 기물들</param>
        public void SetParts(IReadOnlyList<PartBody> bodies)
        {
            foreach (PartBody body in lineup.All)
            {
                body.OnHpChanged -= HandlePartHealed;
                body.OnShieldChanged -= HandleShieldChanged;
            }
            lineup.Set(bodies);
            foreach (PartBody body in lineup.All)
            {
                body.OnHpChanged += HandlePartHealed;
                body.OnShieldChanged += HandleShieldChanged;
            }
        }

        /// <summary>최대 체력을 기물과 차체의 기본 체력 비율대로 나눠 가득 채운다.</summary>
        public void Refill()
        {
            stats.RemoveModifier(duelHpSource);
            partHpSum = SumPartHp();
            double maxHp = stats.GetValue(EStatType.MaxHp);
            double total = chassisBase + partHpSum;
            hpScale = total > 0d ? maxHp / total : 0d;
            chassisMax = chassisBase * hpScale;
            chassisHp = chassisMax;
            foreach (PartBody body in lineup.All) body.Repair(body.EffectAccount.MaxHp * hpScale, hpScale);
            stats.Increase(EStatType.Hp, maxHp);
        }

        /// <summary>싸우는 중 바뀐 기물 최대 체력을 몸과 마차 최대 체력에 반영한다.</summary>
        public void RefreshPartHp()
        {
            foreach (PartBody body in lineup.All) body.SetMaxHp(body.EffectAccount.MaxHp * hpScale);
            double gained = SumPartHp() - partHpSum;
            stats.RemoveModifier(duelHpSource);
            if (Math.Abs(gained) > 0.001d) stats.AddModifier(new StatModifier(EStatType.MaxHp, EStatModType.Flat, gained), duelHpSource);
            SyncHp();
        }

        /// <summary>기물 체력의 합을 구한다 (배율을 곱하기 전).</summary>
        /// <returns>합</returns>
        private double SumPartHp()
        {
            double sum = 0d;
            foreach (PartBody body in lineup.All) sum += body.EffectAccount.MaxHp;
            return sum;
        }

        #endregion

        #region 체력 깎기

        /// <summary>맞은 기물부터 깎는다. 철갑이면 넘친 피해가 상대 쪽 줄 기물 → 차체로 이어지고, 아니면 버려진다.</summary>
        /// <param name="struck">맞은 기물, 차체를 맞혔거나 이미 부서졌으면 앞줄부터 깎는다</param>
        /// <param name="amount">받을 피해</param>
        /// <param name="piercing">철갑인지</param>
        /// <param name="center">앞줄에서 가까운 기물을 고를 기준 자리</param>
        /// <returns>맞은 기물이 부서졌는지</returns>
        public bool Take(PartBody struck, double amount, bool piercing, Vector3 center)
        {
            bool isBroken = false;
            PartBody next = struck != null && struck.Hp > 0d ? struck : lineup.FindFront(center);
            while (amount > 0d && next != null)
            {
                double left = next.Absorb(amount, piercing);
                bool isFallen = ReportBroken(next);
                isBroken |= isFallen && next == struck;
                amount = isFallen && piercing ? left : 0d;
                next = lineup.FindFront(center);
            }
            chassisHp = Math.Max(0d, chassisHp - amount);
            SyncHp();
            return isBroken;
        }

        /// <summary>기물이 대가로 체력을 잃는다 (보호막을 거치지 않고 다른 기물로 넘치지 않는다).</summary>
        /// <param name="body">잃을 기물</param>
        /// <param name="amount">잃을 양</param>
        /// <returns>부서졌는지</returns>
        public bool Drain(PartBody body, double amount)
        {
            body.Absorb(amount, true);
            bool isBroken = ReportBroken(body);
            SyncHp();
            return isBroken;
        }

        /// <summary>차체와 남은 기물을 저마다 최대 체력 비율만큼 깎는다 (보호막과 무적을 거치지 않는다).</summary>
        /// <param name="ratio">잃을 최대 체력 비율</param>
        public void Wear(double ratio)
        {
            chassisHp = Math.Max(0d, chassisHp - chassisMax * ratio);
            foreach (PartBody body in lineup.All)
            {
                if (body.Hp <= 0d) continue;
                body.Absorb(body.MaxHp * ratio, true);
                ReportBroken(body);
            }
            SyncHp();
        }

        /// <summary>깎인 기물이 부서졌으면 알린다.</summary>
        /// <param name="body">방금 깎인 기물</param>
        /// <returns>부서졌는지</returns>
        public bool ReportBroken(PartBody body)
        {
            if (!body.Part.PartDuelState.IsBroken) return false;
            OnPartBroken?.Invoke(body);
            return true;
        }

        #endregion

        #region 체력 채우기

        /// <summary>남은 기물을 다친 것부터 차례로 회복한다 (흡혈).</summary>
        /// <param name="amount">회복할 양</param>
        /// <returns>실제로 회복한 양</returns>
        public double Heal(double amount)
        {
            double total = 0d;
            foreach (PartBody body in lineup.All)
            {
                if (amount <= 0d) break;
                if (body.Hp <= 0d || body.Hp >= body.MaxHp) continue;
                double before = body.Hp;
                body.Heal(Math.Min(amount, body.MaxHp - body.Hp));
                double healed = body.Hp - before;
                total += healed;
                amount -= healed;
            }
            return total;
        }

        /// <summary>차체를 먼저, 남으면 기물을 차례로 재생한다.</summary>
        /// <param name="amount">재생할 양</param>
        public void Regenerate(double amount)
        {
            if (amount <= 0d) return;
            if (HasChassis)
            {
                double healed = Math.Min(chassisMax - chassisHp, amount);
                chassisHp += healed;
                amount -= healed;
            }
            foreach (PartBody body in lineup.All) amount = body.Restore(amount);
            SyncHp();
        }

        /// <summary>부서진 기물을 되살린다.</summary>
        /// <param name="body">되살릴 기물</param>
        /// <param name="ratio">되살아날 체력 비율</param>
        public void Revive(PartBody body, double ratio)
        {
            body.Revive(ratio);
            SyncHp();
        }

        #endregion

        #region 마차 체력과 보호막 맞추기

        /// <summary>마차 체력 스탯을 남은 기물과 차체 체력의 합으로 맞춘다 (모두 부서지면 정확히 0).</summary>
        private void SyncHp()
        {
            double sum = chassisHp;
            foreach (PartBody body in lineup.All) sum += body.Hp;
            bool isAlive = HasChassis || lineup.HasStanding;
            double difference = isAlive ? sum - stats.GetValue(EStatType.Hp) : -stats.GetValue(EStatType.MaxHp);
            if (difference > 0d) stats.Increase(EStatType.Hp, difference);
            else if (difference < 0d) stats.Decrease(EStatType.Hp, -difference);
        }

        /// <summary>효과로 회복한 기물이 있으면 체력 합을 맞춘다.</summary>
        /// <param name="body">회복한 기물</param>
        private void HandlePartHealed(PartBody body)
        {
            SyncHp();
        }

        /// <summary>보호막 합을 다시 세고 알린다.</summary>
        /// <param name="body">보호막이 바뀐 기물</param>
        private void HandleShieldChanged(PartBody body)
        {
            Shield = 0d;
            foreach (PartBody item in lineup.All) Shield += item.Shield;
            OnShieldChanged?.Invoke();
        }

        #endregion
    }
}
