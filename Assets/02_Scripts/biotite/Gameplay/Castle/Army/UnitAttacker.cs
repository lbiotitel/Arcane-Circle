using System.Collections.Generic;
using Combat;
using Stats;

namespace CastleSystem
{
    // 병사의 공격: 패시브와 스탯으로 한 번의 공격을 만들어 때리고, 막사의 사건으로 알린다
    public class UnitAttacker
    {
        private readonly Unit self;
        private readonly DuelEventQueue duelEventQueue;   // 공격한 것을 알릴 사건 줄
        private readonly EDuelSide side;      // 싸우는 진영

        private readonly AttackDraft attackDraft = new AttackDraft();   // 이번 공격, 때릴 때마다 다시 적는다
        private const int MAX_STRIKES = 3;         // 쌓아 둘 수 있는 추가 공격 수
        private readonly Queue<double> strikes = new Queue<double>();   // 능력으로 더 때릴 공격의 피해 배율
        private int attacks;                       // 공격한 횟수
        private bool isClashed;                    // 상대 병사와 처음 부딪혔는지
        public bool IsSpent { get; private set; }  // 마지막 공격을 했는지, 공격이 닿으면 쓰러진다

        /// <summary>때릴 병사와 사건을 넣을 줄을 받아 만든다.</summary>
        /// <param name="self">때릴 병사</param>
        /// <param name="duelEventQueue">대결의 사건 줄</param>
        /// <param name="side">싸우는 진영</param>
        public UnitAttacker(Unit self, DuelEventQueue duelEventQueue, EDuelSide side)
        {
            this.self = self;
            this.duelEventQueue = duelEventQueue;
            this.side = side;
        }

        /// <summary>상대 병사와 처음 맞붙으면 한 번만 알린다.</summary>
        /// <param name="rival">맞붙은 병사</param>
        public void Clash(IStatusTarget rival)
        {
            if (isClashed) return;
            isClashed = true;
            if (!self.IsTurned) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Clashed, side, self.Part, rival.Position, rival, unit: self));
        }

        /// <summary>평타가 준비됐으면 대상을 때리고, 마지막 공격이면 표시한다.</summary>
        /// <param name="target">때릴 대상</param>
        /// <param name="hasSurvived">쓰러질 피해를 버틴 적이 있는지</param>
        /// <returns>때렸는지</returns>
        public bool TryAttack(ITargetable target, bool hasSurvived)
        {
            attackDraft.Reset(target, self.Position, self.Stats, self.Hp, self.MaxHp, attacks + 1);
            attackDraft.HasSurvived = hasSurvived;
            self.EffectAccount.ModifyAttack(attackDraft);
            double critChance = attackDraft.Get(EStatType.CritChance, self.Stats.GetValue(EStatType.CritChance));
            if (strikes.Count > 0)
            {
                self.Caster.FireExtra(target, GetMultiplier() * strikes.Dequeue(), critChance);
                return true;
            }
            if (!self.Caster.TryBasicAttack(target.Position, target, GetMultiplier(), critChance)) return false;
            attacks++;
            UnitData squadUnit = self.EffectAccount.UnitData;
            bool isCounted = squadUnit == null || self.Data == squadUnit;   // 막사는 자기 병사가 한 공격만 센다
            if (!self.IsTurned && isCounted) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Fired, side, self.Part, target.Position, unit: self));
            IsSpent = attackDraft.IsLast;
            return true;
        }

        /// <summary>간격을 기다리지 않고 때릴 공격을 하나 더 쌓는다.</summary>
        /// <param name="multiplier">그 공격의 피해 배율</param>
        public void AddStrike(double multiplier)
        {
            if (strikes.Count < MAX_STRIKES) strikes.Enqueue(multiplier);
        }

        /// <summary>이번 공격과 병사·막사의 스탯, 불타는 정도로 피해 배율을 구하고 성벽이면 성벽 피해를 곱한다.</summary>
        /// <returns>피해 배율</returns>
        private double GetMultiplier()
        {
            double owner = self.OwnerBody != null ? self.OwnerBody.Stats.GetValue(EStatType.DamageDealt) : 1d;
            double rage = self.Army != null ? self.Army.Rage : 1d;
            double wall = attackDraft.Target is WallSpot ? self.Stats.GetValue(EStatType.WallDamage) : 1d;
            return attackDraft.Get(EStatType.Damage, 1d) * self.Stats.GetValue(EStatType.DamageDealt) * owner * rage * wall;
        }
    }
}
