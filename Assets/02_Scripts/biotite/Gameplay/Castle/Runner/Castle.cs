using System;
using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 진영 하나의 성: 성벽으로 적 병사의 공격을 받고, 놓인 기물의 스탯과 방어 효과를 부대에 주며, 회복·보호막·대가를 부대의 체력으로 옮긴다 (성벽은 CastleWall, 부대 체력은 ArmyHealth, 기물 찾기는 PartLineup이 맡는다)
    public class Castle : Entity
    {
        private const double MAX_EVASION = 0.4d;   // 기물들이 병사에게 주는 회피의 최대
        private const double MAX_REFLECT = 0.4d;   // 기물들이 병사에게 주는 반사 확률의 최대

        public PartLineup Lineup { get; } = new PartLineup();   // 판자를 뺀 기물의 몸
        public double HpScale { get; set; } = 1d;            // 성벽과 병사의 최대 체력에 곱할 판 배율
        public double Haste { get; set; } = 1d;              // 대결이 길어질수록 커지는 기물의 속도 배율, 처음에는 1이다

        private readonly CastleWall castleWall = new CastleWall();
        private IReadOnlyList<WallSpot> wallSpots = Array.Empty<WallSpot>();   // 적 병사가 노릴 성벽 앞면의 지점
        public double BaseHp { get; set; } = 1d;             // 기물이 없을 때 성벽의 체력
        public override double Hp => castleWall.Hp;          // 성벽의 남은 체력, 0이면 대결이 끝난다
        public override double MaxHp => castleWall.MaxHp;
        private double shownHp;             // 마지막으로 알린 체력
        public event Action OnRefilled;     // 대결 전으로 되돌림
        public event Action OnHpChanged;    // 성벽 체력이 바뀜

        private readonly ArmyHealth armyHealth = new ArmyHealth();
        public double ArmyHp => armyHealth.StartHp;          // 대결을 시작할 때 부대의 체력 합, %로 회복하거나 잃는 양의 기준
        public double Shield => armyHealth.Shield;           // 우리 병사의 보호막 합

        private DuelEventQueue duelEventQueue;   // 회복하고 잃은 것을 알릴 사건 줄
        public EDuelSide Side { get; private set; }   // 대결에서 맡은 진영
        public Vector3 Forward => Vector3.right * Lineup.FrontSide;   // 상대가 있는 방향

        [SerializeField] private Transform targetPoint;   // 성 전체의 숫자를 띄울 곳, 비우면 성 중심
        public override Transform TargetPoint => targetPoint != null ? targetPoint : transform;

        public Vector3 FrontEdge => Position + Forward * RoyalWall.HALF;   // 성문 앞, 지상군이 나오는 자리 (땅 높이)

        // 기물들이 병사에게 주는 방어 (병사가 맞을 때 읽는다)
        public double Evasion { get; private set; }         // 병사의 회피에 더할 확률
        public double ReflectChance { get; private set; }   // 직접 공격을 막고 돌려줄 확률
        public double DamageCap { get; private set; }       // 병사가 한 번에 받는 피해의 최대, 0이면 제한 없음
        public double Thorns { get; private set; }          // 병사를 때린 적 병사에게 주는 피해
        public double ShieldThorns { get; private set; }    // 맞은 병사에게 보호막이 있으면 더할 가시
        public PlacedPart ThornsPart { get; private set; }  // 가시 피해를 자기 몫으로 셀 기물

        private readonly HealDraft healDraft = new HealDraft();     // 이번 회복, 회복할 때마다 다시 적는다

        private bool isRegenerating;

        private static readonly EStatType[] GrowthTypes = { EStatType.Damage, EStatType.CritChance, EStatType.CritDamage };   // 포탑·병사에 전파하는 스탯
        private readonly Dictionary<EStatType, double> startValues = new Dictionary<EStatType, double>();   // 대결을 시작할 때 값
        private readonly object boostSource = new object();   // 이번 대결의 강화가 건 스탯의 출처

        #region 준비와 스탯

        /// <summary>성 스탯으로 초기화한다.</summary>
        /// <param name="data">성 데이터</param>
        public void Init(CastleData data)
        {
            InitStats(data.Stats);
            startValues.Clear();
            foreach (EStatType type in GrowthTypes) startValues[type] = Stats.GetValue(type);
            SetParts(new List<PartBody>());
            Refill(0d);
        }

        /// <summary>대결에서 맡을 진영과 사건을 넣을 줄을 정하고, 성벽이 10% 줄 때마다 알리게 잇는다 (한 번만 부른다).</summary>
        /// <param name="duelEventQueue">사건 줄</param>
        /// <param name="side">맡은 진영</param>
        public void JoinDuel(DuelEventQueue duelEventQueue, EDuelSide side)
        {
            this.duelEventQueue = duelEventQueue;
            Side = side;
            castleWall.OnStepped += () => duelEventQueue.Enqueue(new DuelEvent(ETrigger.HpStep, side, null, Position));
        }

        /// <summary>적 병사가 노릴 성벽의 지점을 바꾼다.</summary>
        /// <param name="spots">성벽 앞면의 지점</param>
        public void SetWall(IReadOnlyList<WallSpot> spots)
        {
            wallSpots = spots;
        }

        /// <summary>판자를 뺀 기물의 몸을 바꾼다.</summary>
        /// <param name="bodies">기물의 몸</param>
        public void SetParts(IReadOnlyList<PartBody> bodies)
        {
            Lineup.Set(bodies);
        }

        /// <summary>체력을 셀 부대를 바꾼다.</summary>
        /// <param name="army">이 성의 부대</param>
        public void SetArmy(UnitArmy army)
        {
            armyHealth.SetArmy(army);
        }

        /// <summary>대결 전으로 되돌린다: 성벽을 채우고, 부대가 가질 체력을 적고 보호막을 비운다.</summary>
        /// <param name="expectedHp">부대의 예상 체력 합</param>
        public void Refill(double expectedHp)
        {
            RefreshDefence();
            castleWall.Refill(SumWallHp());
            armyHealth.Refill(expectedHp);
            OnRefilled?.Invoke();
            NotifyHp();
        }

        /// <summary>이번 대결의 강화를 성에 다시 걸고 방어 값과 성벽의 최대 체력을 다시 센다.</summary>
        /// <param name="boosts">성에 걸 강화</param>
        public void RefreshStats(IReadOnlyList<StatModifier> boosts)
        {
            Stats.RemoveModifier(boostSource);
            foreach (StatModifier boost in boosts) Stats.AddModifier(boost, boostSource);
            RefreshDefence();
            castleWall.Resize(SumWallHp());
        }

        /// <summary>기물들의 회피·반사·가시·피해 한도를 모은다.</summary>
        private void RefreshDefence()
        {
            double evasion = 0d;
            double reflect = 0d;
            double cap = 0d;
            double thorns = 0d;
            double shieldThorns = 0d;
            double most = 0d;
            ThornsPart = null;
            foreach (PartBody body in Lineup.All)
            {
                EffectAccount account = body.EffectAccount;
                evasion += account.Evasion;
                reflect += account.Get(EStatType.ReflectChance);
                double limit = account.Get(EStatType.DamageCap);
                if (limit > 0d) cap = cap > 0d ? Math.Min(cap, limit) : limit;
                double own = account.Thorns + account.Get(EStatType.ShieldThorns);
                thorns += account.Thorns;
                shieldThorns += account.Get(EStatType.ShieldThorns);
                if (own <= most) continue;
                most = own;
                ThornsPart = body.Part;
            }
            Evasion = Math.Min(MAX_EVASION, evasion);
            ReflectChance = Math.Min(MAX_REFLECT, reflect);
            DamageCap = cap;
            Thorns = thorns;
            ShieldThorns = shieldThorns;
        }

        /// <summary>싸우는 동안 회복할지 정한다.</summary>
        /// <param name="isOn">회복할지</param>
        public void SetRegenerating(bool isOn)
        {
            isRegenerating = isOn;
        }

        /// <summary>성벽의 기본 체력에 기물들이 더하는 체력을 모은다.</summary>
        /// <returns>성벽의 최대 체력</returns>
        private double SumWallHp()
        {
            double sum = BaseHp;
            foreach (PartBody body in Lineup.All) sum += body.EffectAccount.MaxHp;
            return sum * HpScale;
        }

        /// <summary>남이 계산한 성벽 체력을 보인다.</summary>
        /// <param name="hp">남은 체력</param>
        /// <param name="maxHp">최대 체력</param>
        public void ShowWall(double hp, double maxHp)
        {
            castleWall.Show(hp, maxHp);
        }

        /// <summary>돌격한 부대의 체력을 기준으로 삼는다.</summary>
        public void Begin()
        {
            armyHealth.Begin();
        }

        /// <summary>시작 때보다 늘어난 피해·치명타 스탯을 모은다.</summary>
        /// <param name="result">모은 스탯을 담을 목록</param>
        public void AppendGrowth(List<StatModifier> result)
        {
            foreach (EStatType type in GrowthTypes)
            {
                double growth = Stats.GetValue(type) - startValues[type];
                if (growth != 0d) result.Add(new StatModifier(type, EStatModType.Flat, growth));
            }
        }

        #endregion

        #region 회복과 보호막

        /// <summary>싸우는 동안 병사들의 체력을 채운다.</summary>
        private void Update()
        {
            if (isRegenerating) armyHealth.Fill(Stats.GetValue(EStatType.HpRegen) * Time.deltaTime);
            NotifyHp();
        }

        /// <summary>성벽 체력이 바뀌었으면 알린다.</summary>
        private void NotifyHp()
        {
            if (Hp == shownHp) return;
            shownHp = Hp;
            OnHpChanged?.Invoke();
        }

        /// <summary>기물의 효과로 우리 병사들의 체력을 회복하고, 넘친 만큼은 보호막으로 바꾼다.</summary>
        /// <param name="body">회복시킨 기물</param>
        /// <param name="amount">회복할 양</param>
        /// <returns>실제로 회복한 양</returns>
        public double Heal(PartBody body, double amount)
        {
            healDraft.Reset(body);
            body.EffectAccount.ModifyHeal(healDraft);
            double healed = armyHealth.Fill(amount);
            if (healed > 0d) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Restored, Side, body.Part, body.Position, null, healed));
            AddShield(body, Math.Min(amount - healed, healDraft.ShieldLimit - Shield));
            return healed;
        }

        /// <summary>기물의 효과로 우리 병사들에게 보호막을 나눠 준다.</summary>
        /// <param name="body">보호막을 준 기물</param>
        /// <param name="amount">보호막 양</param>
        public void AddShield(PartBody body, double amount)
        {
            double added = armyHealth.AddShield(amount);
            if (added > 0d) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Shielded, Side, body.Part, body.Position, null, added));
        }

        /// <summary>우리 병사들의 보호막을 뺀다.</summary>
        /// <param name="amount">뺄 양</param>
        /// <returns>실제로 뺀 양</returns>
        public double TakeShield(double amount)
        {
            return armyHealth.TakeShield(amount);
        }

        /// <summary>기물 효과의 대가로 우리 병사들의 체력을 나눠 깎는다.</summary>
        /// <param name="body">대가를 치르는 기물</param>
        /// <param name="amount">잃을 체력</param>
        public void Pay(PartBody body, double amount)
        {
            double lost = armyHealth.Pay(amount);
            if (lost > 0d) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Drained, Side, body.Part, body.Position, null, lost));
        }

        #endregion

        /// <summary>전투원 가운데 성을 찾는다.</summary>
        /// <param name="entities">한 진영의 전투원</param>
        /// <returns>성, 없으면 null</returns>
        public static Castle Find(IReadOnlyList<Entity> entities)
        {
            foreach (Entity entity in entities) if (entity is Castle castle) return castle;
            return null;
        }

        #region 성벽

        /// <summary>성벽은 병사의 공격에만 깎인다 (포탑과 능력의 폭발은 병사만 맞힌다).</summary>
        /// <param name="context">피해 정보</param>
        public override void TakeDamage(DamageContext context)
        {
            if (context.Attacker is Unit) base.TakeDamage(context);
        }

        /// <summary>성벽의 체력을 깎는다.</summary>
        /// <param name="amount">받은 피해</param>
        protected override void ApplyDamage(double amount)
        {
            castleWall.Lose(amount);
        }

        /// <summary>성벽 앞면에서 가장 가까운 지점을 찾는다.</summary>
        /// <param name="from">찾는 자리</param>
        /// <returns>지점, 성벽이 부서졌거나 없으면 null</returns>
        public WallSpot FindWallSpot(Vector3 from)
        {
            if (!IsTargetable) return null;
            WallSpot nearest = null;
            float nearestSqr = float.PositiveInfinity;
            foreach (WallSpot spot in wallSpots)
            {
                float sqr = (spot.Position - from).sqrMagnitude;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = spot;
            }
            return nearest;
        }

        /// <summary>성벽 안의 자리면 앞면으로 밀어낸다.</summary>
        /// <param name="position">확인할 자리</param>
        /// <returns>성벽 밖의 자리</returns>
        public Vector3 KeepOutside(Vector3 position)
        {
            Vector3 offset = position - Position;
            bool isInside = Mathf.Abs(offset.x) < RoyalWall.HALF && Mathf.Abs(offset.z) < RoyalWall.HALF;
            if (isInside) position.x = FrontEdge.x;
            return position;
        }

        #endregion
    }
}
