using System;
using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CastleSystem
{
    // 한 성의 병사 전부: 막사의 부대를 줄 세웠다가 돌격시키고, 지원군과 능력이 부른 병사를 더하며, 쓰러지면 치우고 알린다
    public class UnitArmy
    {
        private const int MAX_UNITS = 300;            // 한 편이 동시에 가질 수 있는 병사 수, 차면 지원군과 소환이 멈춘다
        private const float SPAWN_SPREAD = 0.3f;      // 나오는 자리를 흩는 반경 (m)
        private const float MIDDLE_GAP = 1.5f;        // 줄을 설 때 전장 가운데에서 비워 둘 거리 (m)
        private const float SUMMON_FRONT = 0.4f;      // 줄 서는 동안 나온 병사가 성 앞에 서는 거리 (m)
        private const float FRONT_DEPTH = 1.5f;       // 가장 앞선 병사에서 이만큼까지를 앞줄로 본다 (m)
        private const float LEAP_BEHIND = 0.8f;       // 적 뒷줄로 갈 때 가장 뒤 병사를 지나치는 거리 (m)
        private const float GUARD_RADIUS = 2.5f;      // 옆 병사의 피해를 대신 받을 수 있는 거리 (m)
        private const float MERGED_SIZE = 2.4f;       // 합쳐진 병사의 크기 배율

        private readonly Unit prefab;
        private readonly Castle castle;                        // 병사가 나오는 성, 자리와 진영을 읽는다
        private readonly PartLineup lineup;                    // 성에 놓인 기물의 몸
        public double HpScale { get; set; } = 1d;              // 병사의 최대 체력에 곱할 판 배율
        private readonly List<Entity> hostiles;              // 상대 진영 전투원, 매혹된 병사가 잠깐 들어간다
        private readonly List<Entity> allies;                // 우리 진영 전투원, 살아 있는 병사를 넣고 뺀다
        private readonly RivalField hostileField;            // 우리 병사가 노릴 상대 진영
        public RivalField HostileField => hostileField;      // 포탑도 같은 곳에서 노릴 병사를 찾는다
        private readonly RivalField allyField;               // 매혹된 우리 병사가 노릴 우리 진영
        private readonly EffectBank effectBank;               // 내보낸 기물의 효과를 꺼낼 은행
        private readonly TriggerEventQueue triggerEventQueue;                  // 병사가 나오고 쓰러진 것을 알릴 사건 줄

        private readonly Formation formation = new Formation();   // 줄지어 나올 부대의 자리
        private readonly List<Formation.Slot> leaving = new List<Formation.Slot>();   // 아직 막사 안에 있는 병사의 자리
        private float leaveTime;     // 부대가 나오기 시작하고 지난 시간 (초)
        private bool isCharging;     // 돌격을 시작했는지, 그 뒤에 나온 병사는 줄 서지 않는다
        public bool IsLinedUp => leaving.Count == 0 && alive.TrueForAll(unit => unit.IsLinedUp);   // 부대가 다 나와 줄을 섰는지

        private readonly List<Unit> alive = new List<Unit>();
        public IReadOnlyList<Unit> Alive => alive;   // 나가 있는 병사 (이번 프레임에 쓰러진 것도 들 수 있다)

        public ArmyHealth Health { get; }                           // 부대의 체력과 보호막
        public ArmyDefence Defence { get; } = new ArmyDefence();    // 기물들이 병사에게 주는 방어

        private const int LOSS_STEPS = 10;   // 병사가 줄어든 것을 알리는 횟수, 시작 병사의 10%마다 한 번
        private int startCount;              // 막사가 내보낸 병사 수
        private readonly Dictionary<PlacedPart, int> squadSizes = new Dictionary<PlacedPart, int>();   // 막사마다 내보낸 병사 수
        private readonly Dictionary<PlacedPart, Unit> mergedUnits = new Dictionary<PlacedPart, Unit>();   // 막사마다 부대를 하나로 합친 병사
        private int lostCount;               // 지금까지 쓰러진 병사 수
        public int LostCount => lostCount;

        public double Rage { get; set; } = 1d;   // 대결이 길어질수록 커지는 병사의 피해 배율, 처음에는 1이다
        private int lossStep;                // 알린 횟수

        // 쓰러진 병사 하나
        public struct Fallen
        {
            public Unit Unit;          // 쓰러진 병사 (곧 사라진다)
            public PlacedPart Part;    // 내보낸 막사
            public Vector3 Position;   // 쓰러진 자리
        }
        private readonly List<Fallen> fallens = new List<Fallen>();   // 되살릴 수 있는 쓰러진 병사, 되살아났던 병사와 큰 병사는 뺀다

        private readonly List<StatModifier> stats = new List<StatModifier>();   // 병사 하나에 걸 스탯

        public event Action<Entity, DamageResult> OnUnitDamaged;   // 병사가 맞음

        #region 준비

        /// <summary>병사를 만들 프리팹과 두 진영을 받아 만든다.</summary>
        /// <param name="prefab">병사 프리팹</param>
        /// <param name="castle">병사가 나오는 성</param>
        /// <param name="lineup">성에 놓인 기물의 몸</param>
        /// <param name="hostiles">상대 진영 전투원</param>
        /// <param name="allies">우리 진영 전투원</param>
        /// <param name="effectBank">효과 은행</param>
        /// <param name="triggerEventQueue">대결의 사건 줄</param>
        public UnitArmy(Unit prefab, Castle castle, PartLineup lineup, List<Entity> hostiles, List<Entity> allies, EffectBank effectBank, TriggerEventQueue triggerEventQueue)
        {
            this.prefab = prefab;
            this.castle = castle;
            this.lineup = lineup;
            this.hostiles = hostiles;
            this.allies = allies;
            hostileField = new RivalField(hostiles);
            allyField = new RivalField(allies);
            this.effectBank = effectBank;
            this.triggerEventQueue = triggerEventQueue;
            Health = new ArmyHealth(this);
        }

        /// <summary>대결 전으로 되돌린다: 기물의 방어 값을 다시 모으고 부대가 가질 체력을 적는다.</summary>
        public void Refill()
        {
            Defence.Refresh(lineup.All);
            Health.Refill(ExpectHp());
        }

        /// <summary>대결을 시작하면 부대가 가질 체력을 셈한다, 막사가 없으면 0이다.</summary>
        /// <returns>병사들의 체력 합</returns>
        private double ExpectHp()
        {
            double sum = 0d;
            foreach (PartBody body in lineup.All) if (body.PartAction is Barracks barracks) sum += barracks.ExpectedHp;
            return sum * HpScale;
        }

        #endregion

        #region 줄 세우고 돌격하기

        /// <summary>막사의 부대를 줄지어 나올 부대에 넣는다.</summary>
        /// <param name="owner">부른 막사</param>
        /// <param name="data">병사 데이터</param>
        /// <param name="bonuses">막사가 병사에게 주는 보너스</param>
        /// <param name="count">병사 수</param>
        public void AddSquad(PlacedPart owner, UnitData data, StatContainer bonuses, int count)
        {
            squadSizes[owner] = count;
            formation.Add(new Formation.Squad { Part = owner, UnitData = data, Bonuses = bonuses, Count = count });
        }

        /// <summary>받아 둔 부대의 줄 자리와 나올 차례를 정하고 내보내기 시작한다.</summary>
        public void Muster()
        {
            leaving.AddRange(formation.Arrange(castle.FrontEdge, castle.Forward, FindRoom()));
            leaveTime = 0f;
            startCount = leaving.Count;
        }

        /// <summary>부대가 줄을 설 수 있는 길이를 구한다: 상대 성까지 거리의 절반에서 가운데를 비운다.</summary>
        /// <returns>길이 (m), 상대 성이 없으면 끝없음</returns>
        private float FindRoom()
        {
            Castle hostile = Castle.Find(hostiles);
            return hostile != null ? Mathf.Abs(hostile.FrontEdge.x - castle.FrontEdge.x) * 0.5f - MIDDLE_GAP : float.PositiveInfinity;
        }

        /// <summary>나올 차례가 된 병사를 내보낸다.</summary>
        private void ReleaseSquads()
        {
            leaveTime += Time.deltaTime;
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                if (leaveTime < leaving[i].Delay) continue;
                Release(leaving[i]);
                leaving.RemoveAt(i);
            }
        }

        /// <summary>병사 하나를 내보내 줄 자리로 뛰게 한다 (덩치가 클수록 천천히 나온다).</summary>
        /// <param name="slot">설 자리</param>
        private void Release(Formation.Slot slot)
        {
            UnitData data = slot.Squad.UnitData;
            UnitMover mover = CreateUnit(data.Move, FindDoor(slot.Squad.Part, data), Quaternion.LookRotation(castle.Forward), out Unit unit);
            if (!isCharging) mover.LineUp(slot.Position, castle.Forward, 1f / Mathf.Sqrt(Mathf.Max(1f, data.Scale)));
            Enlist(unit, slot.Squad.Part, data, slot.Squad.Bonuses, true, data.Scale, 1f);
            unit.Order = slot.Order;
        }

        /// <summary>병사가 나올 자리를 정한다: 지상군은 성문, 공중군은 막사 위다.</summary>
        /// <param name="part">막사</param>
        /// <param name="data">병사 데이터</param>
        /// <returns>자리</returns>
        private Vector3 FindDoor(PlacedPart part, UnitData data)
        {
            return data.Move == EUnitMove.Ground ? castle.FrontEdge : lineup.Find(part).Position;
        }

        /// <summary>줄 선 병사를 모두 돌격시키고, 뒤를 치는 막사의 병사는 적 뒷줄로 보낸다.</summary>
        public void Charge()
        {
            isCharging = true;
            foreach (Unit unit in alive) unit.Charge();
            Health.Begin();
        }

        #endregion

        #region 병사 만들기

        /// <summary>막사의 지원군을 자리가 남는 만큼 내보낸다 (줄 서지 않고 바로 싸운다).</summary>
        /// <param name="owner">부른 막사</param>
        /// <param name="data">병사 데이터</param>
        /// <param name="bonuses">막사가 병사에게 주는 보너스</param>
        /// <param name="count">병사 수</param>
        public void Reinforce(PlacedPart owner, UnitData data, StatContainer bonuses, int count)
        {
            for (int i = 0; i < count && alive.Count < MAX_UNITS; i++)
            {
                CreateUnit(data.Move, PickLane(FindDoor(owner, data)), Quaternion.LookRotation(castle.Forward), out Unit unit);
                Enlist(unit, owner, data, bonuses, true, data.Scale, 1f);
                triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Reinforced, castle.Side, owner, unit.Position, unit, unit: unit));
            }
        }

        /// <summary>자리가 남으면 능력이 부른 병사 하나를 내보낸다 (줄 서는 중이면 성 앞에서 돌격을 기다린다).</summary>
        /// <param name="owner">부른 기물</param>
        /// <param name="data">병사 데이터</param>
        /// <param name="bonuses">막사가 병사에게 주는 보너스, 없으면 null</param>
        /// <param name="position">나올 자리</param>
        /// <param name="rotation">나올 방향</param>
        /// <param name="size">크기 배율</param>
        /// <param name="strength">공격력·체력 배율</param>
        /// <param name="isFlying">막사와 상관없이 공중군으로 부를지</param>
        /// <returns>만든 병사, 자리가 없으면 null</returns>
        public Unit Summon(PlacedPart owner, UnitData data, StatContainer bonuses, Vector3 position, Quaternion rotation, float size = 1f, float strength = 1f, bool isFlying = false)
        {
            if (alive.Count >= MAX_UNITS) return null;
            EUnitMove move = isFlying ? EUnitMove.Flying : MoveOf(effectBank.Of(owner), data);
            if (move == EUnitMove.Ground) position = castle.KeepOutside(position);   // 성벽 안의 기물이 부르면 성문 쪽에서 나온다
            UnitMover mover = CreateUnit(move, BattleLane.Clamp(position + PickSpread(), castle.Position.z), rotation, out Unit unit);
            if (!isCharging) mover.LineUp(castle.FrontEdge + castle.Forward * SUMMON_FRONT + PickSpread(), castle.Forward);
            Enlist(unit, owner, data, bonuses, false, data.Scale * size, strength);
            return unit;
        }

        /// <summary>병사를 만들고 걷거나 나는 이동을 준다 (지상군은 땅, 공중군은 성벽 높이에서 나온다).</summary>
        /// <param name="move">걷는지 나는지</param>
        /// <param name="position">나올 자리 (높이는 땅에 맞춘다)</param>
        /// <param name="rotation">나올 방향</param>
        /// <param name="unit">만든 병사</param>
        /// <returns>병사의 이동</returns>
        private UnitMover CreateUnit(EUnitMove move, Vector3 position, Quaternion rotation, out Unit unit)
        {
            float ground = castle.Position.y;
            position.y = move == EUnitMove.Ground ? ground : ground + RoyalWall.TOP;
            unit = Object.Instantiate(prefab, position, rotation);
            UnitMover mover = move == EUnitMove.Ground ? new GroundMover(unit.transform, ground) : (UnitMover)new AirMover(unit.transform, ground);
            unit.SetMover(mover);
            return mover;
        }

        /// <summary>만든 병사에게 기물 정보와 스탯을 주고 진영에 넣는다.</summary>
        /// <param name="unit">새 병사</param>
        /// <param name="owner">내보낸 기물</param>
        /// <param name="data">병사 데이터</param>
        /// <param name="bonuses">막사가 병사에게 주는 보너스, 없으면 null</param>
        /// <param name="isMain">막사가 부대로 내보낸 병사인지</param>
        /// <param name="size">크기 배율</param>
        /// <param name="strength">공격력·체력 배율</param>
        private void Enlist(Unit unit, PlacedPart owner, UnitData data, StatContainer bonuses, bool isMain, float size, float strength)
        {
            unit.Init(castle, Defence, castle.Side, owner, data, bonuses, hostileField, isMain, size, strength, effectBank, triggerEventQueue);
            unit.OwnerBody = lineup.Find(owner);
            unit.FindGuard = FindGuard;
            unit.Army = this;
            UnitVisual visual = unit.GetComponent<UnitVisual>();
            visual.RefreshLook();
            ApplyStartStats(unit);
            Join(unit);
        }

        /// <summary>지원군이 한 줄로 겹치지 않게 길 폭 안에서 무작위 자리를 고른다.</summary>
        /// <param name="door">나오는 자리</param>
        /// <returns>길 안의 자리</returns>
        private Vector3 PickLane(Vector3 door)
        {
            Vector3 position = door + PickSpread();
            position.z = castle.Position.z + Random.Range(-BattleLane.HALF_WIDTH, BattleLane.HALF_WIDTH);
            return position;
        }

        /// <summary>병사끼리 겹치지 않게 흩을 거리를 정한다.</summary>
        /// <returns>나올 자리에 더할 거리</returns>
        private static Vector3 PickSpread()
        {
            Vector2 spread = Random.insideUnitCircle * SPAWN_SPREAD;
            return new Vector3(spread.x, 0f, spread.y);
        }

        /// <summary>막사·성 보너스를 모은 스탯을 걸고 체력을 채운 뒤 보호막 비율만큼 최대 보호막을 준다.</summary>
        /// <param name="unit">새 병사</param>
        private void ApplyStartStats(Unit unit)
        {
            CollectStats(unit);
            unit.Configure(stats);
            unit.Refill();
            unit.Stats.AddModifier(new StatModifier(EStatType.MaxShield, EStatModType.Flat, unit.MaxHp * unit.Stats.GetValue(EStatType.ShieldRate)), this);
        }

        /// <summary>병사가 맞고 강화되는 것을 듣고 진영에 넣은 뒤 나왔다고 알린다.</summary>
        /// <param name="unit">새 병사</param>
        private void Join(Unit unit)
        {
            unit.OnDamaged += HandleDamaged;
            unit.OnBoosted += RefreshStats;
            unit.OnSideChanged += HandleSideChanged;
            unit.OnHalved += HandleHalved;
            unit.OnEvaded += HandleEvaded;
            alive.Add(unit);
            allies.Add(unit);
            triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.UnitSpawned, castle.Side, unit.Part, unit.Position, unit, unit: unit));
        }

        #endregion

        #region 부대 돌보기

        /// <summary>줄 설 부대를 차례로 내보내고, 쓰러진 병사를 치우며, 걷는 병사가 성벽을 뚫지 않게 한다.</summary>
        public void Tick()
        {
            ReleaseSquads();
            Castle hostile = Castle.Find(hostiles);
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                Unit unit = alive[i];
                if (unit != null && !unit.IsDead)
                {
                    if (unit.IsWalker) KeepOutside(unit.transform, hostile);
                    continue;
                }
                alive.RemoveAt(i);
                if (unit != null) CountLoss(unit);
                Remove(unit);
            }
        }

        /// <summary>두 성의 성벽 안으로 밀려 들어간 몸을 앞면으로 되돌린다.</summary>
        /// <param name="body">걷는 병사의 몸</param>
        /// <param name="hostile">상대 성, 없으면 null</param>
        private void KeepOutside(Transform body, Castle hostile)
        {
            Vector3 position = castle.KeepOutside(body.position);
            body.position = hostile != null ? hostile.KeepOutside(position) : position;
        }

        /// <summary>쓰러진 병사를 알리고, 시작 병사의 10%만큼 쓰러질 때마다 한 번 더 알린다.</summary>
        /// <param name="unit">쓰러진 병사</param>
        private void CountLoss(Unit unit)
        {
            triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.UnitDied, castle.Side, unit.Part, unit.Position, unit));
            if (!unit.IsRevived && !unit.IsGiant) fallens.Add(new Fallen { Unit = unit, Part = unit.Part, Position = unit.Position });
            lostCount++;
            while (lossStep < CountLossSteps(startCount, lostCount))
            {
                lossStep++;
                triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.UnitsLost, castle.Side, null, unit.Position));
            }
        }

        /// <summary>그 막사들의 쓰러진 병사를 최근 것부터 꺼낸다.</summary>
        /// <param name="owners">막사, 비어 있으면 모든 병사</param>
        /// <param name="count">꺼낼 수, 0이면 비율로 정한다</param>
        /// <param name="share">쓰러진 병사 중 꺼낼 비율</param>
        /// <returns>꺼낸 병사</returns>
        public List<Fallen> TakeFallen(ICollection<PlacedPart> owners, int count, float share)
        {
            List<Fallen> found = fallens.FindAll(fallen => owners.Count == 0 || owners.Contains(fallen.Part));
            if (count == 0) count = Mathf.CeilToInt(found.Count * share);
            if (found.Count > count) found.RemoveRange(0, found.Count - count);
            foreach (Fallen fallen in found) fallens.Remove(fallen);
            return found;
        }

        /// <summary>쓰러진 그 병사를 목록에서 꺼낸다.</summary>
        /// <param name="unit">쓰러진 병사</param>
        /// <returns>되살릴 수 있어 꺼냈는지</returns>
        public bool TryTakeFallen(Unit unit)
        {
            return fallens.RemoveAll(fallen => ReferenceEquals(fallen.Unit, unit)) > 0;
        }

        /// <summary>쓰러진 병사가 시작 병사의 10%를 몇 번 채웠는지 센다 (100%까지만 센다).</summary>
        /// <param name="start">시작 병사 수</param>
        /// <param name="lost">쓰러진 병사 수</param>
        /// <returns>채운 횟수 (0~10), 시작 병사가 없으면 0</returns>
        public static int CountLossSteps(int start, int lost)
        {
            return start == 0 ? 0 : Mathf.Min(LOSS_STEPS, lost * LOSS_STEPS / start);
        }

        /// <summary>그 막사의 부대가 시작 인원에서 얼마나 남았는지 구한다 (지원군으로 넘쳐도 1까지만).</summary>
        /// <param name="part">막사</param>
        /// <returns>남은 비율, 부대가 없던 기물은 1</returns>
        public float GetSquadRatio(PlacedPart part)
        {
            return part != null && squadSizes.TryGetValue(part, out int size) ? Mathf.Min(1f, (float)CountMain(part) / size) : 1f;
        }

        /// <summary>그 막사가 내보낸 병사 중 가장 먼저 나온 산 병사를 찾는다.</summary>
        /// <param name="part">막사</param>
        /// <returns>첫 병사, 모두 쓰러졌으면 null</returns>
        public Unit FindLead(PlacedPart part)
        {
            return alive.Find(unit => IsMainOf(unit, part));
        }

        /// <summary>그 막사가 부대로 내보내 살아 있는 병사를 모은다.</summary>
        /// <param name="part">막사 기물</param>
        /// <returns>병사</returns>
        public List<Unit> FindMain(PlacedPart part)
        {
            return alive.FindAll(unit => IsMainOf(unit, part));
        }

        /// <summary>그 막사가 부대로 내보내 살아 있는 병사를 센다.</summary>
        /// <param name="part">막사 기물</param>
        /// <returns>병사 수</returns>
        public int CountMain(PlacedPart part)
        {
            int count = 0;
            foreach (Unit unit in alive) if (IsMainOf(unit, part)) count++;
            return count;
        }

        /// <summary>그 막사가 지원군으로 채울 수 있는 자리를 센다, 하나로 합친 병사가 살아 있으면 없다.</summary>
        /// <param name="part">막사 기물</param>
        /// <param name="squad">부대 인원</param>
        /// <returns>빈자리 수</returns>
        public int CountVacancy(PlacedPart part, int squad)
        {
            bool isMerged = mergedUnits.TryGetValue(part, out Unit merged) && merged != null && !merged.IsDead;
            return isMerged ? 0 : Mathf.Max(0, squad - CountMain(part));
        }

        /// <summary>그 막사가 부대로 내보낸 병사를 모두 거대 병사 하나로 합친다.</summary>
        /// <param name="part">막사 기물</param>
        /// <param name="strength">합친 병사의 공격력·체력 배율</param>
        public void Merge(PlacedPart part, float strength)
        {
            List<Unit> gathered = alive.FindAll(unit => IsMainOf(unit, part));
            if (gathered.Count == 0) return;
            Vector3 point = gathered[0].Position;
            Quaternion rotation = gathered[0].transform.rotation;
            StatContainer bonuses = gathered[0].BonusStats;
            foreach (Unit unit in gathered)
            {
                alive.Remove(unit);
                Remove(unit);
            }
            UnitData data = effectBank.Of(part).UnitData;
            CreateUnit(data.Move, point, rotation, out Unit merged);
            Enlist(merged, part, data, bonuses, true, data.Scale * MERGED_SIZE, strength);
            mergedUnits[part] = merged;
        }

        /// <summary>상대 진영 가장 뒤 병사의 뒤, 병사가 없으면 상대 성 앞을 찾는다.</summary>
        /// <returns>자리</returns>
        public Vector3 FindRear()
        {
            Castle hostile = Castle.Find(hostiles);
            if (hostile == null) return castle.FrontEdge;
            Vector3 rear = hostile.FrontEdge;
            float deepest = float.MinValue;
            foreach (Entity entity in hostiles)
            {
                if (!(entity is Unit foe) || !foe.IsTargetable) continue;
                float depth = Vector3.Dot(foe.Position, castle.Forward);
                if (depth <= deepest) continue;
                deepest = depth;
                rear = foe.Position + castle.Forward * LEAP_BEHIND;
            }
            return rear;
        }

        /// <summary>상대 쪽으로 가장 나아간 우리 병사들을 찾는다.</summary>
        /// <returns>앞줄 병사, 병사가 없으면 빈 목록</returns>
        public List<Unit> FindFrontUnits()
        {
            float edge = float.MinValue;
            foreach (Unit unit in alive) if (IsFighting(unit)) edge = Mathf.Max(edge, Vector3.Dot(unit.Position, castle.Forward));
            return alive.FindAll(unit => IsFighting(unit) && Vector3.Dot(unit.Position, castle.Forward) >= edge - FRONT_DEPTH);
        }

        /// <summary>그 병사가 쓰러질 피해를 대신 받아 줄 옆 병사를 찾는다.</summary>
        /// <param name="victim">쓰러질 병사</param>
        /// <returns>대신 맞을 병사, 없으면 null</returns>
        private Unit FindGuard(Unit victim)
        {
            return alive.Find(unit => unit != victim && IsFighting(unit) && unit.CanGuard && (unit.Position - victim.Position).sqrMagnitude <= GUARD_RADIUS * GUARD_RADIUS);
        }

        /// <summary>싸우고 있는 우리 병사인지 본다.</summary>
        /// <param name="unit">병사</param>
        /// <returns>살아 있고 상대편이 되지 않았는지</returns>
        public static bool IsFighting(Unit unit)
        {
            return unit != null && unit.IsTargetable && !unit.IsTurned;
        }

        /// <summary>그 막사가 부대로 내보내 아직 싸우는 병사인지 확인한다.</summary>
        /// <param name="unit">병사</param>
        /// <param name="part">막사 기물</param>
        /// <returns>맞는지</returns>
        private static bool IsMainOf(Unit unit, PlacedPart part)
        {
            return unit != null && !unit.IsDead && unit.Part == part && unit.IsMain;
        }

        /// <summary>병사가 걸어갈지 날아갈지 정한다: 막사가 부르면 그 막사의 이동, 다른 기물이 부르면 지상군이다.</summary>
        /// <param name="owner">부른 기물의 효과 통장</param>
        /// <param name="data">병사 데이터</param>
        /// <returns>병사의 이동</returns>
        public static EUnitMove MoveOf(EffectAccount owner, UnitData data)
        {
            if (owner == null) return data.Move;
            if (owner.Part.Data.Kind != EPieceKind.Barracks) return EUnitMove.Ground;
            return owner.UnitData != null ? owner.UnitData.Move : data.Move;
        }

        #endregion

        #region 스탯

        /// <summary>기물의 강화가 바뀌면 그 기물의 병사와 부대의 방어 값, 예상 체력을 다시 셈한다.</summary>
        /// <param name="part">바뀐 기물</param>
        public void Refresh(PlacedPart part)
        {
            foreach (Unit unit in alive) if (unit != null && unit.Part == part) RefreshStats(unit);
            Defence.Refresh(lineup.All);
            Health.Expect(ExpectHp());
        }

        /// <summary>병사 하나의 스탯을 다시 건다.</summary>
        /// <param name="unit">병사</param>
        private void RefreshStats(Unit unit)
        {
            CollectStats(unit);
            unit.Configure(stats);
        }

        /// <summary>병사를 내보내지 않고 막사 병사의 스탯을 구한다.</summary>
        /// <param name="barracks">막사 기물</param>
        /// <param name="bonuses">막사가 병사에게 주는 보너스</param>
        /// <returns>병사 하나의 스탯</returns>
        public StatContainer PreviewStats(PlacedPart barracks, StatContainer bonuses)
        {
            UnitData data = effectBank.Of(barracks).UnitData;
            CollectStats(data, bonuses);
            return Unit.PreviewStats(data, stats);
        }

        /// <summary>막사 스탯에 병사마다 다른 배율(강화 병사·정예)을 더해 모은다.</summary>
        /// <param name="unit">병사</param>
        private void CollectStats(Unit unit)
        {
            CollectStats(unit.Data, unit.BonusStats);
            unit.Boosts.AppendTo(stats);
            stats.Add(new StatModifier(EStatType.MaxHp, EStatModType.PercentMult, HpScale - 1d));
            if (unit.Strength == 1d) return;
            stats.Add(new StatModifier(EStatType.Attack, EStatModType.PercentMult, unit.Strength - 1d));
            stats.Add(new StatModifier(EStatType.MaxHp, EStatModType.PercentMult, unit.Strength - 1d));
        }

        /// <summary>병사에 걸 병사 자기 스탯·막사가 준 보너스를 모은다.</summary>
        /// <param name="data">병사 데이터</param>
        /// <param name="bonuses">막사가 병사에게 주는 보너스, 없으면 null</param>
        private void CollectStats(UnitData data, StatContainer bonuses)
        {
            stats.Clear();
            foreach (StatModifier stat in data.StatModifiers) stats.Add(stat);
            bonuses?.CollectModifiers(stats);
        }

        #endregion

        #region 병사가 맞거나 사라질 때

        /// <summary>병사가 맞았음을 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleDamaged(Entity unit, DamageResult result)
        {
            OnUnitDamaged?.Invoke(unit, result);
        }

        /// <summary>병사의 체력이 절반 아래가 된 것을 알린다.</summary>
        /// <param name="unit">그 병사</param>
        private void HandleHalved(Unit unit)
        {
            triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.UnitHalved, castle.Side, unit.Part, unit.Position, unit, unit: unit));
        }

        /// <summary>병사가 공격을 피한 것을 알린다.</summary>
        /// <param name="unit">피한 병사</param>
        private void HandleEvaded(Unit unit)
        {
            triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Evaded, castle.Side, null, unit.Position, unit: unit));
        }

        /// <summary>매혹되거나 풀린 병사를 새 진영으로 옮기고 그 편으로 싸우게 한다.</summary>
        /// <param name="unit">편이 바뀐 병사</param>
        private void HandleSideChanged(Unit unit)
        {
            Castle hostile = Castle.Find(hostiles);
            List<Entity> from = unit.IsTurned ? allies : hostiles;
            List<Entity> to = unit.IsTurned ? hostiles : allies;
            if (hostile == null || !from.Remove(unit)) return;
            to.Add(unit);
            unit.Join(unit.IsTurned ? hostile : castle, unit.IsTurned ? allyField : hostileField);
        }

        /// <summary>병사를 진영에서 빼고 치운다 (쓰러졌으면 떨어지는 연출).</summary>
        /// <param name="unit">치울 병사</param>
        private void Remove(Unit unit)
        {
            allies.Remove(unit);
            hostiles.Remove(unit);
            if (unit == null) return;
            unit.OnDamaged -= HandleDamaged;
            unit.OnBoosted -= RefreshStats;
            unit.OnSideChanged -= HandleSideChanged;
            unit.OnHalved -= HandleHalved;
            unit.OnEvaded -= HandleEvaded;
            if (unit.IsDead) unit.Fall();
            else Object.Destroy(unit.gameObject);
        }

        /// <summary>병사를 모두 치우고 다음 대결을 처음부터 줄 서게 한다.</summary>
        public void Clear()
        {
            squadSizes.Clear();
            mergedUnits.Clear();
            foreach (Unit unit in alive) Remove(unit);
            alive.Clear();
            leaving.Clear();
            fallens.Clear();
            isCharging = false;
            Rage = 1d;
            startCount = 0;
            lostCount = 0;
            lossStep = 0;
        }

        #endregion
    }
}
