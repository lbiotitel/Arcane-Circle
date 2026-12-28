using Combat;
using Stats;

namespace WagonSystem
{
    // 병사의 공격: 패시브와 스탯으로 한 번의 공격을 만들어 때리고, 막사의 사건으로 알린다
    public class UnitAttacker
    {
        private readonly Unit self;
        private readonly DuelEventQueue duelEventQueue;   // 공격한 것을 알릴 사건 줄
        private readonly EDuelSide side;      // 싸우는 진영

        private readonly AttackDraft attackDraft = new AttackDraft();   // 이번 공격, 때릴 때마다 다시 적는다
        private int attacks;                       // 공격한 횟수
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
            if (!self.Caster.TryBasicAttack(target.Position, target, GetMultiplier(), critChance)) return false;
            attacks++;
            if (!self.IsTurned && self.Piece == self.EffectAccount.UnitPiece) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Fired, side, self.Part, target.Position, unit: self));   // 막사가 자기 병사로 한 공격만 센다
            IsSpent = attackDraft.IsLast;
            return true;
        }

        /// <summary>이번 공격과 병사·막사의 스탯으로 피해 배율을 구한다.</summary>
        /// <returns>피해 배율</returns>
        private double GetMultiplier()
        {
            double owner = self.OwnerBody != null ? self.OwnerBody.Stats.GetValue(EStatType.DamageDealt) : 1d;
            return attackDraft.Get(EStatType.Damage, 1d) * self.Stats.GetValue(EStatType.DamageDealt) * owner;
        }
    }
}
