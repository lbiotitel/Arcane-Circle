using System.Collections.Generic;
using Combat;
using Stats;

namespace CastleSystem
{
    // 병사의 공격: 패시브와 스탯으로 한 번의 공격을 만들어 때리고, 막사의 사건으로 알린다
    public class UnitAttacker
    {
        private readonly Unit self;
        private readonly TriggerEventQueue triggerEventQueue;   // 공격한 것을 알릴 사건 줄
        private readonly EDuelSide side;      // 싸우는 진영

        private readonly AttackDraft attackDraft = new AttackDraft();   // 이번 공격, 때릴 때마다 다시 적는다
        private const int MAX_STRIKES = 3;         // 쌓아 둘 수 있는 추가 공격 수
        private readonly Queue<double> strikes = new Queue<double>();   // 능력으로 더 때릴 공격의 피해 배율
        private int attacks;                       // 공격한 횟수
        private bool isClashed;                    // 상대 병사와 처음 부딪혔는지
        public bool IsSpent { get; private set; }  // 자폭했는지, 자폭하면 쓰러진다

        /// <summary>때릴 병사와 사건을 넣을 줄을 받아 만든다.</summary>
        /// <param name="self">때릴 병사</param>
        /// <param name="triggerEventQueue">대결의 사건 줄</param>
        /// <param name="side">싸우는 진영</param>
        public UnitAttacker(Unit self, TriggerEventQueue triggerEventQueue, EDuelSide side)
        {
            this.self = self;
            this.triggerEventQueue = triggerEventQueue;
            this.side = side;
        }

        /// <summary>상대 병사와 처음 맞붙으면 한 번만 알린다.</summary>
        /// <param name="rival">맞붙은 병사</param>
        public void Clash(IStatusTarget rival)
        {
            if (isClashed) return;
            isClashed = true;
            if (!self.IsTurned) triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Clashed, side, self.Part, rival.Position, rival, unit: self));
        }

        /// <summary>자폭하는 병사면 바로 자폭하고, 아니면 평타가 준비됐을 때 대상을 때린다.</summary>
        /// <param name="target">때릴 대상</param>
        /// <param name="hasSurvived">쓰러질 피해를 버틴 적이 있는지</param>
        /// <returns>때렸는지</returns>
        public bool TryAttack(ITargetable target, bool hasSurvived)
        {
            attackDraft.Reset(target, self.Position, self.Stats, self.Hp, self.MaxHp, attacks + 1);
            attackDraft.HasSurvived = hasSurvived;
            self.EffectAccount.ModifyAttack(attackDraft);
            bool isOwn = !self.IsTurned && (self.EffectAccount.UnitData == null || self.Data == self.EffectAccount.UnitData);   // 막사는 자기 병사가 한 공격만 센다
            if (isOwn && self.Data != null && self.Data.IsSelfDestruct)
            {
                SelfDestruct(target);
                return true;
            }
            double critChance = attackDraft.Get(EStatType.CritChance, self.Stats.GetValue(EStatType.CritChance));
            if (strikes.Count > 0)
            {
                self.Caster.FireExtra(target, GetMultiplier() * strikes.Dequeue(), critChance);
                return true;
            }
            if (!self.Caster.TryBasicAttack(target.Position, target, GetMultiplier(), critChance)) return false;
            attacks++;
            if (isOwn) triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Fired, side, self.Part, target.Position, unit: self));
            return true;
        }

        /// <summary>공격과 자폭을 알리고 쓰러질 차례로 적는다 (폭발은 자폭에 반응하는 스킬이 낸다).</summary>
        /// <param name="target">부딪힌 대상</param>
        private void SelfDestruct(ITargetable target)
        {
            IsSpent = true;
            triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Fired, side, self.Part, target.Position, unit: self));
            triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.SelfDestructed, side, self.Part, self.Position, amount: GetPower(), unit: self));
        }

        /// <summary>간격을 기다리지 않고 때릴 공격을 하나 더 쌓는다.</summary>
        /// <param name="multiplier">그 공격의 피해 배율</param>
        public void AddStrike(double multiplier)
        {
            if (strikes.Count < MAX_STRIKES) strikes.Enqueue(multiplier);
        }

        /// <summary>대상이 성벽이면 성벽 피해까지 곱한 피해 배율을 구한다.</summary>
        /// <returns>피해 배율</returns>
        private double GetMultiplier()
        {
            return GetPower() * (attackDraft.Target is WallSpot ? self.Stats.GetValue(EStatType.WallDamage) : 1d);
        }

        /// <summary>이번 공격과 병사·막사의 스탯, 대결이 길어져 커진 배율로 피해 배율을 구한다.</summary>
        /// <returns>피해 배율</returns>
        private double GetPower()
        {
            double owner = self.OwnerBody != null ? self.OwnerBody.Stats.GetValue(EStatType.DamageDealt) : 1d;
            double rage = self.Army != null ? self.Army.Rage : 1d;
            return attackDraft.Get(EStatType.Damage, 1d) * self.Stats.GetValue(EStatType.DamageDealt) * owner * rage;
        }
    }
}
