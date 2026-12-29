using System;
using System.Collections.Generic;
using Combat;
using Skills;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 막사나 능력이 내보낸 병사, 줄을 섰다가 돌격해 쓰러질 때까지 고른 대상에게 다가가 때린다 (이동은 UnitMover, 대상은 UnitTargeting, 공격은 UnitAttacker가 맡고, UnitVisual이 이 병사를 보고 그린다)
    public class Unit : Entity, IPartAttacker, IStatusTarget
    {
        [SerializeField] private Transform hand;   // 공격 이펙트가 나오는 몸 앞
        public override Transform CastPoint => hand;

        public PlacedPart Part { get; private set; }           // 내보낸 기물
        private EffectBank effectBank;                         // 내보낸 기물의 효과를 꺼낼 은행
        public EffectAccount EffectAccount => effectBank.Of(Part);   // 내보낸 기물의 효과 통장
        public BarracksPieceData Piece { get; private set; }   // 병사의 모습·공격을 가진 막사 기물
        public PartBody OwnerBody { get; set; }              // 내보낸 기물의 몸 (약화·공포가 병사 피해에도 걸린다)
        public bool IsMain { get; private set; }               // 막사가 부대로 내보낸 병사인지
        public int Order { get; set; }                         // 부대에서 몇 번째로 섰는지 (0부터)
        public IStatusTarget Striker => this;                  // 가시·반사는 병사 자신이 받는다

        public StatContainer BonusStats { get; private set; }  // 내보낸 막사가 주는 보너스, 없으면 null (바뀌면 다시 가져온다)
        public StatusHolder Status { get; } = new StatusHolder();
        private StatusStatApplier statusStats;                  // 상태이상을 스탯에 거는 연결
        public StatBoosts Boosts { get; } = new StatBoosts();   // 능력으로 이 병사만 받은 강화
        private readonly object statSource = new object();
        private float ActionSpeed => (float)(Stats.GetValue(EStatType.ActionSpeed) * (OwnerBody != null ? OwnerBody.Speed : 1d));   // 움직이고 때리는 속도 배율 (상태이상 × 막사 속도)
        private bool isShot;                                    // 지금 맞는 것이 원거리 공격인지
        protected override double DamageTakenRate => Stats.GetValue(EStatType.DamageTaken) * (castle != null ? castle.DamageScale : 1d) * (isShot ? Stats.GetValue(EStatType.RangedTaken) : 1d);

        private UnitMover mover;
        public override bool IsAirborne => mover.IsAirborne;    // 떠 있는 공중군인지 (끌어내려진 동안은 지상군)
        public override bool IsLow => mover.IsLow;              // 대지 공격이 닿는 높이인지
        private float MoveSpeed => (float)Stats.GetValue(EStatType.MoveSpeed);   // 걷거나 날아가는 속도 (m/초)
        public bool IsWalker => mover.IsWalker;              // 땅을 걷는 병사인지
        public bool IsWalking { get; private set; }    // 땅을 걸어 다가가는 중인지
        public Vector3 Facing => mover.Facing;         // 바라볼 방향
        public bool IsLinedUp => !mover.IsHolding || mover.IsInLine;   // 줄 자리에 섰는지 (줄 서지 않는 병사면 항상 참)

        private const float GIANT_SIZE = 1.6f;           // 이 크기 배율부터 거대 병사로 다룬다
        public float Size { get; private set; } = 1f;  // 크기 배율
        public bool IsGiant => Size >= GIANT_SIZE;     // 밀리지 않고 여럿에게 맞아도 흔들리지 않는 병사인지

        private UnitTargeting targeting;
        public EAttackLayer AttackLayer => Piece != null ? Piece.AttackLayer : EAttackLayer.Both;   // 때릴 수 있는 층
        public const float MELEE_RANGE = 3f;                   // 사거리가 이만큼까지면 근접 병사다 (m)
        public float Range => (float)Stats.GetValue(EStatType.AttackRange);   // 공격이 닿는 거리 (m)
        public bool IsRanged => Range > MELEE_RANGE;           // 멀리서 때리는 병사인지
        public ITargetable Target { get; private set; }   // 지금 때리러 가는 대상
        private UnitAttacker attacker;
        public event Action OnAttacked;   // 평타를 때림
        public bool IsAttacking { get; set; }   // 공격 동작이 아직 안 끝났는지, 끝날 때까지 걷지 않는다 (UnitVisual이 적는다)

        private EDuelSide side;                      // 내보낸 성의 진영
        public bool IsTurned { get; private set; }    // 매혹되어 상대편으로 싸우는 중인지
        public bool IsEnemy => (side == EDuelSide.Enemy) != IsTurned;   // 지금 적 편으로 싸우는지
        public event Action<Unit> OnSideChanged;     // 상대편이 되거나 돌아옴

        private double baseStrength = 1d;            // 나올 때 공격력·체력 배율
        public double Strength { get; private set; } = 1d;   // 공격력·체력 배율
        public event Action<float> OnGrown;          // 몸이 커지거나 작아짐 (곱할 크기)
        public event Action<Unit> OnBoosted;         // 변신하거나 강화가 붙거나 끝나 스탯을 다시 걸어야 함

        private Castle castle;                                 // 방어 효과를 나눠 주는 우리 성
        public event Action<Unit> OnEvaded;                    // 공격을 피함
        public double Shield => Stats.GetValue(EStatType.Shield);   // 남은 보호막
        private bool isPierced;                                // 지금 맞는 것이 보호막을 무시하는지
        private readonly HealDraft healDraft = new HealDraft();   // 이번 회복, 회복할 때마다 다시 적는다
        private readonly HitDraft hitDraft = new HitDraft();   // 이번 피해, 맞을 때마다 다시 적는다
        private bool isHit;               // 한 번이라도 맞았는지
        private bool isStandUsed;         // 쓰러질 피해를 이미 버텼는지
        private bool isGuardUsed;         // 옆 병사의 피해를 이미 대신 받았는지
        public bool CanGuard => !isGuardUsed && Stats.GetValue(EStatType.Guard) > 0d;   // 옆 병사가 쓰러질 피해를 대신 받을 수 있는지
        public Func<Unit, Unit> FindGuard { get; set; }   // 이 병사를 대신해 맞아 줄 옆 병사를 찾는 방법
        private const double HALF_HP = 0.5d;
        private bool isHalved;            // 체력이 절반 아래로 내려간 적이 있는지
        public event Action<Unit> OnHalved;     // 체력이 처음으로 절반 아래가 됨

        public bool IsRevived { get; set; }                  // 되살아난 병사인지, 다시 되살아나지 않는다
        private float lifeLeft = float.PositiveInfinity;     // 저절로 쓰러질 때까지 (초)
        private Action onLanded;                             // 던져진 뒤 내려앉으면 할 일

        public event Action OnFell;     // 쓰러져 싸움을 멈춤

        #region 준비와 정리

        /// <summary>내보낸 성의 편이 되고, 막사 기물의 평타·공격 거리로 스탯과 시전기를 만든다.</summary>
        /// <param name="owner">내보낸 성</param>
        /// <param name="ownerSide">싸우는 진영</param>
        /// <param name="part">내보낸 기물</param>
        /// <param name="piece">병사 정보를 가진 막사 기물</param>
        /// <param name="bonuses">막사가 주는 보너스, 없으면 null</param>
        /// <param name="rivals">노릴 상대 진영</param>
        /// <param name="isMain">막사가 부대로 내보낸 병사인지</param>
        /// <param name="size">크기 배율</param>
        /// <param name="strength">공격력·체력 배율</param>
        /// <param name="effectBank">효과 은행</param>
        /// <param name="duelEventQueue">대결의 사건 줄</param>
        public void Init(Castle owner, EDuelSide ownerSide, PlacedPart part, BarracksPieceData piece, StatContainer bonuses, RivalField rivals, bool isMain, float size, double strength, EffectBank effectBank, DuelEventQueue duelEventQueue)
        {
            castle = owner;
            gameObject.layer = owner.gameObject.layer;
            TargetMask = owner.TargetMask;
            side = ownerSide;
            Part = part;
            this.effectBank = effectBank;
            Piece = piece;
            BonusStats = bonuses;
            targeting = new UnitTargeting(this, rivals);
            attacker = new UnitAttacker(this, duelEventQueue, ownerSide);
            IsMain = isMain;
            Size = size;
            Strength = strength;
            baseStrength = strength;
            InitStats(piece.UnitStats);
            statusStats = new StatusStatApplier(Status, Stats);
            Boosts.OnChanged += HandleBoostsChanged;
            Status.OnChanged += HandleStatusChanged;
            Caster.SetBasicAttack(piece.UnitAttack);
            Caster.BuildIfDirty();
        }

        /// <summary>체력을 가득 채운다.</summary>
        public void Refill()
        {
            Stats.Increase(EStatType.Hp, MaxHp);
        }

        /// <summary>때릴 수 있는 층의 적에게만 피해를 준다 (범위에 함께 든 적도 거른다).</summary>
        /// <param name="hit">공격이 닿은 적</param>
        /// <returns>피해를 주는지</returns>
        public override bool CanHit(IDamageable hit)
        {
            return hit is not ITargetable target || AttackLayer.CanReach(target);
        }

        /// <summary>지상이나 공중 이동을 넣는다 (만든 바로 다음에 부른다).</summary>
        /// <param name="unitMover">이 병사의 이동</param>
        public void SetMover(UnitMover unitMover)
        {
            mover = unitMover;
        }

        /// <summary>강화와 상태이상 연결을 풀고 시전기와 스탯을 정리한다.</summary>
        protected override void OnDestroy()
        {
            Boosts.OnChanged -= HandleBoostsChanged;
            Status.OnChanged -= HandleStatusChanged;
            statusStats?.Dispose();
            base.OnDestroy();
        }

        #endregion

        #region 스탯과 강화

        /// <summary>막사·성이 주는 스탯을 다시 건다.</summary>
        /// <param name="bonuses">걸 스탯 (막사 자기 스탯·이웃 보너스·성 성장분)</param>
        public void Configure(IReadOnlyList<StatModifier> bonuses)
        {
            double hp = Hp;
            Stats.RemoveModifier(statSource);
            AddBonuses(Stats, bonuses, statSource);
            Stats.Decrease(EStatType.Hp, Math.Max(0d, Hp - hp));   // 스탯을 다시 거는 동안 저절로 찬 체력을 되돌린다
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

        /// <summary>강화가 붙거나 끝나면 스탯을 다시 걸게 알린다.</summary>
        private void HandleBoostsChanged()
        {
            OnBoosted?.Invoke(this);
        }

        /// <summary>체력 비율은 그대로 두고 공격력·체력과 크기를 바꾼다.</summary>
        /// <param name="bonus">나올 때 배율에 더할 비율 (1이면 2배, 음수면 약해진다)</param>
        /// <param name="sizeBonus">늘어날 크기 비율</param>
        /// <param name="max">커질 수 있는 최대 배율, 0이면 제한 없음</param>
        public void Grow(double bonus, float sizeBonus, double max)
        {
            if (IsDead || (max > 0d && Strength >= baseStrength * max)) return;
            double ratio = Hp / MaxHp;
            Strength += baseStrength * bonus;
            if (max > 0d) Strength = Math.Min(Strength, baseStrength * max);
            Size *= 1f + sizeBonus;
            OnGrown?.Invoke(1f + sizeBonus);
            OnBoosted?.Invoke(this);
            SetHpRatio(ratio);
        }

        /// <summary>남은 체력을 최대 체력의 비율로 맞춘다.</summary>
        /// <param name="ratio">남길 비율 (0~1)</param>
        public void SetHpRatio(double ratio)
        {
            double difference = MaxHp * ratio - Hp;
            if (difference > 0d) Stats.Increase(EStatType.Hp, difference);
            else Stats.Decrease(EStatType.Hp, -difference);
        }

        /// <summary>정해진 시간만 싸우고 쓰러지게 한다.</summary>
        /// <param name="seconds">싸울 시간 (초)</param>
        public void SetLifetime(float seconds)
        {
            lifeLeft = seconds;
        }

        #endregion

        #region 움직이고 싸우기

        /// <summary>자기 상태를 돌린 뒤, 마지막 공격을 했거나 밀리거나 멈추거나 줄을 서거나 떠오르는 중이 아니면 대상을 골라 다가가 때린다.</summary>
        private void Update()
        {
            TickSelf();
            if (mover.IsThrown)
            {
                TickThrow();
                return;
            }
            mover.TickHeight(Time.deltaTime);
            if (attacker.IsSpent)
            {
                if (!Caster.HasPendingHit) Perish();
                return;
            }
            if (IsDead || mover.TickKnockback(Time.deltaTime) || Status.HasFlag(EStatusFlag.StopsAction)) return;
            if (mover.IsHolding)
            {
                SetWalking(mover.March(Time.deltaTime));
                return;
            }
            if (!mover.Emerge()) return;
            if (Status.HasFlag(EStatusFlag.RunsAway | EStatusFlag.Lured))
            {
                if (!IsAttacking) Wander();
                return;
            }
            ITargetable target = Target = targeting.Choose();
            if (target == null)
            {
                Stop();
                return;
            }
            float step = IsAttacking || Status.HasFlag(EStatusFlag.StopsMove) ? 0f : MoveSpeed * ActionSpeed * Time.deltaTime;
            if (!Approach(target, step)) return;
            if (target is IStatusTarget rival) attacker.Clash(rival);
            if (attacker.TryAttack(target, isStandUsed)) OnAttacked?.Invoke();
        }

        /// <summary>공격 대기·상태이상·회복·강화를 돌린다.</summary>
        private void TickSelf()
        {
            float frenzy = 1f + (float)(Stats.GetValue(EStatType.Frenzy) * (1d - Hp / Math.Max(1d, MaxHp)));
            Caster.Tick(Time.deltaTime, ActionSpeed * frenzy);
            TickStatus();
            double regen = Stats.GetValue(EStatType.RegenRate);
            if (regen > 0d) Heal(MaxHp * regen * Time.deltaTime);
            Boosts.Tick(Time.deltaTime);
            lifeLeft -= Time.deltaTime;
            if (lifeLeft <= 0f && !IsDead) Perish();
        }

        /// <summary>도망치거나 홀린 방향으로 걷는다.</summary>
        private void Wander()
        {
            float side = Status.HasFlag(EStatusFlag.RunsAway) ? 1f : -1f;
            mover.Wander(GetKnockbackDirection() * (side * MoveSpeed * ActionSpeed * Time.deltaTime));
            SetWalking(true);
        }

        /// <summary>던져진 만큼 날고, 내려앉으면 할 일을 한다.</summary>
        private void TickThrow()
        {
            mover.TickThrow(Time.deltaTime);
            if (mover.IsThrown) return;
            targeting.Forget();
            Action landed = onLanded;
            onLanded = null;
            landed?.Invoke();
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
            bool isInReach = mover.MoveTo(target, Range, step);
            SetWalking(mover.IsMoving);
            return isInReach;
        }

        /// <summary>땅을 걷는 병사면 걷는 중인지 적어 둔다.</summary>
        /// <param name="isWalking">걷는 중인지</param>
        private void SetWalking(bool isWalking)
        {
            IsWalking = mover.IsWalker && isWalking;
        }

        /// <summary>줄 서기를 끝내고 싸우러 간다.</summary>
        public void Charge()
        {
            mover.Charge();
        }

        /// <summary>그 병사하고만 싸우게 한다.</summary>
        /// <param name="rival">결투 상대</param>
        public void Challenge(Unit rival)
        {
            targeting.Challenge(rival);
        }

        /// <summary>싸울 편을 바꾼다: 그 편의 레이어를 쓰고 새 상대를 노린다.</summary>
        /// <param name="leader">편이 될 성</param>
        /// <param name="rivals">노릴 상대 진영</param>
        public void Join(Entity leader, RivalField rivals)
        {
            gameObject.layer = leader.gameObject.layer;
            TargetMask = leader.TargetMask;
            targeting.SetRivals(rivals);
        }

        /// <summary>다른 자리로 순간이동해 그 자리에서 대상을 새로 고른다.</summary>
        /// <param name="position">옮길 자리</param>
        public void Leap(Vector3 position)
        {
            transform.position = position;
            targeting.Forget();
        }

        /// <summary>포물선으로 날려 보낸다, 큰 병사는 날지 않는다.</summary>
        /// <param name="position">내려앉을 자리</param>
        /// <param name="landed">내려앉으면 할 일</param>
        public void Throw(Vector3 position, Action landed)
        {
            if (IsDead || IsGiant || mover.IsThrown) return;
            onLanded = landed;
            mover.Throw(position);
        }

        /// <summary>싸우는 상대 성에서 멀어지게 민다, 큰 병사는 밀리지 않는다.</summary>
        /// <param name="distance">밀 거리 (m), 음수면 상대 성 쪽으로 끌려간다</param>
        public void Push(float distance)
        {
            if (!IsDead && !IsGiant) mover.Push(GetKnockbackDirection() * distance);
        }

        /// <summary>바라보는 쪽으로 대상을 스쳐 지나간다.</summary>
        /// <param name="distance">지나갈 거리 (m)</param>
        public void Dash(float distance)
        {
            if (!IsDead) mover.Push(Facing.normalized * distance);
        }

        /// <summary>대상에게 닿으면 한 번 더 때리게 한다.</summary>
        /// <param name="multiplier">그 공격의 피해 배율</param>
        public void AddStrike(double multiplier)
        {
            attacker.AddStrike(multiplier);
        }

        /// <summary>정해진 시간 동안 땅으로 끌어내려 지상군으로 다룬다 (끝나면 다시 떠오른다).</summary>
        /// <param name="seconds">끌어내릴 시간 (초)</param>
        public void PullDown(float seconds)
        {
            mover.PullDown(seconds);
        }

        /// <summary>자폭한 병사가 스스로 쓰러진다.</summary>
        public void Perish()
        {
            Receive(DamageContext.Fixed(MaxHp * 100d, null), LoseHp);
        }

        #endregion

        #region 체력과 상태이상

        /// <summary>준 피해만큼 패시브가 있으면 자기 체력을 회복한다.</summary>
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
            if (IsDead) return;
            healDraft.Reset(this);
            EffectAccount.ModifyHeal(healDraft);
            amount *= Stats.GetValue(EStatType.HealTaken) * Math.Max(0d, 1d - healDraft.Cut);
            Stats.Increase(EStatType.Hp, Math.Min(MaxHp - Hp, amount));
        }

        /// <summary>성의 반사로 돌려주지 못하면, 원거리인지와 보호막을 무시하는지 보고 맞는다.</summary>
        /// <param name="context">공격 정보</param>
        public override void TakeDamage(DamageContext context)
        {
            if (TryReflect(context)) return;
            isShot = context.Attacker != null && context.Attacker is not Unit { IsRanged: false };
            isPierced = context.Attacker is IPartAttacker attacker && effectBank.Of(attacker.Part).Get(EStatType.Piercing) > 0d;
            base.TakeDamage(context);
            isShot = false;
            isPierced = false;
        }

        /// <summary>성의 반사 확률이 되면 적 병사의 공격을 막고 그 피해를 돌려준다 (돌려준 피해는 다시 반사하지 않는다).</summary>
        /// <param name="context">공격 정보</param>
        /// <returns>돌려줬는지</returns>
        private bool TryReflect(DamageContext context)
        {
            if (castle == null || !CanTakeDamage || context.IsStatus || !(context.Attacker is Unit striker) || striker == null) return false;
            if (Random.value >= castle.ReflectChance) return false;
            striker.TakeDamage(new DamageContext(context.Attack, context.SkillMultiplier, context.Grade, context.DamageRate, context.Multiplier, context.CritChance, context.CritDamage, 0d, Part, true));
            return true;
        }

        /// <summary>옆 병사가 쓰러질 피해를 한 번 대신 받는다.</summary>
        /// <param name="amount">대신 받을 피해</param>
        private void TakeInstead(double amount)
        {
            isGuardUsed = true;
            Receive(DamageContext.Fixed(amount, null), LoseHp);
        }

        /// <summary>나온 직후 보호·회피·버티기를 따진 뒤 남은 피해를 받는다.</summary>
        /// <param name="amount">받은 피해</param>
        protected override void ApplyDamage(double amount)
        {
            if (amount <= 0d || Status.HasFlag(EStatusFlag.Invincible)) return;
            if (Random.value < Stats.GetValue(EStatType.Evasion) + (castle != null ? castle.Evasion : 0d))
            {
                OnEvaded?.Invoke(this);
                return;
            }
            hitDraft.Reset(this);
            hitDraft.IsFirst = !isHit;
            isHit = true;
            EffectAccount.ModifyHit(hitDraft);
            if (hitDraft.IsBlocked) return;
            amount *= hitDraft.Rate;
            if (castle != null && castle.DamageCap > 0d) amount = Math.Min(amount, castle.DamageCap);
            double shield = isPierced ? 0d : Shield;
            if (!isStandUsed && hitDraft.IsSurviving && amount - shield >= Hp)
            {
                isStandUsed = true;
                amount = shield + Math.Max(0d, Hp - 1d);
            }
            Unit guard = amount - shield >= Hp ? FindGuard?.Invoke(this) : null;
            if (guard != null)
            {
                guard.TakeInstead(amount);
                return;
            }
            LoseHp(amount);
        }

        /// <summary>막거나 피하지 못하고 보호막부터 깎은 뒤 남은 만큼 체력을 잃는다.</summary>
        /// <param name="amount">받은 피해</param>
        private void LoseHp(double amount)
        {
            double blocked = isPierced ? 0d : Math.Min(Shield, amount);
            LoseShield(blocked);
            Pay(amount - blocked);
        }

        /// <summary>보호막을 거치지 않고 체력을 잃는다.</summary>
        /// <param name="amount">잃을 체력</param>
        public void Pay(double amount)
        {
            Stats.Decrease(EStatType.Hp, amount);
            if (isHalved || IsDead || Hp > MaxHp * HALF_HP) return;
            isHalved = true;
            OnHalved?.Invoke(this);
        }

        /// <summary>최대 체력 비율만큼 피해를 받는다, 피할 수 없다.</summary>
        /// <param name="ratio">최대 체력에 곱할 비율</param>
        public void Wear(double ratio)
        {
            Receive(DamageContext.Fixed(MaxHp * ratio, null), LoseHp);
        }

        /// <summary>보호막을 잃는다.</summary>
        /// <param name="amount">잃을 양</param>
        public void LoseShield(double amount)
        {
            Stats.Decrease(EStatType.Shield, amount);
        }

        /// <summary>보호막을 그 양까지 채운다.</summary>
        /// <param name="amount">채울 보호막</param>
        public void AddShield(double amount)
        {
            double missing = amount - Shield;
            if (missing > 0d && !IsDead) Stats.AddModifier(new StatModifier(EStatType.MaxShield, EStatModType.Flat, missing), this);
        }

        /// <summary>상태이상이 바뀌면 편이 달라졌는지 보고 알린다.</summary>
        private void HandleStatusChanged()
        {
            bool isTurned = Status.HasFlag(EStatusFlag.SwitchesSide);
            if (isTurned == IsTurned) return;
            IsTurned = isTurned;
            OnSideChanged?.Invoke(this);
        }

        /// <summary>걸린 상태이상의 시간을 재고 도트 피해를 받는다.</summary>
        private void TickStatus()
        {
            foreach (StatusInstance dot in Status.Tick(Time.deltaTime))
            {
                double amount = dot.TakePending() * dot.Data.TakenRate(Stats);
                if (amount > 0d) Receive(DamageContext.Fixed(amount, dot.Source, dot.Data.DamageKind), LoseHp);   // 도트는 피하거나 버틸 수 없다
            }
        }

        #endregion

        #region 맞고 쓰러지는 연출

        /// <summary>넉백 힘만큼 상대 성 반대쪽으로 밀려난다, 힘이 0이면 밀리지 않는다 (거대 병사는 늘 밀리지 않는다).</summary>
        /// <param name="result">받은 피해</param>
        protected override void PlayHitFeedback(DamageResult result)
        {
            if (result.KnockbackPower > 0d) Push((float)result.KnockbackPower * (1f - Mathf.Clamp01((float)Stats.GetValue(EStatType.KnockbackResist))));
        }

        /// <summary>넉백 방향을 정한다: 상대 성 반대쪽으로 X축으로만 밀린다 (Z는 고정).</summary>
        /// <returns>(±1, 0, 0)</returns>
        public Vector3 GetKnockbackDirection()
        {
            Entity fort = targeting.FindHostileCastle();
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

        #endregion
    }
}
