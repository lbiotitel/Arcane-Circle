using System;
using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 진영 하나의 전투 개체인 마차, 맞는 절차(무적·반사·회피·대신 맞기)를 밟고 모두 부서지면 대결에서 진다 (체력은 WagonHealth, 기물 찾기는 PartLineup이 맡는다)
    public class Wagon : Entity
    {
        public PartLineup Lineup { get; } = new PartLineup();   // 판자를 뺀 기물의 몸
        private WagonHealth wagonHealth;
        private WagonHealth WagonHealth => wagonHealth ??= CreateHealth();

        private DuelEventQueue duelEventQueue;   // 피하고 나눠 받고 잃은 것을 알릴 사건 줄
        public EDuelSide Side { get; private set; }   // 대결에서 맡은 진영
        public float FrontSide => Lineup.FrontSide;   // 상대가 있는 쪽 (왼쪽 -1, 오른쪽 1)

        [SerializeField] private Transform targetPoint;   // 차체만 남았을 때 노릴 곳, 비우면 마차 중심
        [SerializeField] private Collider chassisBody;    // 차체 판정, 기물이 다 부서지면 켠다
        public override Transform TargetPoint => targetPoint != null ? targetPoint : transform;

        private float bodyRadius;
        private float deckTop;   // 갑판 높이 (m)
        private Rect ground;     // 다리·바퀴까지 두른 땅 자리 (x는 좌우, y는 앞뒤, 마차 로컬 m)
        public override float BodyRadius => bodyRadius;    // 가운데 칸에서 바닥 끝까지 거리 (m)
        public float DeckHeight => Position.y + deckTop;   // 서 있을 때 갑판의 월드 높이

        private readonly HitDraft hitDraft = new HitDraft();   // 이번 피해, 기물이 맞을 때마다 다시 적는다
        public double DamageScale { get; set; } = 1d;   // 대결이 길어질수록 커지는 받는 피해 배율
        public event Action<PartBody, DamageResult, bool> OnStruck;   // 피해를 받음 (맞은 기물, 차체면 null / 결과 / 그 기물이 부서졌는지)
        public event Action<PartBody, DamageContext> OnReflected;     // 기물이 피해를 막고 돌려줌

        public double Shield => WagonHealth.Shield;   // 기물 보호막의 합
        public event Action OnShieldChanged;     // 보호막 합이 바뀜
        public event Action<PartBody> OnPartBroken;   // 기물 체력이 0이 됨
        public event Action<PartBody> OnPartRevived;  // 부서진 기물이 되살아남
        public event Action OnRepaired;               // 기물을 모두 고치고 체력을 가득 채움

        public EnergyPool Energy { get; } = new EnergyPool();
        public double EnergyCostRate => Stats.GetValue(EStatType.EnergyCost);   // 포탑·막사의 행동력 비용에 곱할 마차 배율
        private bool isRegenerating;

        private static readonly EStatType[] GrowthTypes = { EStatType.Damage, EStatType.CritChance, EStatType.CritDamage };   // 포탑·병사에 전파하는 스탯
        private readonly Dictionary<EStatType, double> startValues = new Dictionary<EStatType, double>();   // 대결을 시작할 때 값

        #region 준비와 스탯

        /// <summary>마차 데이터로 스탯을 만들고 체력을 가득 채운다.</summary>
        /// <param name="data">마차 데이터</param>
        public void Init(WagonData data)
        {
            InitStats(data.Stats);
            WagonHealth.Init(Stats, data.Stats.GetBaseValue(EStatType.MaxHp));
            startValues.Clear();
            foreach (EStatType type in GrowthTypes) startValues[type] = Stats.GetValue(type);
            SetParts(new List<PartBody>());
            Refill();
        }

        /// <summary>체력을 만들고 그 알림을 받는다.</summary>
        /// <returns>마차 체력</returns>
        private WagonHealth CreateHealth()
        {
            WagonHealth created = new WagonHealth(Lineup);
            created.OnPartBroken += HandlePartBroken;
            created.OnShieldChanged += () => OnShieldChanged?.Invoke();
            return created;
        }

        /// <summary>대결에서 맡은 진영과 사건을 넣을 줄을 받는다.</summary>
        /// <param name="duelEventQueue">대결의 사건 줄</param>
        /// <param name="side">진영</param>
        public void JoinDuel(DuelEventQueue duelEventQueue, EDuelSide side)
        {
            this.duelEventQueue = duelEventQueue;
            Side = side;
        }

        /// <summary>조립이 바뀌면 몸 둘레와 갑판 높이, 지상군이 다가올 둘레를 맞춘다.</summary>
        /// <param name="radius">가운데 칸에서 바닥 끝까지 거리 (m)</param>
        /// <param name="deckHeight">갑판 높이 (m)</param>
        /// <param name="groundRect">다리·바퀴까지 두른 땅 자리 (마차 로컬 m)</param>
        public void SetBody(float radius, float deckHeight, Rect groundRect)
        {
            bodyRadius = radius;
            deckTop = deckHeight;
            ground = groundRect;
        }

        /// <summary>조립이 바뀌면 기물을 바꾸고, 기물이 맞거나 체력을 잃는 것을 받는다 (스탯을 다시 건 뒤 Refill로 채운다).</summary>
        /// <param name="bodies">놓인 기물들</param>
        public void SetParts(IReadOnlyList<PartBody> bodies)
        {
            foreach (PartBody body in Lineup.All)
            {
                body.OnHit -= HandlePartHit;
                body.OnDrained -= HandlePartDrained;
            }
            WagonHealth.SetParts(bodies);
            foreach (PartBody body in Lineup.All)
            {
                body.OnHit += HandlePartHit;
                body.OnDrained += HandlePartDrained;
            }
        }

        /// <summary>기물을 모두 고치고 체력과 행동력을 가득 채운다 (패시브까지 다시 걸려면 WagonController.Refill을 부른다).</summary>
        public void Refill()
        {
            WagonHealth.Refill();
            Lineup.Taunt(null, 0);
            Energy.Refill(Stats.GetValue(EStatType.MaxEnergy));
            RefreshExposure();
            OnRepaired?.Invoke();
        }

        /// <summary>싸우는 중 바뀐 기물 최대 체력을 반영한다.</summary>
        public void RefreshPartHp()
        {
            WagonHealth.RefreshPartHp();
        }

        /// <summary>체력 재생을 켜거나 끈다.</summary>
        /// <param name="isOn">재생할지</param>
        public void SetRegenerating(bool isOn)
        {
            isRegenerating = isOn;
        }

        /// <summary>포탑·병사에 넘길 피해·치명타 성장분(처음보다 오른 만큼)을 덧붙인다.</summary>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendGrowth(List<StatModifier> result)
        {
            foreach (EStatType type in GrowthTypes)
            {
                double growth = Stats.GetValue(type) - startValues[type];
                if (growth != 0d) result.Add(new StatModifier(type, EStatModType.Flat, growth));
            }
        }

        #endregion

        #region 회복

        /// <summary>재생 중이면 초당 재생만큼 행동력과 체력을 회복한다.</summary>
        private void Update()
        {
            if (!isRegenerating || IsDead) return;
            Energy.Gain(Stats.GetValue(EStatType.EnergyRegen) * Time.deltaTime);
            WagonHealth.Regenerate(Stats.GetValue(EStatType.HpRegen) * Time.deltaTime);
        }

        /// <summary>남은 기물을 다친 것부터 차례로 회복한다 (흡혈).</summary>
        /// <param name="amount">회복할 양</param>
        /// <returns>실제로 회복한 양</returns>
        public double Heal(double amount)
        {
            return WagonHealth.Heal(amount);
        }

        /// <summary>부서진 기물을 되살리고 알린다.</summary>
        /// <param name="placed">되살릴 기물</param>
        /// <param name="ratio">되살아날 체력 비율</param>
        /// <returns>되살렸는지</returns>
        public bool TryRevivePart(PlacedPart placed, double ratio)
        {
            PartBody body = Lineup.Find(placed);
            if (IsDead || body == null || body.Hp > 0d) return false;
            WagonHealth.Revive(body, ratio);
            RefreshExposure();
            OnPartRevived?.Invoke(body);
            return true;
        }

        #endregion

        #region 대상과 자리 찾기

        /// <summary>전투원 가운데 아직 맞힐 수 있는 마차를 찾는다.</summary>
        /// <param name="entities">찾아볼 전투원</param>
        /// <returns>남은 마차, 없으면 null</returns>
        public static Wagon FindAlive(IReadOnlyList<Entity> entities)
        {
            foreach (Entity entity in entities) if (entity is Wagon wagon && wagon.IsTargetable) return wagon;
            return null;
        }

        /// <summary>지상군이 요새를 때릴 땅 위 자리를 구한다 (서 있는 쪽 옆면 가운데).</summary>
        /// <param name="from">병사 위치</param>
        /// <returns>다리·바퀴 바깥 자리</returns>
        public Vector3 GetGroundPoint(Vector3 from)
        {
            float side = from.x < Position.x ? ground.xMin : ground.xMax;
            return Position + new Vector3(side, 0f, ground.center.y);
        }

        /// <summary>포탑이 쏠 곳을 고른다: 도발한 기물, 상대 쪽 줄에서 가장 가까운 기물, 차체 순서다.</summary>
        /// <param name="from">쏘는 위치</param>
        /// <returns>노릴 곳, 모두 부서졌으면 null</returns>
        public ITargetable GetTarget(Vector3 from)
        {
            PartBody part = Lineup.Taunter;
            if (part == null) part = Lineup.FindFront(from);
            if (part != null) return part;
            return WagonHealth.HasChassis ? this : null;
        }

        /// <summary>조준에 맞는 대상을 찾는다.</summary>
        /// <param name="aim">노릴 대상</param>
        /// <returns>노릴 기물이나 차체, 따로 노리는 것이 없으면 null</returns>
        public ITargetable FindAimed(EAim aim)
        {
            if (aim.HasFlag(EAim.BackRow)) return GetBackTarget();
            return aim.HasFlag(EAim.Weakest) ? Lineup.FindWeakest() : null;
        }

        /// <summary>상대에게서 가장 먼 줄의 남은 기물을 찾는다.</summary>
        /// <returns>뒷줄 기물, 없으면 차체</returns>
        public ITargetable GetBackTarget()
        {
            PartBody back = Lineup.FindBack();
            return back != null ? back : GetTarget(Position);
        }

        #endregion

        #region 피해 받기

        /// <summary>차체를 직접 맞은 피해를 받는다.</summary>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public override void TakeDamage(DamageContext context)
        {
            if (!CanTakeDamage) return;
            DamageResult rolled = DamageCalculator.Calculate(context);
            double before = Hp;
            WagonHealth.Take(null, rolled.Amount * DamageScale, false, Position);
            Report(null, rolled.WithAmount(before - Hp), false);
        }

        /// <summary>기물이 맞으면 막거나 피하는지 본 뒤, 남은 피해를 그 기물부터 깎는다.</summary>
        /// <param name="body">맞은 기물</param>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        private void HandlePartHit(PartBody body, DamageContext context)
        {
            bool isDirect = !context.IsStatus && context.Attacker != null;
            if (isDirect && context.HitWeight > 0) Lineup.CountTaunt(body);
            if (body.IsInvincible) return;
            if (isDirect && Random.value < body.EffectAccount.Get(EStatType.ReflectChance))
            {
                OnReflected?.Invoke(body, context);
                return;
            }
            if (CanDodge(context) && Random.value < body.EffectAccount.Evasion)
            {
                duelEventQueue.Enqueue(new DuelEvent(ETrigger.Evaded, Side, body.Part, body.Position));
                return;
            }
            Strike(body, context);
        }

        /// <summary>몸이 있는 공격자(포탑·병사)가 직접 때린 공격이라 피할 수 있는지 확인한다 (폭발은 못 피한다).</summary>
        /// <param name="context">들어온 공격</param>
        /// <returns>피할 수 있는지</returns>
        private static bool CanDodge(DamageContext context)
        {
            return context.Attacker is IPartAttacker attacker && attacker.Striker != null;
        }

        /// <summary>패시브가 고친 배율로 피해를 계산해 기물부터 깎고 알린다.</summary>
        /// <param name="body">맞은 기물</param>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        private void Strike(PartBody body, DamageContext context)
        {
            if (!CanTakeDamage) return;
            hitDraft.Reset(body);
            body.EffectAccount.ModifyHit(hitDraft);
            DamageResult rolled = DamageCalculator.Calculate(context);
            double before = Hp;
            double amount = rolled.Amount * DamageScale * hitDraft.Rate * body.Stats.GetValue(EStatType.DamageTaken);
            if (body.Hp > 0d) amount = Guard(body, amount);
            bool isPiercing = context.Attacker is IPartAttacker attacker && body.EffectBank.Of(attacker.Part).Get(EStatType.Piercing) > 0d;
            bool isBroken = WagonHealth.Take(body, amount, isPiercing, Position);
            Report(body, rolled.WithAmount(before - Hp), isBroken);
        }

        /// <summary>한 번에 받는 피해를 자르고, 대신 받아 줄 기물이 있으면 나눈다.</summary>
        /// <param name="body">맞은 기물</param>
        /// <param name="amount">받을 피해</param>
        /// <returns>맞은 기물이 받을 피해</returns>
        private double Guard(PartBody body, double amount)
        {
            double cap = body.EffectAccount.Get(EStatType.DamageCap);
            if (cap > 0d) amount = Math.Min(amount, cap);
            PartBody guard = hitDraft.Guardian != null ? Lineup.Find(hitDraft.Guardian) : null;
            if (guard == null || guard.Hp <= 0d) return amount;
            double shared = amount * Math.Min(1d, hitDraft.GuardRatio);
            double left = guard.Absorb(shared);
            duelEventQueue.Enqueue(new DuelEvent(ETrigger.DamageShared, Side, guard.Part, guard.Position, null, shared - left));
            WagonHealth.ReportBroken(guard);
            return amount - shared + left;
        }

        /// <summary>남은 기물이 대가로 체력을 잃는다.</summary>
        /// <param name="body">잃을 기물</param>
        /// <param name="amount">잃을 양</param>
        private void HandlePartDrained(PartBody body, double amount)
        {
            if (!CanTakeDamage || body.Hp <= 0d || amount <= 0d) return;
            double lost = Math.Min(body.Hp, amount);
            double before = Hp;
            bool isBroken = WagonHealth.Drain(body, lost);
            Report(body, new DamageResult(before - Hp, false, false, isStatus: true), isBroken);
            duelEventQueue.Enqueue(new DuelEvent(ETrigger.Drained, Side, body.Part, body.Position, null, lost));
        }

        /// <summary>요새 전체가 보호막과 무적을 거치지 않고 최대 체력 비율만큼 닳는다.</summary>
        /// <param name="ratio">잃을 최대 체력 비율</param>
        public void Wear(double ratio)
        {
            if (!CanTakeDamage) return;
            double before = Hp;
            WagonHealth.Wear(ratio);
            Report(null, new DamageResult(before - Hp, false, false, isStatus: true), false);
        }

        #endregion

        #region 피해 뒤처리

        /// <summary>받은 피해를 알린다, 모두 부서졌으면 죽음도 이어서 알린다.</summary>
        /// <param name="body">맞은 기물, 차체면 null</param>
        /// <param name="result">실제로 깎인 피해</param>
        /// <param name="isBroken">그 기물이 부서졌는지</param>
        private void Report(PartBody body, DamageResult result, bool isBroken)
        {
            if (IsDead) RefreshExposure();
            OnStruck?.Invoke(body, result, isBroken);
            NotifyDamaged(result);
        }

        /// <summary>모두 부서지면 쓰러짐 효과음을 낸다.</summary>
        /// <param name="result">받은 피해</param>
        protected override void PlayHitFeedback(DamageResult result)
        {
            if (IsDead) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_DEAD);
        }

        /// <summary>기물이 부서지면 판정을 고치고 알린다.</summary>
        /// <param name="body">부서진 기물</param>
        private void HandlePartBroken(PartBody body)
        {
            RefreshExposure();
            OnPartBroken?.Invoke(body);
        }

        /// <summary>남은 기물의 판정을 켜고, 차체 판정은 기물이 다 부서졌을 때만 켠다.</summary>
        private void RefreshExposure()
        {
            foreach (PartBody body in Lineup.All) body.SetExposed(body.Hp > 0d);
            if (chassisBody != null) chassisBody.enabled = !Lineup.HasStanding && WagonHealth.HasChassis;
        }

        #endregion
    }
}
