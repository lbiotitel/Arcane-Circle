using System;
using System.Collections.Generic;
using Stats;

namespace CastleSystem
{
    // 부대의 체력과 보호막: 살아 있는 병사들의 합을 세고, 회복·보호막·대가를 병사들에게 나눈다
    public class ArmyHealth
    {
        private const double SHIELD_LIMIT = 0.5d;   // 보호막이 쌓일 수 있는 최대 (시작 체력 비율)
        private const double MAX_PAY = 0.9d;        // 한 번에 대가로 낼 수 있는 최대 (병사마다 남은 체력 비율), 대가로는 쓰러지지 않는다

        private readonly List<Unit> units = new List<Unit>();   // 지금 싸우는 우리 병사
        private UnitArmy army;                                  // 체력을 셀 부대, 아직 없으면 null
        private bool isCharged;                                 // 돌격했는지, 그 전에는 시작 체력을 보인다
        private double pendingShield;                           // 돌격 전에 받은 보호막
        private double pendingPay;                              // 돌격 전에 낸 대가

        public double StartHp { get; private set; }   // 대결을 시작할 때 체력, %로 회복하거나 잃는 양의 기준
        public double Hp => isCharged ? Sum(unit => unit.Hp) : StartHp;
        public double Shield => isCharged ? Sum(unit => unit.Shield) : pendingShield;   // 병사들의 남은 보호막 합

        #region 준비

        /// <summary>체력을 셀 부대를 바꾼다.</summary>
        /// <param name="army">부대</param>
        public void SetArmy(UnitArmy army)
        {
            this.army = army;
        }

        /// <summary>대결 전으로 되돌리고 부대가 갖게 될 체력을 적는다.</summary>
        /// <param name="expectedHp">부대의 예상 체력 합</param>
        public void Refill(double expectedHp)
        {
            isCharged = false;
            pendingShield = 0d;
            pendingPay = 0d;
            StartHp = expectedHp;
        }

        /// <summary>돌격한 부대의 체력을 기준으로 삼고 미뤄 둔 대가와 보호막을 나눈다.</summary>
        public void Begin()
        {
            isCharged = true;
            StartHp = Sum(unit => unit.MaxHp);
            if (pendingPay > 0d) Pay(pendingPay);
            if (pendingShield > 0d) AddShield(pendingShield);
        }

        #endregion

        #region 깎고 채우기

        /// <summary>다친 병사들의 체력을 다친 만큼 나눠 채운다.</summary>
        /// <param name="amount">채울 양</param>
        /// <returns>실제로 찬 양</returns>
        public double Fill(double amount)
        {
            double missing = isCharged ? Sum(unit => unit.MaxHp - unit.Hp) : 0d;
            if (missing <= 0d || amount <= 0d) return 0d;
            double ratio = Math.Min(1d, amount / missing);
            double before = Hp;
            foreach (Unit unit in Collect()) unit.Heal((unit.MaxHp - unit.Hp) * ratio);
            return Hp - before;
        }

        /// <summary>대가로 병사들의 체력을 남은 만큼 나눠 깎는다, 돌격 전이면 미뤄 둔다.</summary>
        /// <param name="amount">잃을 양</param>
        /// <returns>실제로 잃은 양, 미뤘으면 그 양</returns>
        public double Pay(double amount)
        {
            if (!isCharged)
            {
                pendingPay += amount;
                return amount;
            }
            double hp = Hp;
            if (hp <= 0d || amount <= 0d) return 0d;
            double ratio = Math.Min(MAX_PAY, amount / hp);
            foreach (Unit unit in Collect()) unit.Pay(unit.Hp * ratio);
            return hp - Hp;
        }

        #endregion

        #region 보호막

        /// <summary>한도 안에서 보호막을 병사들에게 최대 체력만큼 나눠 준다, 돌격 전이면 미뤄 둔다.</summary>
        /// <param name="amount">줄 양</param>
        /// <returns>실제로 준 양</returns>
        public double AddShield(double amount)
        {
            double added = Math.Min(amount, StartHp * SHIELD_LIMIT - (isCharged ? Shield : pendingShield));
            if (added <= 0d) return 0d;
            if (!isCharged)
            {
                pendingShield += added;
                return added;
            }
            double total = Sum(unit => unit.MaxHp);
            if (total <= 0d) return 0d;
            foreach (Unit unit in Collect()) unit.AddShield(unit.Shield + added * unit.MaxHp / total);
            return added;
        }

        /// <summary>보호막을 병사들에게서 가진 만큼 나눠 뺀다.</summary>
        /// <param name="amount">뺄 양</param>
        /// <returns>실제로 뺀 양</returns>
        public double TakeShield(double amount)
        {
            double total = isCharged ? Shield : 0d;
            double taken = Math.Min(total, Math.Max(0d, amount));
            if (taken <= 0d) return 0d;
            foreach (Unit unit in Collect()) unit.LoseShield(unit.Shield * taken / total);
            return taken;
        }

        #endregion

        #region 병사 세기

        /// <summary>지금 싸우는 우리 병사를 모은다.</summary>
        /// <returns>병사들 (다시 부르면 바뀐다)</returns>
        private List<Unit> Collect()
        {
            units.Clear();
            if (army == null) return units;
            foreach (Unit unit in army.Alive) if (unit != null && !unit.IsDead) units.Add(unit);
            return units;
        }

        /// <summary>싸우는 우리 병사의 값을 더한다.</summary>
        /// <param name="read">병사에게서 읽을 값</param>
        /// <returns>합</returns>
        private double Sum(Func<Unit, double> read)
        {
            double sum = 0d;
            if (army == null) return sum;
            foreach (Unit unit in army.Alive) if (unit != null && !unit.IsDead) sum += read(unit);
            return sum;
        }

        #endregion
    }
}
