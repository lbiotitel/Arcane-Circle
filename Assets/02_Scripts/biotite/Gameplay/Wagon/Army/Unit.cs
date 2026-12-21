using Items;
using System;
using System.Collections.Generic;
using Combat;
using Skills;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 막사가 부른 작은 병사, 정해진 시간 동안 고른 대상에게 다가가 때린다 (이동은 UnitMover, 대상은 UnitTargeting, 공격은 UnitAttacker가 맡고, UnitVisual이 이 병사를 보고 그린다)
    public class Unit : Entity, IPartAttacker, IStatusTarget
    {
        [SerializeField] private Transform hand;   // 공격 이펙트가 나오는 몸 앞
        public override Transform CastPoint => hand;

        public PlacedPart Part { get; private set; }           // 내보낸 기물
        public BarracksPieceData Piece { get; private set; }   // 병사의 모습·공격을 가진 막사 기물
        public PartBody OwnerBody { get; set; }              // 내보낸 기물의 몸 (약화·공포가 병사 피해에도 걸린다)
        public bool IsMain { get; private set; }               // 막사가 부대로 내보낸 병사인지

        public StatContainer BonusStats { get; private set; }  // 내보낸 막사가 주는 보너스, 없으면 null (바뀌면 다시 가져온다)
        public StatusHolder Status { get; } = new StatusHolder();
        public PartBoosts Boosts { get; } = new PartBoosts();   // 능력으로 이 병사만 받은 강화
        private readonly object statSource = new object();
        private float ActionSpeed => (float)Stats.GetValue(EStatType.ActionSpeed);   // 상태이상에 걸려 느려지는 배율
        protected override double DamageTakenRate => Stats.GetValue(EStatType.DamageTaken);
        public double HpScale => 1d;   // 병사 체력은 시트 값 그대로 쓴다

        private UnitMover mover;
        public bool IsAirborne => mover.IsAirborne;    // 떠 있는 공중군인지 (끌어내려진 동안은 지상군)
        private float MoveSpeed => (float)Stats.GetValue(EStatType.MoveSpeed);   // 걷거나 날아가는 속도 (m/초)
        public bool Walks => mover.Walks;              // 땅을 걷는 병사인지
        public bool IsWalking { get; private set; }    // 땅을 걸어 다가가는 중인지
        public Vector3 Facing => mover.Facing;         // 바라볼 방향

        private UnitTargeting targeting;
        private float Range => (float)Stats.GetValue(EStatType.AttackRange);   // 병사와 싸울 때 닿는 거리 (m)
        private UnitAttacker attacker;
        public event Action OnAttacked;   // 평타를 때림

        private float lifeLeft;
        public bool Expired => lifeLeft <= 0f || IsDead;

        public const double ELITE_STRENGTH = 2d;   // 정예가 되면 곱할 배율
        private bool elite;
        public double Strength { get; private set; } = 1d;   // 공격력·체력 배율
        public event Action OnPromoted;              // 정예가 됨
        public event Action<Unit> OnBoosted;         // 정예가 되거나 강화가 끝나 스탯을 다시 걸어야 함

        private readonly Hit hit = new Hit();   // 이번 피해, 맞을 때마다 다시 적는다
        private bool standUsed;         // 쓰러질 피해를 이미 버텼는지
        private bool ignoringDefense;   // 상태이상·자폭 피해라 회피·버티기를 건너뛰는지
        public event Action OnFell;     // 쓰러져 싸움을 멈춤

        /// <summary>내보낸 마차의 편이 되고, 막사 기물의 평타·공격 거리·싸우는 시간으로 스탯과 시전기를 만든다.</summary>
        /// <param name="owner">내보낸 마차</param>
        /// <param name="ownerSide">싸우는 진영</param>
        /// <param name="part">내보낸 기물</param>
        /// <param name="piece">병사 정보를 가진 막사 기물</param>
        /// <param name="bonuses">막사가 주는 보너스, 없으면 null</param>
        /// <param name="targets">노릴 상대 전투원 목록</param>
        /// <param name="isMain">막사가 부대로 내보낸 병사인지</param>
        /// <param name="strength">공격력·체력 배율</param>
        /// <param name="duelEvents">대결의 사건 줄</param>
        public void Init(Entity owner, EDuelSide ownerSide, PlacedPart part, BarracksPieceData piece, StatContainer bonuses, IReadOnlyList<Entity> targets, bool isMain, double strength, DuelEvents duelEvents)
        {
            gameObject.layer = owner.gameObject.layer;
            TargetMask = owner.TargetMask;
            Part = part;
            Piece = piece;
            BonusStats = bonuses;
            targeting = new UnitTargeting(this, targets);
            attacker = new UnitAttacker(this, duelEvents, ownerSide);
            IsMain = isMain;
            Strength = strength;
            lifeLeft = piece.UnitLifetime;
            InitStats(piece.UnitStats);
            _ = new StatusStatApplier(Status, Stats);
            Caster.SetBasicAttack(piece.UnitAttack);
            Caster.BuildIfDirty();
        }

        /// <summary>체력을 가득 채운다.</summary>
        public void Refill()
        {
            Stats.Increase(EStatType.Hp, MaxHp);
        }

        /// <summary>지상이나 공중 이동을 넣는다 (만든 바로 다음에 부른다).</summary>
        /// <param name="unitMover">이 병사의 이동</param>
        public void SetMover(UnitMover unitMover)
        {
            mover = unitMover;
        }

        /// <summary>막사·마차가 주는 스탯을 다시 건다.</summary>
        /// <param name="bonuses">걸 스탯 (막사 자기 스탯·이웃 보너스·마차 성장분)</param>
        public void Configure(IReadOnlyList<StatModifier> bonuses)
        {
            double hp = Hp;
            Stats.RemoveModifier(statSource);
            AddBonuses(Stats, bonuses, statSource);
            Stats.Decrease(EStatType.Hp, System.Math.Max(0d, Hp - hp));   // 스탯을 다시 거는 동안 저절로 찬 체력을 되돌린다
        }

        /// <summary>나가기 전 병사의 스탯을 미리 계산한다 (툴팁용).</summary>
        /// <param name="piece">병사 스탯을 가진 막사 기물</param>
        /// <param name="bonuses">걸 스탯</param>
        /// <returns>병사가 나가면 가질 스탯</returns>
        public static StatContainer PreviewStats(BarracksPieceData piece, IReadOnlyList<StatModifier> bonuses)
        {
            StatContainer preview = DefaultStats.CreateContainer(piece.UnitStats);
            AddBonuses(preview, bonuses, preview);
            return preview;
        }

        /// <summary>막사가 주는 스탯을 더한다.</summary>
        /// <param name="target">걸 스탯</param>
        /// <param name="bonuses">더할 스탯</param>
        /// <param name="source">수정자 출처</param>
        private static void AddBonuses(StatContainer target, IReadOnlyList<StatModifier> bonuses, object source)
        {
            foreach (StatModifier stat in bonuses) target.AddModifier(stat, source);
        }

        /// <summary>자기 상태를 돌린 뒤, 마지막 공격을 했거나 밀리거나 멈추거나 나오는 중이 아니면 대상을 골라 다가가 때린다.</summary>
        private void Update()
        {
            TickSelf();
            mover.TickHeight(Time.deltaTime);
            if (attacker.IsSpent)
            {
                if (!Caster.HasPendingHit) Explode();
                return;
            }
            if (Expired || mover.TickKnockback(Time.deltaTime) || Status.HasFlag(EStatusFlag.StopsAction)) return;
            float step = MoveSpeed * ActionSpeed * Time.deltaTime;
            if (!mover.Emerge(step))
            {
                SetWalking(true);
                return;
            }
            ITargetable target = targeting.Choose();
            if (target == null) Stop();
            else if (Approach(target, step) && attacker.TryAttack(target, standUsed)) OnAttacked?.Invoke();
        }

        /// <summary>공격 대기·상태이상·회복·강화·남은 시간을 돌린다.</summary>
        private void TickSelf()
        {
            float frenzy = 1f + (float)(Stats.GetValue(EStatType.Frenzy) * (1d - Hp / System.Math.Max(1d, MaxHp)));
            Caster.Tick(Time.deltaTime, ActionSpeed * frenzy);
            TickStatus();
            double regen = Stats.GetValue(EStatType.RegenRate);
            if (regen > 0d) Heal(MaxHp * regen * Time.deltaTime);
            if (Boosts.Tick(Time.deltaTime)) OnBoosted?.Invoke(this);
            lifeLeft -= Time.deltaTime;
        }

        /// <summary>대상이 없어 제자리에 멈춘다.</summary>
        private void Stop()
        {
            mover.Stop();
            SetWalking(false);
        }

        /// <summary>대상에게 다가간다.</summary>
        /// <param name="target">때릴 대상</param>
        /// <param name="step">이번 프레임에 움직일 거리 (m)</param>
        /// <returns>다 다가가 때릴 수 있는지</returns>
        private bool Approach(ITargetable target, float step)
        {
            bool inReach = mover.MoveTo(target, Range, step);
            SetWalking(mover.IsMoving);
            return inReach;
        }

        /// <summary>땅을 걷는 병사면 걷는 중인지 적어 둔다.</summary>
        /// <param name="isWalking">걷는 중인지</param>
        private void SetWalking(bool isWalking)
        {
            IsWalking = mover.Walks && isWalking;
        }

        /// <summary>자폭한 병사가 스스로 쓰러진다.</summary>
        private void Explode()
        {
            ignoringDefense = true;
            TakeDamage(new DamageContext(MaxHp * 100d, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, null, true));
            ignoringDefense = false;
        }

        /// <summary>준 피해만큼 규칙이 있으면 자기 체력을 회복한다.</summary>
        /// <param name="amount">준 피해</param>
        public void Leech(double amount)
        {
            double ratio = Stats.GetValue(EStatType.Leech);
            if (ratio > 0d) Heal(amount * ratio);
        }

        /// <summary>살아 있으면 최대 체력까지 회복한다.</summary>
        /// <param name="amount">회복할 양</param>
        public void Heal(double amount)
        {
            if (!IsDead) Stats.Increase(EStatType.Hp, System.Math.Min(MaxHp - Hp, amount));
        }

        /// <summary>정해진 시간 동안 땅으로 끌어내려 지상군으로 다룬다 (끝나면 다시 떠오른다).</summary>
        /// <param name="seconds">끌어내릴 시간 (초)</param>
        public void PullDown(float seconds)
        {
            mover.PullDown(seconds);
        }

        /// <summary>그 병사하고만 싸우게 한다.</summary>
        /// <param name="rival">결투 상대</param>
        public void Challenge(Unit rival)
        {
            targeting.Challenge(rival);
        }

        /// <summary>정예가 되어 커지고 공격력·체력이 오르며 체력을 가득 채운다 (한 번만).</summary>
        public void Promote()
        {
            if (elite) return;
            elite = true;
            Strength *= ELITE_STRENGTH;
            OnPromoted?.Invoke();
            OnBoosted?.Invoke(this);
            Refill();
        }

        /// <summary>나온 직후 보호·회피·버티기를 따진 뒤 보호막부터 깎고 남은 피해만 체력에서 뺀다.</summary>
        /// <param name="amount">받은 피해</param>
        protected override void ApplyDamage(double amount)
        {
            double shield = Stats.GetValue(EStatType.Shield);
            if (!ignoringDefense && amount > 0d)
            {
                if (Status.HasFlag(EStatusFlag.Invincible)) return;
                if (Random.value < Stats.GetValue(EStatType.Evasion)) return;
                hit.Begin(this);
                Part.Rules.ModifyHit(hit);
                if (!standUsed && hit.Survives && amount - shield >= Hp)
                {
                    standUsed = true;
                    amount = shield + System.Math.Max(0d, Hp - 1d);
                }
            }
            double blocked = System.Math.Min(shield, amount);
            Stats.Decrease(EStatType.Shield, blocked);
            base.ApplyDamage(amount - blocked);
        }

        /// <summary>걸린 상태이상의 시간을 재고 도트 피해를 받는다.</summary>
        private void TickStatus()
        {
            ignoringDefense = true;
            foreach (StatusInstance dot in Status.Tick(Time.deltaTime))
            {
                double amount = dot.TakePending() * dot.Data.TakenRate(Stats);
                if (amount > 0d) TakeDamage(new DamageContext(amount, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, dot.Source, true, dot.Data.DamageKind));
            }
            ignoringDefense = false;
        }

        /// <summary>넉백이 터졌으면 상대 요새 반대쪽으로 밀려난다.</summary>
        /// <param name="result">받은 피해</param>
        protected override void PlayHitFeedback(DamageResult result)
        {
            if (result.IsKnockback) mover.Knockback(GetKnockbackDirection(), (float)Stats.GetValue(EStatType.KnockbackResist));
        }

        /// <summary>넉백 방향을 정한다: 상대 요새 반대쪽으로 X축으로만 밀린다 (Z는 고정).</summary>
        /// <returns>(±1, 0, 0)</returns>
        public Vector3 GetKnockbackDirection()
        {
            Entity fort = targeting.FindFort();
            float side = fort != null ? transform.position.x - fort.Position.x : -transform.forward.x;
            if (Mathf.Abs(side) < 0.01f) side = -transform.forward.x;
            return new Vector3(Mathf.Sign(side), 0f, 0f);
        }

        /// <summary>싸움을 멈추고 쓰러진 것을 알린다 (연출이 끝나면 사라진다).</summary>
        public void Fall()
        {
            enabled = false;
            OnFell?.Invoke();
        }
    }
}
