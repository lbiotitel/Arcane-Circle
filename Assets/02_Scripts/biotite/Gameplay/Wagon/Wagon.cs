using System;
using System.Collections.Generic;
using Combat;
using Items;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 진영 하나의 전투 개체인 마차, 체력은 부품과 차체 체력의 합이고 상대 쪽 줄 부품 → 차체 → 성 순서로 깎이며 모두 부서지면 대결에서 진다 (싸우는 동안만 재생된다)
    public class Wagon : Entity
    {
        private const float ROW_TOLERANCE = 0.1f;   // 이 안의 차이는 같은 줄로 본다 (m)

        [SerializeField] private Transform targetPoint;   // 차체만 남았을 때 노릴 곳, 비우면 마차 중심
        [SerializeField] private Collider chassisBody;    // 차체 판정, 성을 뺀 부품이 다 부서지면 켠다
        private float deckTop;   // 갑판 높이 (m)
        private const float HULL_MARGIN = 0.4f;   // 차체를 때리는 병사가 벽에서 떨어져 서는 거리 (m)
        private bool regenerating;

        private readonly List<RunnerPart> parts = new List<RunnerPart>();
        private RunnerPart struck;       // 이번 피해를 직접 맞은 부품
        public RunnerPart Struck => struck;   // 피해 알림 중에만 값이 있다
        protected override double DamageTakenRate => struck != null ? struck.Status.DamageRate : 1d;
        private float frontSide = -1f;   // 상대가 있는 쪽 (왼쪽 -1, 오른쪽 1)

        private double chassisBase;   // 차체 기본 체력 (부품 체력과 같은 기준)
        private double chassisHp;
        private double chassisMax;

        private static readonly EStatType[] GrowthTypes = { EStatType.Damage, EStatType.CritChance, EStatType.CritDamage };   // 포탑에 전파하는 스탯
        private readonly Dictionary<EStatType, double> startValues = new Dictionary<EStatType, double>();

        public override Transform TargetPoint => targetPoint != null ? targetPoint : transform;
        private float bodyRadius;
        public override float BodyRadius => bodyRadius;   // 가운데 칸에서 바닥 끝까지 거리 (m)
        public static IReadOnlyList<EStatType> GrowthStats => GrowthTypes;

        public event Action<RunnerPart> OnPartBroken;   // 부품 체력이 0이 됨
        public event Action OnRepaired;                 // 부품을 모두 고치고 체력을 가득 채움

        /// <summary>마차 데이터로 스탯을 만들고 체력을 가득 채운다.</summary>
        /// <param name="data">마차 데이터</param>
        public void Init(WagonData data)
        {
            InitStats(data.Stats);
            chassisBase = data.Stats.GetBaseValue(EStatType.MaxHp);
            startValues.Clear();
            foreach (EStatType type in GrowthTypes) startValues[type] = Stats.GetValue(type);
            parts.Clear();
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

        /// <summary>조립이 바뀌면 체력을 나눠 가질 부품을 바꾼다 (스탯을 다시 건 뒤 Refill로 채운다).</summary>
        /// <param name="bodies">놓인 부품들</param>
        public void SetParts(IReadOnlyList<RunnerPart> bodies)
        {
            parts.Clear();
            parts.AddRange(bodies);
        }

        /// <summary>부품을 모두 고치고, 최대 체력을 부품과 차체의 기본 체력 비율대로 나눠 가득 채운다.</summary>
        public void Refill()
        {
            double total = chassisBase;
            foreach (RunnerPart part in parts) total += part.Part.MaxHp;
            double scale = total > 0d ? MaxHp / total : 0d;
            chassisMax = chassisBase * scale;
            chassisHp = chassisMax;
            foreach (RunnerPart part in parts) part.Repair(part.Part.MaxHp * scale);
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

        /// <summary>포탑이 쏠 곳을 고른다: 상대 쪽 줄에서 가장 가까운 부품, 없으면 차체, 그다음 성.</summary>
        /// <param name="from">쏘는 위치</param>
        /// <returns>노릴 곳, 모두 부서졌으면 null</returns>
        public ITargetable GetTarget(Vector3 from)
        {
            RunnerPart front = FindFront(from);
            if (front != null) return front;
            if (chassisHp > 0d) return this;
            return FindCastle();
        }

        /// <summary>부품 하나가 맞은 피해를 그 부품부터 깎는다.</summary>
        /// <param name="part">맞은 부품</param>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public void Strike(RunnerPart part, DamageContext context)
        {
            struck = part;
            TakeDamage(context);
            struck = null;
        }

        /// <summary>남은 부품의 체력을 최대 체력 비율로 채우거나 깎는다 (깎을 때 넘친 피해는 다른 부품으로 가지 않는다).</summary>
        /// <param name="placed">바꿀 부품</param>
        /// <param name="ratio">최대 체력 비율, 음수면 깎는다</param>
        public void ChangePartHp(PlacedPart placed, double ratio)
        {
            RunnerPart part = parts.Find(item => item.Part == placed);
            if (IsDead || part == null || part.Hp <= 0d) return;
            double amount = part.MaxHp * ratio;
            if (amount < 0d)
            {
                Strike(part, new DamageContext(Math.Min(part.Hp, -amount), 1d, default(EItemGrade), 1d, 1d, 0d, 1d));
                return;
            }
            part.Heal(amount);
            SyncHp();
        }

        /// <summary>부서진 부품을 되살린다.</summary>
        /// <param name="placed">되살릴 부품</param>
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

        /// <summary>재생 중이면 초당 체력 재생만큼 차체와 남은 부품을 회복한다.</summary>
        private void Update()
        {
            if (!regenerating || IsDead) return;
            double amount = Stats.GetValue(EStatType.HpRegen) * Time.deltaTime;
            if (amount <= 0d) return;
            if (chassisHp > 0d)
            {
                double healed = Math.Min(chassisMax - chassisHp, amount);
                chassisHp += healed;
                amount -= healed;
            }
            foreach (RunnerPart part in parts) amount = part.Heal(amount);
            SyncHp();
        }

        /// <summary>맞은 부품부터 피해를 깎고, 남으면 상대 쪽 줄 부품 → 차체 → 성으로 넘긴 뒤 합을 맞춘다.</summary>
        /// <param name="amount">받은 피해</param>
        protected override void ApplyDamage(double amount)
        {
            RunnerPart part = struck != null && struck.Hp > 0d ? struck : FindFront(Position);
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
                amount = part.Absorb(amount);
                if (!part.Part.IsBroken) break;
                RefreshExposure();
                OnPartBroken?.Invoke(part);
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

        /// <summary>마차 체력 스탯을 남은 부품과 차체 체력의 합으로 맞춘다 (모두 부서지면 정확히 0).</summary>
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

        /// <summary>맞는 순서에 맞춰 부품·차체·성의 판정을 켜고 끈다.</summary>
        private void RefreshExposure()
        {
            bool outerLeft = parts.Exists(IsOuterPart);
            foreach (RunnerPart part in parts) part.SetExposed(IsOuterPart(part) || (part.Hp > 0d && !outerLeft && chassisHp <= 0d));
            if (chassisBody != null) chassisBody.enabled = !outerLeft && chassisHp > 0d;
        }

        /// <summary>성을 뺀 남은 부품 중 상대 쪽으로 가장 나온 줄에서 가장 가까운 것을 찾는다.</summary>
        /// <param name="from">거리를 잴 위치</param>
        /// <returns>맨 앞 부품, 없으면 null</returns>
        private RunnerPart FindFront(Vector3 from)
        {
            RunnerPart front = null;
            float bestEdge = float.MinValue;
            float bestDistance = float.MaxValue;
            foreach (RunnerPart part in parts)
            {
                if (!IsOuterPart(part)) continue;
                float edge = (part.Position.x - Position.x) * frontSide + part.HalfWidth;
                float distance = (part.Position - from).sqrMagnitude;
                if (edge < bestEdge - ROW_TOLERANCE || (edge <= bestEdge + ROW_TOLERANCE && distance >= bestDistance)) continue;
                bestEdge = edge;
                bestDistance = distance;
                front = part;
            }
            return front;
        }

        /// <summary>남은 성을 찾는다.</summary>
        /// <returns>성, 없거나 부서졌으면 null</returns>
        private RunnerPart FindCastle()
        {
            return parts.Find(part => part.Part.Data.Kind == EWagonPartKind.Castle && part.Hp > 0d);
        }

        /// <summary>성보다 먼저 맞을 남은 부품인지 확인한다.</summary>
        /// <param name="part">부품</param>
        /// <returns>성이 아니고 부서지지 않았는지</returns>
        private static bool IsOuterPart(RunnerPart part)
        {
            return part.Hp > 0d && part.Part.Data.Kind != EWagonPartKind.Castle;
        }
    }
}
