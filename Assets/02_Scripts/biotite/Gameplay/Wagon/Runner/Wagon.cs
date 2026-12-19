using System;
using System.Collections.Generic;
using Combat;
using Items;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 진영 하나의 전투 개체인 마차, 체력은 기물과 차체 체력의 합이고 상대 쪽 줄 기물 → 차체 순서로 깎이며 모두 부서지면 대결에서 진다 (싸우는 동안만 재생된다)
    public class Wagon : Entity
    {
        private const float ROW_TOLERANCE = 0.1f;   // 이 안의 차이는 같은 줄로 본다 (m)

        [SerializeField] private Transform targetPoint;   // 차체만 남았을 때 노릴 곳, 비우면 마차 중심
        [SerializeField] private Collider chassisBody;    // 차체 판정, 성을 뺀 기물이 다 부서지면 켠다
        private float deckTop;   // 갑판 높이 (m)
        private Rect ground;     // 다리·바퀴까지 두른 땅 자리 (x는 좌우, y는 앞뒤, 마차 로컬 m)
        private const float HULL_MARGIN = 0.4f;   // 차체를 때리는 병사가 벽에서 떨어져 서는 거리 (m)
        private bool regenerating;

        private readonly List<RunnerPart> parts = new List<RunnerPart>();
        private RunnerPart struck;       // 이번 피해를 직접 맞은 기물
        private bool draining;           // 보호막을 거치지 않고 체력을 잃는 중인지
        private bool piercing;           // 이번 피해가 보호막을 무시하고 뒤 기물로 넘치는지

        private const int DEATH_LOG_SIZE = 5;   // 부서질 때 남길 최근 피해 수
        private readonly Queue<string> recentHits = new Queue<string>();
        private string hitLabel;   // 지금 받는 피해의 공격자 → 맞은 기물
        private bool wearing;            // 오래 끈 대결이라 요새 전체가 닳는 중인지
        private double strikeRate = 1d;  // 이번 피해에 곱할 배율 (독 취약)
        public RunnerPart Struck => struck;   // 피해 알림 중에만 값이 있다
        public bool BrokeStruck { get; private set; }   // 이번 피해로 맞은 기물이 부서졌는지, 피해 알림 중에만 쓴다
        protected override double DamageTakenRate => draining || wearing ? 1d : DamageScale * strikeRate * (struck != null ? struck.Stats.GetValue(EStatType.DamageTaken) : 1d);
        public double DamageScale { get; set; } = 1d;   // 대결이 길어질수록 커지는 받는 피해 배율

        private RunnerPart taunter;   // 적의 공격을 끌어오는 기물
        private int tauntLeft;        // 더 끌어올 공격 수
        private float frontSide = -1f;   // 상대가 있는 쪽 (왼쪽 -1, 오른쪽 1)

        private double chassisBase;   // 차체 기본 체력 (기물 체력과 같은 기준)
        private double chassisHp;
        private double chassisMax;
        private double hpScale = 1d;      // 기물 체력에 곱해 나눈 배율
        public double HpScale => hpScale;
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
        public event Action<RunnerPart> OnEvaded;                     // 기물이 공격을 피함
        public event Action<RunnerPart, double> OnDrained;            // 기물이 효과로 체력을 잃음 (잃은 양)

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

        /// <summary>지상군이 다가올 둘레를 맞춘다.</summary>
        /// <param name="rect">다리·바퀴까지 두른 땅 자리 (마차 로컬 m)</param>
        public void SetGround(Rect rect)
        {
            ground = rect;
        }

        /// <summary>지상군이 요새를 때릴 땅 위 자리를 구한다 (서 있는 쪽 옆면 가운데).</summary>
        /// <param name="from">병사 위치</param>
        /// <returns>다리·바퀴 바깥 자리</returns>
        public Vector3 GetGroundPoint(Vector3 from)
        {
            float side = from.x < Position.x ? ground.xMin : ground.xMax;
            return Position + new Vector3(side, 0f, ground.center.y);
        }

        public float FrontSide => frontSide;   // 상대가 있는 쪽 (왼쪽 -1, 오른쪽 1)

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

        /// <summary>포탑이 쏠 곳을 고른다: 상대 쪽 줄에서 가장 가까운 기물, 없으면 차체.</summary>
        /// <param name="from">쏘는 위치</param>
        /// <returns>노릴 곳, 모두 부서졌으면 null</returns>
        public ITargetable GetTarget(Vector3 from)
        {
            if (tauntLeft > 0 && taunter != null && taunter.Hp > 0d) return taunter;
            RunnerPart front = FindFront(from);
            if (front != null) return front;
            return chassisHp > 0d ? this : null;
        }

        /// <summary>기물 하나가 맞은 피해를 그 기물부터 깎는다.</summary>
        /// <param name="part">맞은 기물</param>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public void Strike(RunnerPart part, DamageContext context)
        {
            bool direct = !context.IsStatus && context.Attacker != null;
            if (direct && context.HitWeight > 0 && part == taunter) tauntLeft--;
            if (part.TryBlock(direct)) return;
            if (direct && UnityEngine.Random.value < part.Part.Traits.Sum(ETrait.Reflect))
            {
                OnReflected?.Invoke(part, context);
                return;
            }
            if ((context.Attacker is RunnerTurret || context.Attacker is RunnerEscort) && UnityEngine.Random.value < part.Part.Evasion)
            {
                OnEvaded?.Invoke(part);
                return;
            }
            strikeRate = GetPoisonRate(part);
            Hit(part, context);
            strikeRate = 1d;
        }

        /// <summary>독이 많이 쌓인 기물이 상대의 동작으로 더 받을 피해 배율을 구한다.</summary>
        /// <param name="part">맞은 기물</param>
        /// <returns>받는 피해 배율</returns>
        private static double GetPoisonRate(RunnerPart part)
        {
            WagonLayout rival = part.Part.Layout?.Rival;
            if (rival == null) return 1d;
            int stacks = part.Status.Stacks(EStatus.Poison);
            double bonus = 0d;
            foreach (PlacedPart giver in rival.Placed) if (!giver.IsBroken && giver.Traits.Has(ETrait.PoisonFrailty) && stacks >= giver.Traits.Limit(ETrait.PoisonFrailty)) bonus += giver.Traits.Sum(ETrait.PoisonFrailty);
            return 1d + bonus;
        }

        /// <summary>남은 기물을 다친 것부터 차례로 회복한다 (흡혈).</summary>
        /// <param name="amount">회복할 양</param>
        /// <returns>실제로 회복한 양</returns>
        public double Heal(double amount)
        {
            double total = 0d;
            foreach (RunnerPart part in parts)
            {
                if (amount <= 0d) break;
                if (part.Hp <= 0d || part.Hp >= part.MaxHp) continue;
                double before = part.Hp;
                part.Heal(Math.Min(amount, part.MaxHp - part.Hp));
                double healed = part.Hp - before;
                total += healed;
                amount -= healed;
            }
            return total;
        }

        /// <summary>남은 기물이 대가로 체력을 잃는다 (보호막을 거치지 않고 다른 기물로 넘치지 않는다).</summary>
        /// <param name="part">잃을 기물</param>
        /// <param name="amount">잃을 양</param>
        public void Drain(RunnerPart part, double amount)
        {
            if (IsDead || part.Hp <= 0d || amount <= 0d) return;
            double lost = Math.Min(part.Hp, amount);
            draining = true;
            Hit(part, new DamageContext(lost, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, null, true));
            draining = false;
            OnDrained?.Invoke(part, lost);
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
            piercing = context.Attacker is IPartAttacker pierce && pierce.Part.Traits.Has(ETrait.ArmorPierce);
            hitLabel = $"{DescribeAttacker(context.Attacker)} → {part.Part.Data.DisplayName}";
            TakeDamage(context);
            hitLabel = null;
            piercing = false;
            struck = previous;
        }

        /// <summary>최근 피해를 남겨 두고 마차가 부서지면 콘솔에 적는다 (갑자기 지는 원인을 찾을 때 쓴다).</summary>
        /// <param name="line">피해 한 줄</param>
        private void Remember(string line)
        {
            recentHits.Enqueue($"[{Time.timeSinceLevelLoad:0.0}s] {line}");
            while (recentHits.Count > DEATH_LOG_SIZE) recentHits.Dequeue();
        }

        /// <summary>부서진 마차의 최근 피해를 콘솔에 적는다.</summary>
        private void LogDeath()
        {
            Debug.Log($"[요새 파괴] {(frontSide > 0f ? "우리" : "적")} 마차, 남은 차체 {chassisHp:0.#}\n{string.Join("\n", recentHits)}");
            recentHits.Clear();
        }

        /// <summary>공격자를 짧게 쓴다.</summary>
        /// <param name="attacker">공격자</param>
        /// <returns>예: "화살탑", 모르면 "효과"</returns>
        private static string DescribeAttacker(object attacker)
        {
            if (attacker is IPartAttacker part) return part.Part.Data.DisplayName;
            if (attacker is PlacedPart placed) return placed.Data.DisplayName;
            return "효과";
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

        public IReadOnlyList<RunnerPart> Parts => parts;   // 판자를 뺀 기물의 몸

        /// <summary>그 기물의 몸을 찾는다.</summary>
        /// <param name="part">기물</param>
        /// <returns>몸, 없으면 null</returns>
        public RunnerPart FindPart(PlacedPart part)
        {
            foreach (RunnerPart body in parts) if (body.Part == part) return body;
            return null;
        }

        /// <summary>상대 포탑이 먼저 노릴 상태이상이 걸린 남은 기물을 찾는다.</summary>
        /// <returns>기물, 없으면 null</returns>
        public RunnerPart FindTargeted()
        {
            foreach (RunnerPart part in parts) if (part.Hp > 0d && part.Status.HasFlag(EStatusFlag.Targeted)) return part;
            return null;
        }

        /// <summary>부서진 기물에 걸려 있던 옮겨 가는 상태이상을 기준으로 고른 다음 기물에 다시 건다.</summary>
        /// <param name="broken">부서진 기물</param>
        public void MoveStatuses(RunnerPart broken)
        {
            foreach ((StatusData data, object source, int _) in broken.Status.LastCleared)
            {
                if (!data.MoveOnBreak) continue;
                RunnerPart next = Pick(data.MovePick);
                if (next != null) next.Status.TryAdd(data.Type, 0d, source);
            }
        }

        /// <summary>기준으로 남은 기물 하나를 고른다.</summary>
        /// <param name="pick">고르는 기준</param>
        /// <returns>기물, 없으면 null</returns>
        public RunnerPart Pick(EPick pick)
        {
            if (pick == EPick.Weakest) return GetWeakest();
            RunnerPart best = null;
            List<RunnerPart> left = parts.FindAll(part => part.Hp > 0d);
            if (pick == EPick.Random) return left.Count > 0 ? left[UnityEngine.Random.Range(0, left.Count)] : null;
            foreach (RunnerPart part in left) if (best == null || part.Part.Data.Price > best.Part.Data.Price) best = part;
            return best;
        }

        /// <summary>남은 기물 중 체력이 가장 낮은 것을 찾는다.</summary>
        /// <returns>기물, 없으면 null</returns>
        public RunnerPart GetWeakest()
        {
            RunnerPart weakest = null;
            foreach (RunnerPart part in parts) if (part.Hp > 0d && (weakest == null || part.Hp < weakest.Hp)) weakest = part;
            return weakest;
        }

        /// <summary>상대에게서 가장 먼 줄의 남은 기물을 찾는다.</summary>
        /// <returns>뒷줄 기물, 없으면 차체</returns>
        public ITargetable GetBackTarget()
        {
            RunnerPart back = null;
            foreach (RunnerPart part in parts) if (part.Hp > 0d && (back == null || part.Position.x * frontSide < back.Position.x * frontSide)) back = part;
            return back != null ? back : GetTarget(Position);
        }

        /// <summary>상대 쪽 맨 앞줄에 남은 기물을 모두 찾는다.</summary>
        /// <returns>앞줄 기물</returns>
        public List<RunnerPart> GetFrontRow()
        {
            List<RunnerPart> row = new List<RunnerPart>();
            RunnerPart front = FindFront(Position);
            if (front == null) return row;
            float edge = GetEdge(front);
            foreach (RunnerPart part in parts) if (part.Hp > 0d && GetEdge(part) >= edge - ROW_TOLERANCE) row.Add(part);
            return row;
        }

        /// <summary>그 기물과 좌우로 한 줄에 겹치는 다른 남은 기물을 찾는다.</summary>
        /// <param name="origin">맞은 기물</param>
        /// <returns>같은 줄 기물 (자신 제외)</returns>
        public List<RunnerPart> GetLine(RunnerPart origin)
        {
            return parts.FindAll(part => part != origin && part.Hp > 0d && Mathf.Abs(part.Position.z - origin.Position.z) < part.HalfDepth + origin.HalfDepth - ROW_TOLERANCE);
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
                Remember($"함께 닳음 최대 체력의 {amount / MaxHp * 100d:0.#}%");
                WearAll(amount / MaxHp);
                if (IsDead) LogDeath();
                return;
            }
            Remember($"{hitLabel ?? "효과"} 피해 {amount:0.#}{(piercing ? " (철갑)" : string.Empty)}");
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
                if (part == null) break;
                amount = part.Absorb(amount, draining || piercing);
                if (!part.Part.IsBroken) break;
                BrokeStruck |= part == struck;
                RefreshExposure();
                OnPartBroken?.Invoke(part);
                if (draining || !piercing) break;   // 넘친 피해는 철갑 공격만 뒤 기물로 이어진다
                part = FindFront(Position);
            }
            SyncHp();
            if (IsDead) LogDeath();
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

        /// <summary>맞는 순서에 맞춰 기물과 차체의 판정을 켜고 끈다.</summary>
        private void RefreshExposure()
        {
            foreach (RunnerPart part in parts) part.SetExposed(part.Hp > 0d);
            if (chassisBody != null) chassisBody.enabled = !parts.Exists(part => part.Hp > 0d) && chassisHp > 0d;
        }

        /// <summary>남은 기물 중 상대 쪽으로 가장 나온 줄에서 가장 가까운 것을 찾는다.</summary>
        /// <param name="from">거리를 잴 위치</param>
        /// <returns>맨 앞 기물, 없으면 null</returns>
        private RunnerPart FindFront(Vector3 from)
        {
            RunnerPart front = null;
            float bestEdge = float.MinValue;
            float bestDistance = float.MaxValue;
            foreach (RunnerPart part in parts)
            {
                if (part.Hp <= 0d) continue;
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
        /// <param name="amount">회복한 양</param>
        private void HandlePartHealed(RunnerPart part, double amount)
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
    }
}
