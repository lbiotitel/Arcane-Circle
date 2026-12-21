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
        public float DeckHeight => Position.y + deckTop;   // 서 있을 때 갑판의 월드 높이
        private Rect ground;     // 다리·바퀴까지 두른 땅 자리 (x는 좌우, y는 앞뒤, 마차 로컬 m)
        private bool regenerating;

        private readonly List<PartBody> parts = new List<PartBody>();
        private PartBody struck;       // 이번 피해를 직접 맞은 기물
        private bool draining;           // 보호막을 거치지 않고 체력을 잃는 중인지
        private bool piercing;           // 이번 피해가 보호막을 무시하고 뒤 기물로 넘치는지

        private const int DEATH_LOG_SIZE = 5;   // 부서질 때 남길 최근 피해 수
        private readonly Queue<string> recentHits = new Queue<string>();
        private string hitLabel;   // 지금 받는 피해의 공격자 → 맞은 기물
        private bool wearing;            // 오래 끈 대결이라 요새 전체가 닳는 중인지
        private readonly Hit hit = new Hit();   // 이번 피해, 기물이 맞을 때마다 다시 적는다
        public PartBody Struck => struck;   // 피해 알림 중에만 값이 있다
        public bool BrokeStruck { get; private set; }   // 이번 피해로 맞은 기물이 부서졌는지, 피해 알림 중에만 쓴다
        protected override double DamageTakenRate => draining || wearing ? 1d : DamageScale * (struck != null ? hit.Rate * struck.Stats.GetValue(EStatType.DamageTaken) : 1d);
        public double DamageScale { get; set; } = 1d;   // 대결이 길어질수록 커지는 받는 피해 배율

        private PartBody taunter;   // 적의 공격을 끌어오는 기물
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

        public event Action<PartBody> OnPartBroken;   // 기물 체력이 0이 됨
        public event Action OnRepaired;                 // 기물을 모두 고치고 체력을 가득 채움
        public event Action OnShieldChanged;            // 보호막 합이 바뀜
        public event Action<PartBody, DamageContext> OnReflected;   // 기물이 피해를 막고 돌려줌

        private DuelEvents events;   // 피하고 나눠 받고 잃은 것을 알릴 사건 줄
        public EDuelSide Side { get; private set; }   // 대결에서 맡은 진영

        /// <summary>대결에서 맡은 진영과 사건을 넣을 줄을 받는다.</summary>
        /// <param name="duelEvents">대결의 사건 줄</param>
        /// <param name="side">진영</param>
        public void JoinDuel(DuelEvents duelEvents, EDuelSide side)
        {
            events = duelEvents;
            Side = side;
        }

        /// <summary>마차 데이터로 스탯을 만들고 체력을 가득 채운다.</summary>
        /// <param name="data">마차 데이터</param>
        public void Init(WagonData data)
        {
            InitStats(data.Stats);
            chassisBase = data.Stats.GetBaseValue(EStatType.MaxHp);
            startValues.Clear();
            foreach (EStatType type in GrowthTypes) startValues[type] = Stats.GetValue(type);
            SetParts(new List<PartBody>());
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
        public void SetParts(IReadOnlyList<PartBody> bodies)
        {
            foreach (PartBody body in parts)
            {
                body.OnHpChanged -= HandlePartHealed;
                body.OnShieldChanged -= HandleShieldChanged;
            }
            parts.Clear();
            parts.AddRange(bodies);
            foreach (PartBody body in parts)
            {
                body.OnHpChanged += HandlePartHealed;
                body.OnShieldChanged += HandleShieldChanged;
            }
        }

        /// <summary>기물을 모두 고치고, 최대 체력을 기물과 차체의 기본 체력 비율대로 나눠 가득 채운다.</summary>
        public void Refill()
        {
            Stats.RemoveModifier(duelHpSource);
            foreach (PartBody body in parts) body.Part.Duel.IsBroken = false;
            if (parts.Count > 0) parts[0].Part.Layout?.RefreshRules();   // 부서져 멈췄던 규칙을 되살린다
            partHpSum = 0d;
            foreach (PartBody body in parts) partHpSum += body.Part.MaxHp;
            double total = chassisBase + partHpSum;
            hpScale = total > 0d ? MaxHp / total : 0d;
            chassisMax = chassisBase * hpScale;
            chassisHp = chassisMax;
            foreach (PartBody body in parts) body.Repair(body.Part.MaxHp * hpScale);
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
            PartBody front = FindFront(from);
            if (front != null) return front;
            return chassisHp > 0d ? this : null;
        }

        /// <summary>기물 하나가 맞은 피해를 그 기물부터 깎는다.</summary>
        /// <param name="body">맞은 기물</param>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public void Strike(PartBody body, DamageContext context)
        {
            bool direct = !context.IsStatus && context.Attacker != null;
            if (direct && context.HitWeight > 0 && body == taunter) tauntLeft--;
            if (body.IsInvincible) return;
            if (direct && UnityEngine.Random.value < body.Part.Rules.Get(EStatType.ReflectChance))
            {
                OnReflected?.Invoke(body, context);
                return;
            }
            if ((context.Attacker is Turret || context.Attacker is Unit) && UnityEngine.Random.value < body.Part.Rules.Evasion)
            {
                events.Raise(new DuelEvent(ETrigger.Evaded, Side, body.Part, body.Position));
                return;
            }
            hit.Begin(body);
            body.Part.Rules.ModifyHit(hit);
            TakeHit(body, context);
        }

        /// <summary>남은 기물을 다친 것부터 차례로 회복한다 (흡혈).</summary>
        /// <param name="amount">회복할 양</param>
        /// <returns>실제로 회복한 양</returns>
        public double Heal(double amount)
        {
            double total = 0d;
            foreach (PartBody body in parts)
            {
                if (amount <= 0d) break;
                if (body.Hp <= 0d || body.Hp >= body.MaxHp) continue;
                double before = body.Hp;
                body.Heal(Math.Min(amount, body.MaxHp - body.Hp));
                double healed = body.Hp - before;
                total += healed;
                amount -= healed;
            }
            return total;
        }

        /// <summary>남은 기물이 대가로 체력을 잃는다 (보호막을 거치지 않고 다른 기물로 넘치지 않는다).</summary>
        /// <param name="body">잃을 기물</param>
        /// <param name="amount">잃을 양</param>
        public void Drain(PartBody body, double amount)
        {
            if (IsDead || body.Hp <= 0d || amount <= 0d) return;
            double lost = Math.Min(body.Hp, amount);
            draining = true;
            TakeHit(body, new DamageContext(lost, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, null, true));
            draining = false;
            events.Raise(new DuelEvent(ETrigger.Drained, Side, body.Part, body.Position, null, lost));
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
            foreach (PartBody body in parts)
            {
                if (body.Hp <= 0d) continue;
                body.Absorb(body.MaxHp * ratio, true);
                if (body.Part.Duel.IsBroken) OnPartBroken?.Invoke(body);
            }
            RefreshExposure();
            SyncHp();
        }

        /// <summary>맞은 기물을 적어 두고 피해를 계산한다.</summary>
        /// <param name="body">맞은 기물</param>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        private void TakeHit(PartBody body, DamageContext context)
        {
            PartBody previous = struck;
            struck = body;
            piercing = context.Attacker is IPartAttacker pierce && pierce.Part.Rules.Get(EStatType.Piercing) > 0d;
            hitLabel = $"{DescribeAttacker(context.Attacker)} → {body.Part.Data.DisplayName}";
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
        /// <param name="body">맞은 기물</param>
        /// <param name="amount">받을 피해</param>
        /// <returns>맞은 기물이 받을 피해</returns>
        private double Guard(PartBody body, double amount)
        {
            double cap = body.Part.Rules.Get(EStatType.DamageCap);
            if (cap > 0d) amount = Math.Min(amount, cap);
            PartBody guard = hit.Guardian != null ? FindPart(hit.Guardian) : null;
            if (guard == null || guard.Hp <= 0d) return amount;
            double shared = amount * Math.Min(1d, hit.GuardRatio);
            double left = guard.Absorb(shared);
            events.Raise(new DuelEvent(ETrigger.DamageShared, Side, guard.Part, guard.Position, null, shared - left));
            if (guard.Part.Duel.IsBroken)
            {
                RefreshExposure();
                OnPartBroken?.Invoke(guard);
            }
            return amount - shared + left;
        }

        /// <summary>적의 다음 공격 몇 번을 그 기물로 끌어온다.</summary>
        /// <param name="body">끌어올 기물</param>
        /// <param name="count">공격 수</param>
        public void Taunt(PartBody body, int count)
        {
            taunter = body;
            tauntLeft = count;
        }

        public IReadOnlyList<PartBody> Parts => parts;   // 판자를 뺀 기물의 몸

        /// <summary>그 기물의 몸을 찾는다.</summary>
        /// <param name="part">기물</param>
        /// <returns>몸, 없으면 null</returns>
        public PartBody FindPart(PlacedPart part)
        {
            foreach (PartBody body in parts) if (body.Part == part) return body;
            return null;
        }

        /// <summary>상대 포탑이 먼저 노릴 상태이상이 걸린 남은 기물을 찾는다.</summary>
        /// <returns>기물, 없으면 null</returns>
        public PartBody FindTargeted()
        {
            foreach (PartBody body in parts) if (body.Hp > 0d && body.Status.HasFlag(EStatusFlag.Targeted)) return body;
            return null;
        }

        /// <summary>부서진 기물에 걸려 있던 옮겨 가는 상태이상을 기준으로 고른 다음 기물에 다시 건다.</summary>
        /// <param name="broken">부서진 기물</param>
        public void MoveStatuses(PartBody broken)
        {
            foreach ((StatusData data, object source, int _) in broken.Status.LastCleared)
            {
                if (!data.MoveOnBreak) continue;
                PartBody next = Pick(data.MovePick);
                if (next != null) next.Status.TryAdd(data.Type, 0d, source);
            }
        }

        /// <summary>기준으로 남은 기물 하나를 고른다.</summary>
        /// <param name="pick">고르는 기준</param>
        /// <returns>기물, 없으면 null</returns>
        public PartBody Pick(EPick pick)
        {
            if (pick == EPick.Weakest) return GetWeakest();
            PartBody best = null;
            List<PartBody> left = parts.FindAll(body => body.Hp > 0d);
            if (pick == EPick.Random) return left.Count > 0 ? left[UnityEngine.Random.Range(0, left.Count)] : null;
            foreach (PartBody body in left) if (best == null || body.Part.Data.Price > best.Part.Data.Price) best = body;
            return best;
        }

        /// <summary>남은 기물 중 체력이 가장 낮은 것을 찾는다.</summary>
        /// <returns>기물, 없으면 null</returns>
        public PartBody GetWeakest()
        {
            PartBody weakest = null;
            foreach (PartBody body in parts) if (body.Hp > 0d && (weakest == null || body.Hp < weakest.Hp)) weakest = body;
            return weakest;
        }

        /// <summary>조준에 맞는 대상을 찾는다.</summary>
        /// <param name="aim">노릴 대상</param>
        /// <returns>노릴 기물이나 차체, 따로 노리는 것이 없으면 null</returns>
        public ITargetable FindAimed(EAim aim)
        {
            if (aim.HasFlag(EAim.BackRow)) return GetBackTarget();
            return aim.HasFlag(EAim.Weakest) ? GetWeakest() : null;
        }

        /// <summary>상대에게서 가장 먼 줄의 남은 기물을 찾는다.</summary>
        /// <returns>뒷줄 기물, 없으면 차체</returns>
        public ITargetable GetBackTarget()
        {
            PartBody back = null;
            foreach (PartBody body in parts) if (body.Hp > 0d && (back == null || body.Position.x * frontSide < back.Position.x * frontSide)) back = body;
            return back != null ? back : GetTarget(Position);
        }

        /// <summary>상대 쪽 맨 앞줄에 남은 기물을 모두 찾는다.</summary>
        /// <returns>앞줄 기물</returns>
        public List<PartBody> GetFrontRow()
        {
            List<PartBody> row = new List<PartBody>();
            PartBody front = FindFront(Position);
            if (front == null) return row;
            float edge = GetEdge(front);
            foreach (PartBody body in parts) if (body.Hp > 0d && GetEdge(body) >= edge - ROW_TOLERANCE) row.Add(body);
            return row;
        }

        /// <summary>그 기물과 좌우로 한 줄에 겹치는 다른 남은 기물을 찾는다.</summary>
        /// <param name="origin">맞은 기물</param>
        /// <returns>같은 줄 기물 (자신 제외)</returns>
        public List<PartBody> GetLine(PartBody origin)
        {
            return parts.FindAll(part => part != origin && part.Hp > 0d && Mathf.Abs(part.Position.z - origin.Position.z) < part.HalfDepth + origin.HalfDepth - ROW_TOLERANCE);
        }

        /// <summary>싸우는 중 바뀐 기물 최대 체력을 몸과 마차 최대 체력에 반영한다.</summary>
        public void RefreshPartHp()
        {
            double sum = 0d;
            foreach (PartBody body in parts)
            {
                body.SetMaxHp(body.Part.MaxHp * hpScale);
                sum += body.Part.MaxHp;
            }
            Stats.RemoveModifier(duelHpSource);
            if (Math.Abs(sum - partHpSum) > 0.001d) Stats.AddModifier(new StatModifier(EStatType.MaxHp, EStatModType.Flat, sum - partHpSum), duelHpSource);
            SyncHp();
        }

        /// <summary>부서진 기물을 되살린다.</summary>
        /// <param name="placed">되살릴 기물</param>
        /// <param name="ratio">되살아날 체력 비율</param>
        /// <returns>되살렸는지</returns>
        public bool TryRevivePart(PlacedPart placed, double ratio)
        {
            PartBody body = parts.Find(item => item.Part == placed);
            if (IsDead || body == null || body.Hp > 0d) return false;
            body.Revive(ratio);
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
            foreach (PartBody body in parts) amount = body.Restore(amount);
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
            PartBody body = struck != null && struck.Hp > 0d ? struck : FindFront(Position);
            if (body == struck && body != null && !draining) amount = Guard(body, amount);
            while (amount > 0d)
            {
                if (body == null && chassisHp > 0d)
                {
                    double taken = Math.Min(chassisHp, amount);
                    chassisHp -= taken;
                    amount -= taken;
                    if (chassisHp <= 0d) RefreshExposure();
                    continue;
                }
                if (body == null) break;
                amount = body.Absorb(amount, draining || piercing);
                if (!body.Part.Duel.IsBroken) break;
                BrokeStruck |= body == struck;
                RefreshExposure();
                OnPartBroken?.Invoke(body);
                if (draining || !piercing) break;   // 넘친 피해는 철갑 공격만 뒤 기물로 이어진다
                body = FindFront(Position);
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
            foreach (PartBody body in parts)
            {
                sum += body.Hp;
                alive |= body.Hp > 0d;
            }
            double difference = alive ? sum - Hp : -MaxHp;
            if (difference > 0d) Stats.Increase(EStatType.Hp, difference);
            else if (difference < 0d) Stats.Decrease(EStatType.Hp, -difference);
        }

        /// <summary>맞는 순서에 맞춰 기물과 차체의 판정을 켜고 끈다.</summary>
        private void RefreshExposure()
        {
            foreach (PartBody body in parts) body.SetExposed(body.Hp > 0d);
            if (chassisBody != null) chassisBody.enabled = !parts.Exists(body => body.Hp > 0d) && chassisHp > 0d;
        }

        /// <summary>남은 기물 중 상대 쪽으로 가장 나온 줄에서 가장 가까운 것을 찾는다.</summary>
        /// <param name="from">거리를 잴 위치</param>
        /// <returns>맨 앞 기물, 없으면 null</returns>
        private PartBody FindFront(Vector3 from)
        {
            PartBody front = null;
            float bestEdge = float.MinValue;
            float bestDistance = float.MaxValue;
            foreach (PartBody body in parts)
            {
                if (body.Hp <= 0d) continue;
                float edge = GetEdge(body);
                float distance = (body.Position - from).sqrMagnitude;
                if (edge < bestEdge - ROW_TOLERANCE || (edge <= bestEdge + ROW_TOLERANCE && distance >= bestDistance)) continue;
                bestEdge = edge;
                bestDistance = distance;
                front = body;
            }
            return front;
        }

        /// <summary>기물이 상대 쪽으로 나온 정도를 구한다.</summary>
        /// <param name="body">기물</param>
        /// <returns>마차 중심에서 상대 쪽 끝까지 거리 (m)</returns>
        private float GetEdge(PartBody body)
        {
            return (body.Position.x - Position.x) * frontSide + body.HalfWidth;
        }

        /// <summary>효과로 회복한 기물이 있으면 체력 합을 맞춘다.</summary>
        /// <param name="body">회복한 기물</param>
        private void HandlePartHealed(PartBody body)
        {
            SyncHp();
        }

        /// <summary>보호막 합을 다시 세고 알린다.</summary>
        /// <param name="body">보호막이 바뀐 기물</param>
        private void HandleShieldChanged(PartBody body)
        {
            Shield = 0d;
            foreach (PartBody item in parts) Shield += item.Shield;
            OnShieldChanged?.Invoke();
        }
    }
}
