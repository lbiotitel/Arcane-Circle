using Items;
using System;
using System.Collections.Generic;
using Combat;
using DG.Tweening;
using Enemies;
using RunSystem;
using Skills;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 막사가 부른 작은 병사, 정해진 시간 동안 노린 요새로 날아가거나(공중군) 문을 나와 걸어가(지상군) 때리고 가는 길에 상대 병사를 만나면 먼저 싸우며, 시간이 끝나면 사라지고 쓰러지면 떨어진다 (공격력은 마차를 따른다)
    public class RunnerEscort : Entity, IPartAttacker, IStatusTarget
    {
        private const float DEFAULT_MOVE_SPEED = 2f;   // 이동 속도 스탯이 없을 때 걷거나 날아가는 속도 (m/초)
        private const float FLY_HEIGHT = 1.4f;        // 막사 바닥에서 떠오르는 높이 (m)
        private const float FLY_SPREAD = 0.35f;       // 병사마다 다른 높이 폭 (m)
        private const float CLIMB_SPEED = 4f;         // 막사에서 떠오르는 속도 (m/초)
        private const float BOB_HEIGHT = 0.1f;        // 위아래로 흔들리는 폭 (m)
        private const float BOB_SPEED = 4f;           // 위아래로 흔들리는 빠르기
        private const float EMERGE_SCALE = 0.1f;      // 막사에서 나오기 시작할 때 크기 비율
        private const float EMERGE_DURATION = 0.35f;  // 막사에서 나오며 커지는 시간 (초)
        private const float EMERGE_MARGIN = 0.3f;     // 뜰 높이에서 이만큼 남을 때까지는 위로만 오른다 (m)
        private float flyHeight;    // 이 병사가 떠 있을 높이
        private float altitude;     // 흔들림을 뺀 지금 높이
        private float bobPhase;
        private bool grounded;      // 땅을 걷는 병사인지
        private float pulledLeft;   // 땅으로 끌어내려진 남은 시간 (초)
        private float pullHeight;   // 끌어내려졌을 때 떠 있을 땅 높이
        private Vector3 exit;       // 문을 나와 처음 설 자리
        private float laneZ;        // 다 나온 뒤 지킬 앞뒤 자리 (Z는 대결 내내 고정)
        private bool laned;         // 지킬 앞뒤 자리를 정했는지
        private const float GROUND_DIVE = 0.3f;       // 공중군이 지상군과 싸울 때 떠 있는 높이 (m)
        private float orbitSide;    // 쓰러질 때 도는 방향 (음수면 반대로)

        private const float FACE_THRESHOLD = 0.05f;   // 이보다 좌우 차이가 작으면 보는 방향을 바꾸지 않는다 (m)

        private const float ENGAGE_RADIUS = 2.5f;   // 이 안에 상대 병사가 있으면 타워보다 먼저 싸운다 (m)
        private const float TOWER_DISTANCE = 0.6f;  // 타워를 때릴 때 다가가는 거리 (m)
        private const float STOP_MARGIN = 0.01f;    // 다 다가간 것으로 보는 오차 (m)
        private const float HULL_DISTANCE = 0.1f;   // 차체를 때릴 때 벽 바깥 자리에 다가가는 거리 (m)
        private const float TOWER_REACH = 1f;       // 타워를 때릴 수 있는 거리 (m)
        private const float TOWER_HEIGHT = 0.45f;   // 타워를 때릴 때 노리는 지점 위로 떠 있는 높이 (m)
        private float diveHeight;                 // 타워를 때리려 내려올 높이
        private IReadOnlyList<Entity> hostiles;   // 상대 진영 전투원
        private ITargetable tower;                // 때리러 갈 타워, 부서지면 다시 고른다
        private bool diving;                      // 타워를 때리려 내려와 있는지
        private bool emerged;                     // 막사나 문에서 다 나왔는지

        public PlacedPart Part { get; private set; }         // 내보낸 기물
        public BarracksPieceData Piece { get; private set; }   // 병사의 모습·공격을 가진 막사 기물
        public StatusHolder Status { get; } = new StatusHolder();
        public RunnerPart OwnerBody { private get; set; }   // 내보낸 기물의 몸 (약화·공포가 병사 피해에도 걸린다)
        protected override double DamageTakenRate => Stats.GetValue(EStatType.DamageTaken) * System.Math.Max(0d, 1d - Part.Traits.Sum(ETrait.UnitArmor));

        public event Action<RunnerEscort, Vector3> OnAttacked;   // 공격함 (노린 자리)
        public event Action<RunnerEscort> OnPromoted;            // 오래 살아남아 정예가 됨

        public bool IsMain { get; private set; }       // 막사가 부대로 내보낸 병사인지
        public bool IsAirborne => !grounded && pulledLeft <= 0f;   // 떠 있는 공중군인지 (끌어내려진 동안은 지상군)
        public double Strength { get; private set; } = 1d;   // 공격력·체력 배율
        private float MoveSpeed => Stats.GetValue(EStatType.MoveSpeed) > 0d ? (float)Stats.GetValue(EStatType.MoveSpeed) : DEFAULT_MOVE_SPEED;   // 걷거나 날아가는 속도 (m/초)
        private float ActionSpeed => (float)Stats.GetValue(EStatType.ActionSpeed);   // 상태이상에 걸려 느려지는 배율
        private const double ELITE_STRENGTH = 2d;      // 정예가 되면 곱할 배율
        private const float ELITE_SIZE = 1.3f;         // 정예의 크기 배율
        private bool elite;
        private float age;                             // 나온 뒤 지난 시간 (초)
        private int attacks;                           // 공격한 횟수
        private double shield;                         // 체력보다 먼저 깎이는 보호막
        private RunnerEscort challenger;               // 결투 상대, 있으면 그 병사만 노린다
        private ITargetable rallyTarget;               // 돌격할 대상
        private float rallyLeft;                       // 남은 돌격 시간 (초)
        private double rallyBonus;                     // 돌격 중 피해 증가
        private float range;
        private float lifeLeft;
        private readonly object statSource = new object();

        private const float GUARD_RADIUS = 4f;         // 지키는 병사가 막으러 나서는 거리 (m)
        private bool standUsed;                        // 쓰러질 피해를 이미 버텼는지
        private bool ignoringDefense;                  // 상태이상·자폭 피해라 회피·버티기를 건너뛰는지

        [SerializeField] private Animator animator;   // 스프라이트 모형 (Idle·Walk·Attack)
        private SpriteRenderer spriteRenderer;        // 보는 방향으로 뒤집을 그림
        [SerializeField] private UnitWings wings;

        [SerializeField] private Transform hand;   // 공격 이펙트가 나오는 몸 앞
        public override Transform CastPoint => hand;

        public bool Expired => lifeLeft <= 0f || IsDead;

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private const float FLASH_DURATION = 0.12f;   // 맞았을 때 흰색에서 원래 색으로 돌아오는 시간 (초)
        private const float PUNCH_SCALE = 0.2f;       // 맞을 때 튀는 크기 비율
        private const float PUNCH_DURATION = 0.15f;   // 튀었다 돌아오는 시간 (초)
        private const float PUSH_DISTANCE = 0.5f;     // 맞을 때 그림이 뒤로 밀렸다 돌아오는 거리 (크기 1 기준, m)
        [SerializeField] private ParticleSystem hitSpark;   // 맞을 때 튀는 불꽃
        private MaterialPropertyBlock block;
        private Vector3 baseScale;
        private Tween flash;
        private Tween punch;
        private Tween push;

        private const float FALL_HEIGHT = 1.5f;        // 쓰러져 떨어지는 높이 (m)
        private const float FALL_DURATION = 0.5f;      // 떨어지는 시간 (초)
        private const float FALL_SPIN = 540f;          // 떨어지며 도는 각도 (도)
        private const float TOPPLE_ANGLE = 90f;        // 지상군이 쓰러지며 눕는 각도 (도)
        private const float FALL_SHRINK_START = 0.6f;  // 떨어지는 시간 중 작아지기 시작하는 때 (비율)

        private const float KNOCKBACK_DISTANCE = 1.2f;    // 한 번 밀려나는 거리 (m)
        private const float KNOCKBACK_DURATION = 0.15f;   // 밀려나는 시간 (초)
        private Vector3 knockbackVelocity;   // 지금 밀려나는 속도, 0으로 줄어든다

        /// <summary>원래 크기와 프로퍼티 블록을 준비하고 떠 있을 높이·흔들림·쓰러질 때 도는 방향을 병사마다 다르게 정한 뒤 작게 나와 커지게 한다.</summary>
        private void Awake()
        {
            baseScale = transform.localScale;
            block = new MaterialPropertyBlock();
            altitude = transform.position.y;
            flyHeight = altitude + FLY_HEIGHT + Random.Range(-FLY_SPREAD, FLY_SPREAD);
            bobPhase = Random.value * Mathf.PI * 2f;
            orbitSide = Random.Range(0.6f, 1.2f) * (Random.value < 0.5f ? -1f : 1f);
            transform.localScale = baseScale * EMERGE_SCALE;
            punch = transform.DOScale(baseScale, EMERGE_DURATION).SetEase(Ease.OutBack);
        }

        /// <summary>남은 피격 연출을 끝낸다.</summary>
        private void OnDisable()
        {
            flash?.Kill();
            punch?.Kill();
            push?.Kill();
        }

        /// <summary>내보낸 마차의 편이 되고, 막사 기물의 평타·공격 거리·싸우는 시간으로 스탯과 시전기를 만든다.</summary>
        /// <param name="owner">내보낸 마차</param>
        /// <param name="part">내보낸 기물</param>
        /// <param name="piece">병사 정보를 가진 막사 기물</param>
        /// <param name="targets">노릴 상대 전투원 목록</param>
        /// <param name="isMain">막사가 부대로 내보낸 병사인지</param>
        /// <param name="strength">공격력·체력 배율</param>
        public void Init(Wagon owner, PlacedPart part, BarracksPieceData piece, IReadOnlyList<Entity> targets, bool isMain, double strength)
        {
            gameObject.layer = owner.gameObject.layer;
            TargetMask = owner.TargetMask;
            Part = part;
            Piece = piece;
            hostiles = targets;
            IsMain = isMain;
            Strength = strength;
            range = piece.UnitRange + (float)part.Traits.Sum(ETrait.UnitRange);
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

        /// <summary>땅을 걷는 병사로 바꾼다.</summary>
        /// <param name="height">땅 높이</param>
        /// <param name="exitPoint">문을 나와 처음 설 자리</param>
        public void SetGrounded(float height, Vector3 exitPoint)
        {
            grounded = true;
            flyHeight = height;
            exit = exitPoint;
        }

        /// <summary>막사 기물의 병사 그림·날개·크기로 바꾼다 (날개를 다는 공중군만 날개를 단다).</summary>
        /// <param name="piece">병사의 모습을 가진 막사 기물</param>
        /// <param name="size">크기 배율</param>
        /// <param name="move">이 병사의 이동</param>
        public void SetLook(BarracksPieceData piece, float size, EUnitMove move)
        {
            if (piece.UnitAnimator != null) animator.runtimeAnimatorController = piece.UnitAnimator;
            spriteRenderer = animator.GetComponent<SpriteRenderer>();
            wings.SetFaction(piece.Faction);
            wings.enabled = move == EUnitMove.Flying;
            wings.Renderer.enabled = wings.enabled;
            if (piece.UnitScale * size == 1f) return;
            baseScale *= piece.UnitScale * size;
            punch?.Kill();
            punch = transform.DOScale(baseScale, EMERGE_DURATION).SetEase(Ease.OutBack);
        }

        /// <summary>막사·마차가 주는 스탯을 다시 건다.</summary>
        /// <param name="bonuses">걸 스탯 (막사 자기 스탯·이웃 보너스·마차 성장분)</param>
        public void Configure(IReadOnlyList<EquipmentStat> bonuses)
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
        public static StatContainer PreviewStats(BarracksPieceData piece, IReadOnlyList<EquipmentStat> bonuses)
        {
            StatContainer preview = DefaultStats.CreateContainer(piece.UnitStats);
            AddBonuses(preview, bonuses, preview);
            return preview;
        }

        /// <summary>막사가 주는 스탯을 더한다.</summary>
        /// <param name="target">걸 스탯</param>
        /// <param name="bonuses">더할 스탯</param>
        /// <param name="source">수정자 출처</param>
        private static void AddBonuses(StatContainer target, IReadOnlyList<EquipmentStat> bonuses, object source)
        {
            foreach (EquipmentStat stat in bonuses) target.AddModifier(stat.Type, new StatModifier(stat.Value, stat.ModType, source));
        }

        /// <summary>시간을 줄이고 막사 위로 나온 뒤, 가까운 상대 병사나 노린 타워로 X축으로만 다가가 닿는 거리면 평타를 친다 (Z는 다 나온 자리로 고정).</summary>
        private void Update()
        {
            float sprintRate = Part.Traits.Limit(ETrait.Sprint);
            float sprint = age < Part.Traits.Sum(ETrait.Sprint) ? sprintRate > 0f ? sprintRate : 2f : 1f;
            float frenzy = 1f + (float)(Part.Traits.Sum(ETrait.Frenzy) * (1d - Hp / System.Math.Max(1d, MaxHp)));
            Caster.Tick(Time.deltaTime, ActionSpeed * sprint * frenzy);
            TickStatus();
            double regen = Part.Traits.Sum(ETrait.UnitRegen);
            if (regen > 0d && !IsDead) Stats.Increase(EStatType.Hp, System.Math.Min(MaxHp - Hp, MaxHp * regen * Time.deltaTime));
            lifeLeft -= Time.deltaTime;
            rallyLeft -= Time.deltaTime;
            age += Time.deltaTime;
            if (!elite && Part.Traits.Has(ETrait.Veteran) && age >= Part.Traits.Sum(ETrait.Veteran)) Promote();
            Hover();
            if (Expired || hostiles == null) return;
            if (knockbackVelocity != Vector3.zero)
            {
                transform.position += knockbackVelocity * Time.deltaTime;
                KeepLane();
                knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, 2f * KNOCKBACK_DISTANCE / (KNOCKBACK_DURATION * KNOCKBACK_DURATION) * Time.deltaTime);
                return;
            }
            if (Status.HasFlag(EStatusFlag.StopsAction)) return;
            if (!emerged)
            {
                if (grounded) WalkOut(sprint);
                return;
            }
            if (!laned)
            {
                laneZ = transform.position.z;
                laned = true;
            }
            bool guarding = Part.Traits.Has(ETrait.UnitGuard);
            bool rallying = !guarding && rallyLeft > 0f && rallyTarget != null && rallyTarget.IsTargetable;
            RunnerEscort rival = rallying ? null : challenger != null && challenger.IsTargetable ? challenger : Part.Traits.Has(ETrait.Siege) ? null : guarding ? FindRival(GUARD_RADIUS, true) : FindRival(ENGAGE_RADIUS, false);
            if (guarding && rival == null)
            {
                if (grounded) animator.SetBool(Defines.AnimatorParam.IsWalkingId, false);
                return;
            }
            if (guarding && rival.IsAirborne) rival.Challenge(this);
            if (rallying) tower = rallyTarget;
            if (rival == null && (tower == null || !tower.IsTargetable || tower is Wagon)) tower = PickTower();
            ITargetable target = rival != null ? rival : tower;
            diving = false;
            if (target == null) return;
            Vector3 toCenter = target.Position - transform.position;
            toCenter.y = 0f;
            Wagon hull = target as Wagon;   // 기물이 다 부서져 차체를 때릴 때
            Wagon fort = grounded && rival == null ? hull != null ? hull : FindFort() : null;   // 지상군은 기물 대신 요새 옆면으로 간다
            Vector3 goal = fort != null ? fort.GetGroundPoint(transform.position) : hull != null ? hull.GetHullPoint(transform.position) : target.Position;
            Vector3 offset = goal - transform.position;
            offset.y = 0f;
            offset.z = 0f;   // 앞뒤로는 움직이지 않고 X로만 다가간다
            float stop = rival != null ? range * 0.8f : hull != null || fort != null ? HULL_DISTANCE : TOWER_DISTANCE;
            float reach = rival != null ? range : TOWER_REACH;
            diving = rival != null ? !rival.IsAirborne : offset.magnitude <= reach * 2f;
            diveHeight = rival != null ? rival.Position.y + GROUND_DIVE : (hull != null ? goal.y : target.TargetPoint.position.y) + TOWER_HEIGHT;
            Vector3 facing = hull != null || fort != null ? toCenter : offset;   // 차체를 때리면 요새 가운데를 본다
            bool moving = offset.magnitude > stop + STOP_MARGIN;
            float speed = Mathf.Max(0.1f, 1f + (float)(Part.Traits.Sum(ETrait.Hunter) + Part.Traits.Sum(ETrait.UnitSpeed)));
            if (moving) transform.position += offset.normalized * Mathf.Min(MoveSpeed * ActionSpeed * sprint * speed * Time.deltaTime, offset.magnitude - stop);
            KeepLane();
            if (grounded) animator.SetBool(Defines.AnimatorParam.IsWalkingId, moving);
            if (facing.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(facing);
            // 다 다가가 멈춘 뒤에만 때린다
            bool attacked = !moving && offset.magnitude <= reach && Caster.TryBasicAttack(target.Position, target, GetMultiplier(target), attacks == 0 && Part.Traits.Has(ETrait.FirstCrit) ? 1d : -1d);
            UpdateFacing(facing);
            if (!attacked) return;
            if (attacks == 0 && Part.Traits.Has(ETrait.FirstStun) && target is IStatusTarget stunned) stunned.Status.TryAdd(EStatus.Stun, 0d, Part);
            attacks++;
            animator.SetTrigger(Defines.AnimatorParam.AttackId);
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

        /// <summary>정해 둔 앞뒤 자리로 Z를 되돌린다.</summary>
        private void KeepLane()
        {
            if (!laned) return;
            Vector3 position = transform.position;
            position.z = laneZ;
            transform.position = position;
        }

        /// <summary>문을 나와 처음 설 자리까지 걷는다.</summary>
        /// <param name="sprint">빠르기 배율</param>
        private void WalkOut(float sprint)
        {
            Vector3 offset = exit - transform.position;
            offset.y = 0f;
            float step = MoveSpeed * ActionSpeed * sprint * Time.deltaTime;
            emerged = offset.magnitude <= step;
            transform.position += Vector3.ClampMagnitude(offset, step);
            animator.SetBool(Defines.AnimatorParam.IsWalkingId, true);
        }

        /// <summary>보호막을 얻는다.</summary>
        /// <param name="amount">얻을 양</param>
        public void AddShield(double amount)
        {
            shield += amount;
        }

        /// <summary>정해진 시간 동안 땅으로 끌어내려 지상군으로 다룬다 (끝나면 다시 떠오른다).</summary>
        /// <param name="seconds">끌어내릴 시간 (초)</param>
        public void PullDown(float seconds)
        {
            if (grounded) return;
            Wagon fort = FindFort();
            pullHeight = fort != null ? fort.Position.y + GROUND_DIVE : altitude;
            pulledLeft = Mathf.Max(pulledLeft, seconds);
        }

        /// <summary>그 병사하고만 싸우게 한다.</summary>
        /// <param name="rival">결투 상대</param>
        public void Challenge(RunnerEscort rival)
        {
            challenger = rival;
        }

        /// <summary>정해진 시간 동안 그 대상으로 돌격한다.</summary>
        /// <param name="target">돌격할 대상</param>
        /// <param name="duration">시간 (초)</param>
        /// <param name="damageBonus">피해 증가</param>
        public void Rally(ITargetable target, float duration, double damageBonus)
        {
            rallyTarget = target;
            rallyLeft = duration;
            rallyBonus = damageBonus;
        }

        /// <summary>정예가 되어 강해지고 커진다.</summary>
        private void Promote()
        {
            elite = true;
            Strength *= ELITE_STRENGTH;
            baseScale *= ELITE_SIZE;
            punch?.Kill();
            punch = transform.DOScale(baseScale, EMERGE_DURATION).SetEase(Ease.OutBack);
            OnPromoted?.Invoke(this);
        }

        /// <summary>돌격·대상 종류·병사 규칙으로 피해 배율을 구한다.</summary>
        /// <param name="target">때릴 대상</param>
        /// <returns>피해 배율</returns>
        private double GetMultiplier(ITargetable target)
        {
            PartTraits traits = Part.Traits;
            if (traits.Has(ETrait.SelfDestruct)) return traits.Sum(ETrait.SelfDestruct);
            double bonus = 1d + (rallyLeft > 0f ? rallyBonus : 0d);
            if (attacks == 0) bonus += traits.Sum(ETrait.FirstStrike);
            if (standUsed) bonus += traits.Sum(ETrait.LastStand);
            if (Hp >= MaxHp) bonus += traits.Sum(ETrait.FullHpPower);
            if (target is Entity foe && foe.Hp > Hp) bonus += traits.Sum(ETrait.GiantSlayer);
            double attack = Stats.GetValue(EStatType.Attack);
            if (attack > 0d) bonus += traits.Sum(ETrait.HpStrike) * MaxHp / attack;
            if (target is RunnerPart) bonus += traits.Sum(ETrait.Siege) + traits.Sum(ETrait.PartDamage);
            if (target is RunnerPart weak && weak.HpRatio < traits.Sum(ETrait.Execute)) bonus += 1000d;   // 한 번에 부술 만큼
            return bonus * Stats.GetValue(EStatType.DamageDealt) * (OwnerBody != null ? OwnerBody.Stats.GetValue(EStatType.DamageDealt) : 1d);
        }

        /// <summary>나온 직후 보호·회피·버티기를 따진 뒤 보호막부터 깎고 남은 피해만 체력에서 뺀다.</summary>
        /// <param name="amount">받은 피해</param>
        protected override void ApplyDamage(double amount)
        {
            if (!ignoringDefense && amount > 0d)
            {
                if (age < Part.Traits.Sum(ETrait.SpawnGuard)) return;
                if (Random.value < Part.Traits.Sum(ETrait.UnitEvasion)) return;
                if (!standUsed && Part.Traits.Has(ETrait.LastStand) && amount - shield >= Hp)
                {
                    standUsed = true;
                    amount = shield + System.Math.Max(0d, Hp - 1d);
                }
            }
            double blocked = System.Math.Min(shield, amount);
            shield -= blocked;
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
            spriteRenderer.color = StatusStyle.GetColor(Status);
        }

        /// <summary>공중군은 정한 높이(때릴 때는 낮게)까지 움직이며 위아래로 흔들리고, 지상군은 땅으로 내려온다.</summary>
        private void Hover()
        {
            pulledLeft = Mathf.Max(0f, pulledLeft - Time.deltaTime);
            float height = pulledLeft > 0f ? pullHeight : diving && !grounded ? diveHeight : flyHeight;
            altitude = Mathf.MoveTowards(altitude, height, CLIMB_SPEED * Time.deltaTime);
            if (!grounded) emerged |= altitude >= flyHeight - EMERGE_MARGIN;
            Vector3 position = transform.position;
            position.y = grounded ? altitude : altitude + Mathf.Sin(bobPhase + Time.time * BOB_SPEED) * BOB_HEIGHT;
            transform.position = position;
        }

        /// <summary>바라볼 곳이 화면 왼쪽이면 그림을 뒤집는다 (그림은 오른쪽을 본다).</summary>
        /// <param name="offset">나에서 바라볼 곳까지</param>
        private void UpdateFacing(Vector3 offset)
        {
            Camera cam = Camera.main;
            if (spriteRenderer == null || cam == null) return;
            float side = Vector3.Dot(offset, cam.transform.right);
            if (Mathf.Abs(side) > FACE_THRESHOLD) spriteRenderer.flipX = side < 0f;
        }

        /// <summary>맞으면 톡 튀고 뒤로 살짝 밀리며 하얗게 번쩍이고 불꽃이 튀며, 넉백이 터졌으면 보던 반대쪽으로 밀려난다.</summary>
        /// <param name="result">받은 피해</param>
        protected override void PlayHitFeedback(DamageResult result)
        {
            punch?.Kill();
            transform.localScale = baseScale;
            punch = transform.DOPunchScale(baseScale * PUNCH_SCALE, PUNCH_DURATION, 6, 0.6f);
            push?.Kill();
            animator.transform.localPosition = Vector3.zero;
            Vector3 away = hostiles != null ? transform.InverseTransformDirection(KnockbackDirection()) : Vector3.back;   // 그림도 X로만 밀린다
            push = animator.transform.DOPunchPosition(away * PUSH_DISTANCE, PUNCH_DURATION, 1, 0f);
            hitSpark.Play();
            flash?.Kill();
            flash = DOVirtual.Float(1f, 0f, FLASH_DURATION, SetFlash).SetLink(gameObject);   // 쓰러진 뒤 시작돼도 사라질 때 함께 멈춘다
            if (result.IsKnockback && knockbackVelocity == Vector3.zero) knockbackVelocity = KnockbackDirection() * (2f * KNOCKBACK_DISTANCE / KNOCKBACK_DURATION);
        }

        /// <summary>넉백 방향을 정한다: 상대 요새 반대쪽으로 X축으로만 밀린다 (Z는 고정).</summary>
        /// <returns>(±1, 0, 0)</returns>
        private Vector3 KnockbackDirection()
        {
            Wagon fort = hostiles != null ? FindFort() : null;
            float side = fort != null ? transform.position.x - fort.Position.x : -transform.forward.x;
            if (Mathf.Abs(side) < 0.01f) side = -transform.forward.x;
            return new Vector3(Mathf.Sign(side), 0f, 0f);
        }

        /// <summary>싸움을 멈추고 공중군은 빙글 돌며 떨어지고 지상군은 옆으로 넘어진 뒤 작아져 사라진다.</summary>
        public void Fall()
        {
            enabled = false;
            SetFlash(0f);
            animator.enabled = false;
            wings.enabled = false;
            Transform model = animator.transform;
            model.GetComponent<SpriteBillboard>().enabled = false;
            Quaternion facing = model.rotation;
            float turn = (orbitSide < 0f ? -1f : 1f) * (grounded ? TOPPLE_ANGLE : FALL_SPIN);
            DOTween.Sequence().SetLink(gameObject)
                .Append(transform.DOMoveY(grounded ? 0f : -FALL_HEIGHT, FALL_DURATION).SetRelative().SetEase(Ease.InQuad))
                .Join(DOVirtual.Float(0f, turn, FALL_DURATION, angle => model.rotation = facing * Quaternion.Euler(0f, 0f, angle)))
                .Insert(FALL_DURATION * FALL_SHRINK_START, transform.DOScale(0f, FALL_DURATION * (1f - FALL_SHRINK_START)))
                .OnComplete(() => Destroy(gameObject));
        }

        /// <summary>몸과 날개의 피격 흰색 정도를 바꾼다.</summary>
        /// <param name="amount">0 = 원래 색, 1 = 완전히 흰색</param>
        private void SetFlash(float amount)
        {
            SetFlash(spriteRenderer, amount);
            SetFlash(wings.Renderer, amount);
        }

        /// <summary>그림 하나의 피격 흰색 정도를 바꾼다.</summary>
        /// <param name="renderer">몸이나 날개 그림</param>
        /// <param name="amount">0 = 원래 색, 1 = 완전히 흰색</param>
        private void SetFlash(SpriteRenderer renderer, float amount)
        {
            renderer.GetPropertyBlock(block);
            block.SetFloat(FlashAmountId, amount);
            renderer.SetPropertyBlock(block);
        }

        /// <summary>가까이 있는 살아 있는 상대 병사 중 같은 층(지상·공중)에서 가장 가까운 것을 찾는다.</summary>
        /// <param name="radius">찾을 거리 (m)</param>
        /// <param name="anyLayer">지상·공중을 가리지 않을지 (지키는 병사)</param>
        /// <returns>먼저 싸울 병사, 없으면 null</returns>
        private RunnerEscort FindRival(float radius, bool anyLayer)
        {
            float nearestSqr = radius * radius;
            RunnerEscort nearest = null;
            foreach (Entity enemy in hostiles)
            {
                if (!(enemy is RunnerEscort rival) || rival == null || !rival.IsTargetable || (!anyLayer && rival.IsAirborne != IsAirborne)) continue;
                Vector3 offset = rival.Position - transform.position;
                offset.y = 0f;   // 높이 차이는 세지 않는다
                float sqr = offset.sqrMagnitude;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = rival;
            }
            return nearest;
        }

        /// <summary>상대 요새를 찾는다.</summary>
        /// <returns>남은 상대 요새, 없으면 null</returns>
        private Wagon FindFort()
        {
            foreach (Entity enemy in hostiles) if (enemy is Wagon wagon && wagon.IsTargetable) return wagon;
            return null;
        }

        /// <summary>상대 마차의 가장 가까운 열에서 때리러 갈 기물을 고른다.</summary>
        /// <returns>노릴 곳, 없으면 null</returns>
        private ITargetable PickTower()
        {
            foreach (Entity enemy in hostiles)
            {
                if (!(enemy is Wagon wagon) || !wagon.IsTargetable) continue;
                if (Part.Traits.Has(ETrait.Hunter) && wagon.GetWeakest() != null) return wagon.GetWeakest();
                return Part.Traits.Has(ETrait.Ambush) ? wagon.GetBackTarget() : wagon.GetTarget(transform.position);
            }
            return null;
        }
    }
}
