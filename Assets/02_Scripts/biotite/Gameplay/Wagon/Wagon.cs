using System;
using System.Collections.Generic;
using Combat;
using Items;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 진영 하나의 전투 개체인 마차, 체력은 기물과 차체 체력의 합이고 상대 쪽 줄 기물 → 차체 → 성 순서로 깎이며 모두 부서지면 대결에서 진다 (싸우는 동안만 재생된다)
    public class Wagon : Entity
    {
        private const float ROW_TOLERANCE = 0.1f;   // 이 안의 차이는 같은 줄로 본다 (m)

        [SerializeField] private Transform targetPoint;   // 차체만 남았을 때 노릴 곳, 비우면 마차 중심
        [SerializeField] private Collider chassisBody;    // 차체 판정, 성을 뺀 기물이 다 부서지면 켠다
        private float deckTop;   // 갑판 높이 (m)
        private const float HULL_MARGIN = 0.4f;   // 차체를 때리는 병사가 벽에서 떨어져 서는 거리 (m)
        private bool regenerating;

        private readonly List<RunnerPart> parts = new List<RunnerPart>();
        private RunnerPart struck;       // 이번 피해를 직접 맞은 기물
        private bool draining;           // 보호막을 거치지 않고 체력을 잃는 중인지
        private bool wearing;            // 오래 끈 대결이라 요새 전체가 닳는 중인지
        private double strikeRate = 1d;  // 이번 피해에 곱할 배율 (표식)
        public RunnerPart Struck => struck;   // 피해 알림 중에만 값이 있다
        public bool BrokeStruck { get; private set; }   // 이번 피해로 맞은 기물이 부서졌는지, 피해 알림 중에만 쓴다
        protected override double DamageTakenRate => draining || wearing ? 1d : DamageScale * strikeRate * (struck != null ? struck.Status.DamageRate : 1d);
        public double DamageScale { get; set; } = 1d;   // 대결이 길어질수록 커지는 받는 피해 배율

        private RunnerPart taunter;   // 적의 공격을 끌어오는 기물
        private int tauntLeft;        // 더 끌어올 공격 수
        private RunnerPart marked;    // 표식이 걸린 기물
        private double markBonus;     // 표식이 받는 포탑 피해 증가, 0이면 표식 없음
        private float frontSide = -1f;   // 상대가 있는 쪽 (왼쪽 -1, 오른쪽 1)

        private double chassisBase;   // 차체 기본 체력 (기물 체력과 같은 기준)
        private double chassisHp;
        private double chassisMax;
        private double hpScale = 1d;      // 기물 체력에 곱해 나눈 배율
        private double partHpSum;         // 가득 채울 때 기물 체력의 합
        private readonly object duelHpSource = new object();   // 싸우는 중 바뀐 기물 최대 체력의 출처

        public EnergyPool Energy { get; } = new EnergyPool();
        public double Shield { get; private set; }   // 기물 보호막의 합

        private static readonly EStatType[] GrowthTypes = { EStatType.Damage, EStatType.CritChance, EStatType.CritDamage };   // 포탑에 전파하는 스탯
        private readonly Dictionary<EStatType, double> startValues = new Dictionary<EStatType, double>();

        public override Transform TargetPoint => targetPoint != null ? targetPoint : transform;
        private float bodyRadius;
        public override float BodyRadius => bodyRadius;   // 가운데 칸에서 바닥 끝까지 거리 (m)
        public static IReadOnlyList<EStatType> GrowthStats => GrowthTypes;

        public event Action<RunnerPart> OnPartBroken;   // 기물 체력이 0이 됨
        public event Action OnRepaired;                 // 기물을 모두 고치고 체력을 가득 채움
        public event Action OnShieldChanged;            // 보호막 합이 바뀜
        public event Action<RunnerPart, DamageContext> OnReflected;   // 기물이 피해를 막고 돌려줌
        public event Action<RunnerPart, double> OnDamageShared;       // 기물이 피해를 대신 받음 (받은 양)

        /// <summary>마차 데이터로 스탯을 만들고 체력을 가득 채운다.</summary>
        /// <param name="data">마차 데이터</param>
        public void Init(WagonData data)
        {
            InitStats(data.Stats);
            chassisBase = data.Stats.GetBaseValue(EStatType.MaxHp);
            startValues.Clear();
            foreach (EStatType type in GrowthTypes) startValues[type] = Stats.GetValue(type);
            SetParts(new List<RunnerPart>());
            Refill();
        }

        /// <summary>처음보다 오른 만큼을 구한다 (포탑에 전파할 피해·치명타 성장분).</summary>
        /// <param name="type">피해·치명타 스탯</param>
        /// <returns>지금 값 - 처음 값</returns>
        public double GetGrowth(EStatType type)
        {
            return Stats.GetValue(type) - startValues[type];
        }

        /// <summary>조립이 바뀌면 몸 둘레와 갑판 높이를 맞춘다.</summary>
        /// <param name="radius">가운데 칸에서 바닥 끝까지 거리 (m)</param>
        /// <param name="deckHeight">갑판 높이 (m)</param>
        public void SetBody(float radius, float deckHeight)
        {
            bodyRadius = radius;
            deckTop = deckHeight;
        }

        /// <summary>차체를 때릴 병사가 설 벽 바깥 자리를 갑판 높이로 구한다 (안쪽에 있으면 가까운 벽 밖으로 빼낸다).</summary>
        /// <param name="from">병사 위치</param>
        /// <returns>가장 가까운 벽 바깥 자리</returns>
        public Vector3 GetHullPoint(Vector3 from)
        {
            Bounds hull = chassisBody.bounds;
            hull.Expand(HULL_MARGIN * 2f);
            Vector3 point = hull.ClosestPoint(from);
            float gapX = hull.extents.x - Mathf.Abs(point.x - hull.center.x);
            float gapZ = hull.extents.z - Mathf.Abs(point.z - hull.center.z);
            if (gapX < gapZ) point.x += point.x < hull.center.x ? -gapX : gapX;
            else point.z += point.z < hull.center.z ? -gapZ : gapZ;
            point.y = Position.y + deckTop;
            return point;
        }

        /// <summary>상대가 있는 쪽을 정한다 (그쪽 줄부터 맞는다).</summary>
        /// <param name="side">왼쪽 -1, 오른쪽 1</param>
        public void SetFrontSide(float side)
        {
            frontSide = side;
        }

        /// <summary>조립이 바뀌면 체력을 나눠 가질 기물을 바꾼다 (스탯을 다시 건 뒤 Refill로 채운다).</summary>
        /// <param name="bodies">놓인 기물들</param>
        public void SetParts(IReadOnlyList<RunnerPart> bodies)
        {
            foreach (RunnerPart part in parts)
            {
                part.OnHpChanged -= HandlePartHealed;
                part.OnShieldChanged -= HandleShieldChanged;
            }
            parts.Clear();
            parts.AddRange(bodies);
            foreach (RunnerPart part in parts)
            {
                part.OnHpChanged += HandlePartHealed;
                part.OnShieldChanged += HandleShieldChanged;
            }
        }

        /// <summary>기물을 모두 고치고, 최대 체력을 기물과 차체의 기본 체력 비율대로 나눠 가득 채운다.</summary>
        public void Refill()
        {
            Stats.RemoveModifier(duelHpSource);
            foreach (RunnerPart part in parts) part.Part.IsBroken = false;
            if (parts.Count > 0) parts[0].Part.Layout?.RefreshRules();   // 부서져 멈췄던 규칙을 되살린다
            partHpSum = 0d;
            foreach (RunnerPart part in parts) partHpSum += part.Part.MaxHp;
            double total = chassisBase + partHpSum;
            hpScale = total > 0d ? MaxHp / total : 0d;
            chassisMax = chassisBase * hpScale;
            chassisHp = chassisMax;
            foreach (RunnerPart part in parts) part.Repair(part.Part.MaxHp * hpScale);
            taunter = null;
            marked = null;
            markBonus = 0d;
            Energy.Refill(Stats.GetValue(EStatType.MaxEnergy));
            Stats.Increase(EStatType.Hp, MaxHp);
            RefreshExposure();
            OnRepaired?.Invoke();
        }

        /// <summary>체력 재생을 켜거나 끈다.</summary>
        /// <param name="on">재생할지</param>
        public void SetRegenerating(bool on)
        {
            regenerating = on;
        }

        /// <summary>포탑이 쏠 곳을 고른다: 상대 쪽 줄에서 가장 가까운 기물, 없으면 차체, 그다음 성.</summary>
        /// <param name="from">쏘는 위치</param>
        /// <returns>노릴 곳, 모두 부서졌으면 null</returns>
        public ITargetable GetTarget(Vector3 from)
        {
            if (tauntLeft > 0 && taunter != null && taunter.Hp > 0d) return taunter;
            RunnerPart front = FindFront(from);
            if (front != null) return front;
            if (chassisHp > 0d) return this;
            return FindCastle();
        }

        /// <summary>기물 하나가 맞은 피해를 그 기물부터 깎는다.</summary>
        /// <param name="part">맞은 기물</param>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public void Strike(RunnerPart part, DamageContext context)
        {
            bool direct = !context.IsStatus && context.Attacker != null;
            if (direct && part == taunter) tauntLeft--;
            if (part.TryBlock(direct)) return;
            if (direct && UnityEngine.Random.value < part.Part.Traits.Sum(ETrait.Reflect))
            {
                OnReflected?.Invoke(part, context);
                return;
            }
            strikeRate = markBonus > 0d && part == marked && context.Attacker is RunnerTurret ? 1d + markBonus : 1d;
            Hit(part, context);
            strikeRate = 1d;
        }

        /// <summary>남은 기물이 대가로 체력을 잃는다 (보호막을 거치지 않고 다른 기물로 넘치지 않는다).</summary>
        /// <param name="part">잃을 기물</param>
        /// <param name="amount">잃을 양</param>
        public void Drain(RunnerPart part, double amount)
        {
            if (IsDead || part.Hp <= 0d || amount <= 0d) return;
            draining = true;
            Hit(part, new DamageContext(Math.Min(part.Hp, amount), 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, null, true));
            draining = false;
        }

        /// <summary>요새 전체가 보호막과 무적을 거치지 않고 최대 체력 비율만큼 닳는다.</summary>
        /// <param name="ratio">잃을 최대 체력 비율</param>
        public void Wear(double ratio)
        {
            wearing = true;
            TakeDamage(new DamageContext(MaxHp * ratio, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, null, true));
            wearing = false;
        }

        /// <summary>차체와 남은 기물을 저마다 최대 체력 비율만큼 깎고 합을 맞춘다.</summary>
        /// <param name="ratio">잃을 최대 체력 비율</param>
        private void WearAll(double ratio)
        {
            chassisHp = Math.Max(0d, chassisHp - chassisMax * ratio);
            foreach (RunnerPart part in parts)
            {
                if (part.Hp <= 0d) continue;
                part.Absorb(part.MaxHp * ratio, true);
                if (part.Part.IsBroken) OnPartBroken?.Invoke(part);
            }
            RefreshExposure();
            SyncHp();
        }

        /// <summary>맞은 기물을 적어 두고 피해를 계산한다.</summary>
        /// <param name="part">맞은 기물</param>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        private void Hit(RunnerPart part, DamageContext context)
        {
            RunnerPart previous = struck;
            struck = part;
            TakeDamage(context);
            struck = previous;
        }

        /// <summary>한 번에 받는 피해를 자르고, 대신 받아 줄 기물이 있으면 나눈다.</summary>
        /// <param name="part">맞은 기물</param>
        /// <param name="amount">받을 피해</param>
        /// <returns>맞은 기물이 받을 피해</returns>
        private double Guard(RunnerPart part, double amount)
        {
            double cap = part.Part.Traits.Sum(ETrait.DamageCap);
            if (cap > 0d) amount = Math.Min(amount, cap);
            PlacedPart giver = part.Part.Traits.FindGiver(ETrait.DamageShare, part.Part);
            RunnerPart guard = giver != null ? parts.Find(item => item.Part == giver) : null;
            if (guard == null || guard.Hp <= 0d) return amount;
            double shared = amount * Math.Min(1d, part.Part.Traits.Sum(ETrait.DamageShare));
            double left = guard.Absorb(shared);
            OnDamageShared?.Invoke(guard, shared - left);
            if (guard.Part.IsBroken)
            {
                RefreshExposure();
                OnPartBroken?.Invoke(guard);
            }
            return amount - shared + left;
        }

        /// <summary>적의 다음 공격 몇 번을 그 기물로 끌어온다.</summary>
        /// <param name="part">끌어올 기물</param>
        /// <param name="count">공격 수</param>
        public void Taunt(RunnerPart part, int count)
        {
            taunter = part;
            tauntLeft = count;
        }

        /// <summary>무작위 기물에 표식을 건다.</summary>
        /// <param name="damageBonus">표식이 받는 포탑 피해 증가</param>
        public void Mark(double damageBonus)
        {
            markBonus = damageBonus;
            marked = null;
        }

        public RunnerPart Marked   // 표식이 걸린 남은 기물, 부서졌으면 다음 기물을 고른다
        {
            get
            {
                if (markBonus <= 0d) return null;
                if (marked != null && marked.Hp > 0d) return marked;
                List<RunnerPart> left = parts.FindAll(IsOuterPart);
                marked = left.Count > 0 ? left[UnityEngine.Random.Range(0, left.Count)] : null;
                return marked;
            }
        }

        /// <summary>성을 뺀 남은 기물 중 체력이 가장 낮은 것을 찾는다.</summary>
        /// <returns>기물, 없으면 null</returns>
        public RunnerPart GetWeakest()
        {
            RunnerPart weakest = null;
            foreach (RunnerPart part in parts) if (IsOuterPart(part) && (weakest == null || part.Hp < weakest.Hp)) weakest = part;
            return weakest;
        }

        /// <summary>상대에게서 가장 먼 줄의 남은 기물을 찾는다.</summary>
        /// <returns>뒷줄 기물, 없으면 차체나 성</returns>
        public ITargetable GetBackTarget()
        {
            RunnerPart back = null;
            foreach (RunnerPart part in parts) if (IsOuterPart(part) && (back == null || part.Position.x * frontSide < back.Position.x * frontSide)) back = part;
            return back != null ? back : GetTarget(Position);
        }

        /// <summary>상대 쪽 맨 앞줄에 남은 기물을 모두 찾는다.</summary>
        /// <returns>앞줄 기물, 성만 남았으면 성</returns>
        public List<RunnerPart> GetFrontRow()
        {
            List<RunnerPart> row = new List<RunnerPart>();
            RunnerPart front = FindFront(Position);
            if (front == null)
            {
                RunnerPart castle = FindCastle();
                if (castle != null) row.Add(castle);
                return row;
            }
            float edge = GetEdge(front);
            foreach (RunnerPart part in parts) if (IsOuterPart(part) && GetEdge(part) >= edge - ROW_TOLERANCE) row.Add(part);
            return row;
        }

        /// <summary>그 기물과 좌우로 한 줄에 겹치는 다른 남은 기물을 찾는다.</summary>
        /// <param name="origin">맞은 기물</param>
        /// <returns>같은 줄 기물 (자신 제외)</returns>
        public List<RunnerPart> GetLine(RunnerPart origin)
        {
            return parts.FindAll(part => part != origin && IsOuterPart(part) && Mathf.Abs(part.Position.z - origin.Position.z) < part.HalfDepth + origin.HalfDepth - ROW_TOLERANCE);
        }

        /// <summary>싸우는 중 바뀐 기물 최대 체력을 몸과 마차 최대 체력에 반영한다.</summary>
        public void RefreshPartHp()
        {
            double sum = 0d;
            foreach (RunnerPart part in parts)
            {
                part.SetMaxHp(part.Part.MaxHp * hpScale);
                sum += part.Part.MaxHp;
            }
            Stats.RemoveModifier(duelHpSource);
            if (Math.Abs(sum - partHpSum) > 0.001d) Stats.AddModifier(EStatType.MaxHp, new StatModifier(sum - partHpSum, EStatModType.Flat, duelHpSource));
            SyncHp();
        }

        /// <summary>부서진 기물을 되살린다.</summary>
        /// <param name="placed">되살릴 기물</param>
        /// <param name="ratio">되살아날 체력 비율</param>
        /// <returns>되살렸는지</returns>
        public bool TryRevivePart(PlacedPart placed, double ratio)
        {
            RunnerPart part = parts.Find(item => item.Part == placed);
            if (IsDead || part == null || part.Hp > 0d) return false;
            part.Revive(ratio);
            RefreshExposure();
            SyncHp();
            return true;
        }

        /// <summary>재생 중이면 초당 체력 재생만큼 차체와 남은 기물을 회복한다.</summary>
        private void Update()
        {
            if (!regenerating || IsDead) return;
            Energy.Gain(Stats.GetValue(EStatType.EnergyRegen) * Time.deltaTime);
            double amount = Stats.GetValue(EStatType.HpRegen) * Time.deltaTime;
            if (amount <= 0d) return;
            if (chassisHp > 0d)
            {
                double healed = Math.Min(chassisMax - chassisHp, amount);
                chassisHp += healed;
                amount -= healed;
            }
            foreach (RunnerPart part in parts) amount = part.Restore(amount);
            SyncHp();
        }

        /// <summary>맞은 기물부터 피해를 깎고, 남으면 상대 쪽 줄 기물 → 차체 → 성으로 넘긴 뒤 합을 맞춘다.</summary>
        /// <param name="amount">받은 피해</param>
        protected override void ApplyDamage(double amount)
        {
            BrokeStruck = false;
            if (wearing)
            {
                WearAll(amount / MaxHp);
                return;
            }
            RunnerPart part = struck != null && struck.Hp > 0d ? struck : FindFront(Position);
            if (part == struck && part != null && !draining) amount = Guard(part, amount);
            while (amount > 0d)
            {
                if (part == null && chassisHp > 0d)
                {
                    double taken = Math.Min(chassisHp, amount);
                    chassisHp -= taken;
                    amount -= taken;
                    if (chassisHp <= 0d) RefreshExposure();
                    continue;
                }
                if (part == null) part = FindCastle();
                if (part == null) break;
                amount = part.Absorb(amount, draining);
                if (!part.Part.IsBroken) break;
                BrokeStruck |= part == struck;
                RefreshExposure();
                OnPartBroken?.Invoke(part);
                if (draining) break;
                part = FindFront(Position);
            }
            SyncHp();
        }

        /// <summary>부서지면 쓰러짐 효과음을 낸다.</summary>
        /// <param name="result">받은 피해</param>
        protected override void PlayHitFeedback(DamageResult result)
        {
            if (IsDead) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_DEAD);
        }

        /// <summary>마차 체력 스탯을 남은 기물과 차체 체력의 합으로 맞춘다 (모두 부서지면 정확히 0).</summary>
        private void SyncHp()
        {
            double sum = chassisHp;
            bool alive = chassisHp > 0d;
            foreach (RunnerPart part in parts)
            {
                sum += part.Hp;
                alive |= part.Hp > 0d;
            }
            double difference = alive ? sum - Hp : -MaxHp;
            if (difference > 0d) Stats.Increase(EStatType.Hp, difference);
            else if (difference < 0d) Stats.Decrease(EStatType.Hp, -difference);
        }

        /// <summary>맞는 순서에 맞춰 기물·차체·성의 판정을 켜고 끈다.</summary>
        private void RefreshExposure()
        {
            bool outerLeft = parts.Exists(IsOuterPart);
            foreach (RunnerPart part in parts) part.SetExposed(IsOuterPart(part) || (part.Hp > 0d && !outerLeft && chassisHp <= 0d));
            if (chassisBody != null) chassisBody.enabled = !outerLeft && chassisHp > 0d;
        }

        /// <summary>성을 뺀 남은 기물 중 상대 쪽으로 가장 나온 줄에서 가장 가까운 것을 찾는다.</summary>
        /// <param name="from">거리를 잴 위치</param>
        /// <returns>맨 앞 기물, 없으면 null</returns>
        private RunnerPart FindFront(Vector3 from)
        {
            RunnerPart front = null;
            float bestEdge = float.MinValue;
            float bestDistance = float.MaxValue;
            foreach (RunnerPart part in parts)
            {
                if (!IsOuterPart(part)) continue;
                float edge = GetEdge(part);
                float distance = (part.Position - from).sqrMagnitude;
                if (edge < bestEdge - ROW_TOLERANCE || (edge <= bestEdge + ROW_TOLERANCE && distance >= bestDistance)) continue;
                bestEdge = edge;
                bestDistance = distance;
                front = part;
            }
            return front;
        }

        /// <summary>기물이 상대 쪽으로 나온 정도를 구한다.</summary>
        /// <param name="part">기물</param>
        /// <returns>마차 중심에서 상대 쪽 끝까지 거리 (m)</returns>
        private float GetEdge(RunnerPart part)
        {
            return (part.Position.x - Position.x) * frontSide + part.HalfWidth;
        }

        /// <summary>효과로 회복한 기물이 있으면 체력 합을 맞춘다.</summary>
        /// <param name="part">회복한 기물</param>
        private void HandlePartHealed(RunnerPart part)
        {
            SyncHp();
        }

        /// <summary>보호막 합을 다시 세고 알린다.</summary>
        /// <param name="part">보호막이 바뀐 기물</param>
        private void HandleShieldChanged(RunnerPart part)
        {
            Shield = 0d;
            foreach (RunnerPart item in parts) Shield += item.Shield;
            OnShieldChanged?.Invoke();
        }

        /// <summary>남은 성을 찾는다.</summary>
        /// <returns>성, 없거나 부서졌으면 null</returns>
        private RunnerPart FindCastle()
        {
            return parts.Find(part => part.Part.Data.Kind == EWagonPartKind.Castle && part.Hp > 0d);
        }

        /// <summary>성보다 먼저 맞을 남은 기물인지 확인한다.</summary>
        /// <param name="part">기물</param>
        /// <returns>성이 아니고 부서지지 않았는지</returns>
        private static bool IsOuterPart(RunnerPart part)
        {
            return part.Hp > 0d && part.Part.Data.Kind != EWagonPartKind.Castle;
        }
    }
}
