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
    // 막사가 부른 작은 병사, 정해진 시간 동안 고른 대상에게 다가가 때린다 (이동은 UnitMover, 대상은 UnitTargeting, 연출은 UnitVisual이 맡는다)
    public class Unit : Entity, IPartAttacker, IStatusTarget
    {
        [SerializeField] private Animator animator;         // 스프라이트 모형 (Idle·Walk·Attack)
        [SerializeField] private UnitWings wings;
        [SerializeField] private ParticleSystem hitSpark;   // 맞을 때 튀는 불꽃
        private UnitVisual visual;

        [SerializeField] private Transform hand;   // 공격 이펙트가 나오는 몸 앞
        public override Transform CastPoint => hand;

        public PlacedPart Part { get; private set; }           // 내보낸 기물
        public BarracksPieceData Piece { get; private set; }   // 병사의 모습·공격을 가진 막사 기물
        public RunnerPart OwnerBody { private get; set; }      // 내보낸 기물의 몸 (약화·공포가 병사 피해에도 걸린다)
        public bool IsMain { get; private set; }               // 막사가 부대로 내보낸 병사인지

        public StatContainer BonusStats { get; private set; }  // 내보낸 막사가 주는 보너스, 없으면 null (바뀌면 다시 가져온다)
        public StatusHolder Status { get; } = new StatusHolder();
        private readonly object statSource = new object();
        private float ActionSpeed => (float)Stats.GetValue(EStatType.ActionSpeed);   // 상태이상에 걸려 느려지는 배율
        protected override double DamageTakenRate => Stats.GetValue(EStatType.DamageTaken);

        private UnitMover mover;
        public bool IsAirborne => mover.IsAirborne;    // 떠 있는 공중군인지 (끌어내려진 동안은 지상군)
        private float MoveSpeed => (float)Stats.GetValue(EStatType.MoveSpeed);   // 걷거나 날아가는 속도 (m/초)

        private UnitTargeting targeting;
        private float Range => (float)Stats.GetValue(EStatType.AttackRange);   // 병사와 싸울 때 닿는 거리 (m)
        private int attacks;   // 공격한 횟수
        private readonly Shot shot = new Shot();   // 이번 공격, 때릴 때마다 다시 적는다
        public event Action<Unit, Vector3> OnAttacked;   // 공격함 (노린 자리)

        private float lifeLeft;
        private float age;   // 나온 뒤 지난 시간 (초)
        public bool Expired => lifeLeft <= 0f || IsDead;

        private const double ELITE_STRENGTH = 2d;   // 정예가 되면 곱할 배율
        private const float ELITE_SIZE = 1.3f;      // 정예의 크기 배율
        private bool elite;
        public double Strength { get; private set; } = 1d;   // 공격력·체력 배율
        public event Action<Unit> OnPromoted;        // 오래 살아남아 정예가 됨

        private bool standUsed;         // 쓰러질 피해를 이미 버텼는지
        private bool ignoringDefense;   // 상태이상·자폭 피해라 회피·버티기를 건너뛰는지

        /// <summary>연출을 준비하고 작게 나와 커지게 한다.</summary>
        private void Awake()
        {
            visual = new UnitVisual(transform, animator, wings, hitSpark);
        }

        /// <summary>남은 피격 연출을 끝낸다.</summary>
        private void OnDisable()
        {
            visual.Cancel();
        }

        /// <summary>내보낸 마차의 편이 되고, 막사 기물의 평타·공격 거리·싸우는 시간으로 스탯과 시전기를 만든다.</summary>
        /// <param name="owner">내보낸 마차</param>
        /// <param name="part">내보낸 기물</param>
        /// <param name="piece">병사 정보를 가진 막사 기물</param>
        /// <param name="bonuses">막사가 주는 보너스, 없으면 null</param>
        /// <param name="targets">노릴 상대 전투원 목록</param>
        /// <param name="isMain">막사가 부대로 내보낸 병사인지</param>
        /// <param name="strength">공격력·체력 배율</param>
        public void Init(Wagon owner, PlacedPart part, BarracksPieceData piece, StatContainer bonuses, IReadOnlyList<Entity> targets, bool isMain, double strength)
        {
            gameObject.layer = owner.gameObject.layer;
            TargetMask = owner.TargetMask;
            Part = part;
            Piece = piece;
            BonusStats = bonuses;
            targeting = new UnitTargeting(this, targets);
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

        /// <summary>막사 기물의 병사 그림·날개·크기로 바꾼다.</summary>
        /// <param name="piece">병사의 모습을 가진 막사 기물</param>
        /// <param name="size">크기 배율</param>
        /// <param name="move">이 병사의 이동</param>
        public void SetLook(BarracksPieceData piece, float size, EUnitMove move)
        {
            visual.SetLook(piece, size, move);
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

        /// <summary>자기 상태를 돌린 뒤, 밀리거나 멈추거나 나오는 중이 아니면 대상을 골라 다가가 때린다.</summary>
        private void Update()
        {
            float sprint = SprintRate();
            TickSelf(sprint);
            mover.TickHeight(Time.deltaTime);
            if (Expired || mover.TickKnockback(Time.deltaTime) || Status.HasFlag(EStatusFlag.StopsAction)) return;
            float step = MoveSpeed * ActionSpeed * sprint * Time.deltaTime;
            if (!mover.Emerge(step))
            {
                SetWalking(true);
                return;
            }
            ITargetable target = targeting.Choose();
            if (target == null) Stop();
            else if (Approach(target, step)) TryAttack(target);
        }

        /// <summary>나온 직후 빨라지는 규칙의 빠르기 배율을 구한다.</summary>
        /// <returns>빠르기 배율, 규칙이 없거나 끝났으면 1</returns>
        private float SprintRate()
        {
            if (age >= Part.Traits.Sum(ETrait.Sprint)) return 1f;
            float rate = Part.Traits.Limit(ETrait.Sprint);
            return rate > 0f ? rate : 2f;
        }

        /// <summary>평타 시간·상태이상·회복·남은 시간을 돌리고, 오래 살아남았으면 정예가 된다.</summary>
        /// <param name="sprint">빠르기 배율</param>
        private void TickSelf(float sprint)
        {
            float frenzy = 1f + (float)(Part.Traits.Sum(ETrait.Frenzy) * (1d - Hp / System.Math.Max(1d, MaxHp)));
            Caster.Tick(Time.deltaTime, ActionSpeed * sprint * frenzy);
            TickStatus();
            double regen = Part.Traits.Sum(ETrait.UnitRegen);
            if (regen > 0d && !IsDead) Stats.Increase(EStatType.Hp, System.Math.Min(MaxHp - Hp, MaxHp * regen * Time.deltaTime));
            lifeLeft -= Time.deltaTime;
            age += Time.deltaTime;
            if (!elite && Part.Traits.Has(ETrait.Veteran) && age >= Part.Traits.Sum(ETrait.Veteran)) Promote();
        }

        /// <summary>대상이 없어 제자리에 멈춘다.</summary>
        private void Stop()
        {
            mover.Stop();
            SetWalking(false);
        }

        /// <summary>대상에게 다가가며 그쪽을 본다.</summary>
        /// <param name="target">때릴 대상</param>
        /// <param name="step">이번 프레임에 움직일 거리 (m)</param>
        /// <returns>다 다가가 때릴 수 있는지</returns>
        private bool Approach(ITargetable target, float step)
        {
            float speed = 1f + (float)Part.Traits.Sum(ETrait.Hunter);
            bool inReach = mover.MoveTo(target, targeting.FindFort(), Range, step * speed);
            SetWalking(mover.IsMoving);
            visual.Face(mover.Facing);
            return inReach;
        }

        /// <summary>땅을 걷는 병사면 걷는 동작을 켜고 끈다.</summary>
        /// <param name="isWalking">걷는 중인지</param>
        private void SetWalking(bool isWalking)
        {
            if (mover.Walks) visual.SetWalking(isWalking);
        }

        /// <summary>평타가 준비됐으면 대상을 때리고 첫 공격·자폭 규칙을 따른다.</summary>
        /// <param name="target">때릴 대상</param>
        private void TryAttack(ITargetable target)
        {
            shot.Begin(target, Position, Stats, Hp, MaxHp, attacks + 1);
            Part.ModifyShot(shot);
            if (!Caster.TryBasicAttack(target.Position, target, GetMultiplier(), shot.Get(EStatType.CritChance, Stats.GetValue(EStatType.CritChance)))) return;
            if (attacks == 0 && Part.Traits.Has(ETrait.FirstStun) && target is IStatusTarget stunned) stunned.Status.TryAdd(EStatus.Stun, 0d, Part);
            attacks++;
            visual.PlayAttack();
            OnAttacked?.Invoke(this, target.Position);
            if (Part.Traits.Has(ETrait.SelfDestruct)) Explode();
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
            double ratio = Part.Traits.Sum(ETrait.UnitLeech);
            if (ratio <= 0d || IsDead) return;
            Stats.Increase(EStatType.Hp, System.Math.Min(MaxHp - Hp, amount * ratio));
        }

        /// <summary>정해진 시간 동안 땅으로 끌어내려 지상군으로 다룬다 (끝나면 다시 떠오른다).</summary>
        /// <param name="seconds">끌어내릴 시간 (초)</param>
        public void PullDown(float seconds)
        {
            mover.PullDown(seconds, targeting.FindFort());
        }

        /// <summary>그 병사하고만 싸우게 한다.</summary>
        /// <param name="rival">결투 상대</param>
        public void Challenge(Unit rival)
        {
            targeting.Challenge(rival);
        }

        /// <summary>정예가 되어 강해지고 커진다.</summary>
        private void Promote()
        {
            elite = true;
            Strength *= ELITE_STRENGTH;
            visual.Grow(ELITE_SIZE);
            OnPromoted?.Invoke(this);
        }

        /// <summary>이번 공격과 병사 규칙으로 피해 배율을 구한다.</summary>
        /// <returns>피해 배율</returns>
        private double GetMultiplier()
        {
            PartTraits traits = Part.Traits;
            if (traits.Has(ETrait.SelfDestruct)) return traits.Sum(ETrait.SelfDestruct);
            double bonus = 1d;
            if (standUsed) bonus += traits.Sum(ETrait.LastStand);
            if (shot.Target is RunnerPart) bonus += traits.Sum(ETrait.Siege);
            return shot.Get(EStatType.Damage, bonus) * Stats.GetValue(EStatType.DamageDealt) * (OwnerBody != null ? OwnerBody.Stats.GetValue(EStatType.DamageDealt) : 1d);
        }

        /// <summary>나온 직후 보호·회피·버티기를 따진 뒤 보호막부터 깎고 남은 피해만 체력에서 뺀다.</summary>
        /// <param name="amount">받은 피해</param>
        protected override void ApplyDamage(double amount)
        {
            double shield = Stats.GetValue(EStatType.Shield);
            if (!ignoringDefense && amount > 0d)
            {
                if (age < Part.Traits.Sum(ETrait.SpawnGuard)) return;
                if (Random.value < Stats.GetValue(EStatType.Evasion)) return;
                if (!standUsed && Part.Traits.Has(ETrait.LastStand) && amount - shield >= Hp)
                {
                    standUsed = true;
                    amount = shield + System.Math.Max(0d, Hp - 1d);
                }
            }
            double blocked = System.Math.Min(shield, amount);
            Stats.Decrease(EStatType.Shield, blocked);
            base.ApplyDamage(amount - blocked);
        }

        /// <summary>걸린 상태이상의 시간을 재고 화상·독 피해를 받으며 그림에 색을 입힌다.</summary>
        private void TickStatus()
        {
            (double burn, double poison) = Status.Tick(Time.deltaTime);
            ignoringDefense = true;
            if (burn > 0d) TakeDamage(new DamageContext(burn, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, Status.SourceOf(EStatus.Burn), true, EDamageKind.Burn));
            if (poison > 0d) TakeDamage(new DamageContext(poison * Stats.GetValue(EStatType.PoisonTaken), 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, Status.SourceOf(EStatus.Poison), true, EDamageKind.Poison));
            ignoringDefense = false;
            visual.Tint(StatusStyle.GetColor(Status));
        }

        /// <summary>맞은 연출을 하고, 넉백이 터졌으면 상대 요새 반대쪽으로 밀려난다.</summary>
        /// <param name="result">받은 피해</param>
        protected override void PlayHitFeedback(DamageResult result)
        {
            Vector3 away = KnockbackDirection();
            visual.PlayHit(away);
            if (result.IsKnockback) mover.Knockback(away, (float)Stats.GetValue(EStatType.KnockbackResist));
        }

        /// <summary>넉백 방향을 정한다: 상대 요새 반대쪽으로 X축으로만 밀린다 (Z는 고정).</summary>
        /// <returns>(±1, 0, 0)</returns>
        private Vector3 KnockbackDirection()
        {
            Wagon fort = targeting.FindFort();
            float side = fort != null ? transform.position.x - fort.Position.x : -transform.forward.x;
            if (Mathf.Abs(side) < 0.01f) side = -transform.forward.x;
            return new Vector3(Mathf.Sign(side), 0f, 0f);
        }

        /// <summary>싸움을 멈추고 쓰러지는 연출 뒤 사라진다.</summary>
        public void Fall()
        {
            enabled = false;
            visual.Fall(mover.Walks);
        }
    }
}
