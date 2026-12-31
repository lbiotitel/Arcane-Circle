using System.Collections.Generic;
using System.Reflection;
using Combat;
using NUnit.Framework;
using Skills;
using Stats;
using UnityEngine;
using CastleSystem;

namespace RunSystem.Tests
{
    // 병사가 상황에 맞는 행동을 우선순위대로 고르는지 검증
    public class UnitBrainTests
    {
        private const float STEP = 0.02f;        // 한 프레임 시간 (초)
        private const float RANGE = 1f;          // 병사의 사거리 (m)
        private const float NEAR = 0.8f;         // 사거리 안 거리 (m)
        private const float FAR = 3f;            // 사거리 밖 거리 (m)
        private readonly List<Object> created = new List<Object>();
        private List<Entity> rivals;
        private EffectBank effectBank;
        private Unit self;
        private UnitMover mover;
        private UnitAttacker attacker;
        private TriggerEventQueue triggerEventQueue;
        private UnitBrain brain;

        // 적이 없는 들판에 지상 병사 하나를 세운다
        [SetUp]
        public void SetUp()
        {
            rivals = new List<Entity>();
            effectBank = new EffectBank();
            Build(false);
        }

        // 만든 것을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) if (item != null) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 때릴 적이 없으면 제자리에 서고 걷는 동작을 하지 않는다
        [Test]
        public void Tick_NoRival_Idles()
        {
            brain.Tick(STEP);
            Assert.IsInstanceOf<IdleState>(brain.Current);
            Assert.IsNull(self.Target);
            Assert.IsFalse(brain.Current.IsWalking);
            Assert.AreEqual(Vector3.zero, self.Position);
        }

        // 적이 사거리 밖이면 다가간다
        [Test]
        public void Tick_RivalFar_Chases()
        {
            Unit rival = AddRival(FAR, false);
            brain.Tick(STEP);
            Assert.IsInstanceOf<ChaseState>(brain.Current);
            Assert.AreSame(rival, self.Target);
            Assert.Greater(self.Position.x, 0f);
        }

        // 공격 동작이 끝나지 않았으면 적이 멀어도 발을 떼지 않는다
        [Test]
        public void Tick_StillAttacking_StaysInPlace()
        {
            AddRival(FAR, false);
            self.IsAttacking = true;
            brain.Tick(STEP);
            Assert.AreEqual(Vector3.zero, self.Position);
        }

        // 적이 사거리 안이면 멈춰서 때린다
        [Test]
        public void Tick_RivalNear_Attacks()
        {
            AddRival(NEAR, false);
            brain.Tick(STEP);
            Assert.IsInstanceOf<AttackState>(brain.Current);
            Assert.AreEqual(Vector3.zero, self.Position);
        }

        // 대지 병사는 높이 뜬 적만 남으면 때릴 수 없어 쉰다
        [Test]
        public void Tick_GroundAttackerOnlyFlyers_Idles()
        {
            SetAttackLayer(EAttackLayer.Ground);
            AddRival(NEAR, true);
            brain.Tick(STEP);
            Assert.IsInstanceOf<IdleState>(brain.Current);
        }

        // 대공 병사는 때릴 적 병사가 없으면 성벽으로 가고, 성벽에 피해를 준다
        [Test]
        public void Tick_AirAttackerNoFlyer_GoesToWall()
        {
            SetAttackLayer(EAttackLayer.Air);
            Unit walker = AddRival(NEAR, false);
            WallSpot spot = AddWall(FAR);
            brain.Tick(STEP);
            Assert.IsInstanceOf<ChaseState>(brain.Current);
            Assert.AreSame(spot, self.Target);
            Assert.IsTrue(self.CanHit(spot));
            Assert.IsFalse(self.CanHit(walker));
        }

        // 밀리는 동안에는 적이 앞에 있어도 멈추고, 다 밀리면 다시 싸운다
        [Test]
        public void Tick_Pushed_HoldsThenFights()
        {
            const int STEPS = 100;   // 다 밀려날 때까지 흘릴 횟수
            AddRival(FAR, false);
            mover.Push(Vector3.left);
            brain.Tick(STEP);
            Assert.IsInstanceOf<HeldState>(brain.Current);
            Assert.Less(self.Position.x, 0f);
            for (int i = 0; i < STEPS && mover.IsPushed; i++) brain.Tick(STEP);
            brain.Tick(STEP);
            Assert.IsInstanceOf<ChaseState>(brain.Current);
        }

        // 던져지면 밀리는 중이어도 먼저 날고, 내려앉으면 다시 고른다
        [Test]
        public void Tick_Thrown_ComesBeforePush()
        {
            const int STEPS = 100;   // 내려앉을 때까지 흘릴 횟수
            mover.Throw(Vector3.right * FAR);
            brain.Tick(STEP);
            Assert.IsInstanceOf<ThrownState>(brain.Current);
            for (int i = 0; i < STEPS && mover.IsThrown; i++) brain.Tick(STEP);
            Assert.AreEqual(FAR, self.Position.x, STEP);
            brain.Tick(STEP);
            Assert.IsInstanceOf<IdleState>(brain.Current);
        }

        // 줄을 서는 동안에는 적이 앞에 있어도 자리로 가고, 돌격하면 싸운다
        [Test]
        public void Tick_Holding_LinesUpUntilCharge()
        {
            AddRival(NEAR, false);
            mover.LineUp(Vector3.left * FAR, Vector3.right);
            brain.Tick(STEP);
            Assert.IsInstanceOf<LineUpState>(brain.Current);
            Assert.IsTrue(brain.Current.IsWalking);
            mover.Charge();
            brain.Tick(STEP);
            Assert.IsNotInstanceOf<LineUpState>(brain.Current);
        }

        // 공중 병사는 다 떠오를 때까지 싸우지 않는다
        [Test]
        public void Tick_FlyerRising_HoldsUntilEmerged()
        {
            const float RISE_TIME = 2f;   // 다 떠오르는 시간 (초)
            Build(true);
            AddRival(FAR, false);
            brain.Tick(STEP);
            Assert.IsInstanceOf<HeldState>(brain.Current);
            mover.TickHeight(RISE_TIME);
            brain.Tick(STEP);
            Assert.IsInstanceOf<ChaseState>(brain.Current);
        }

        // 자폭한 병사는 날아가는 공격이 없으면 쓰러진다
        [Test]
        public void Tick_Spent_Perishes()
        {
            AddRival(NEAR, false);
            typeof(UnitAttacker).GetProperty(nameof(UnitAttacker.IsSpent)).SetValue(attacker, true);
            brain.Tick(STEP);
            Assert.IsInstanceOf<SpentState>(brain.Current);
            Assert.IsTrue(self.IsDead);
        }

        // 성벽에 주는 피해는 성벽을 때릴 때만 곱한다
        [TestCase(true, 2d)]
        [TestCase(false, 1d)]
        public void TryAttack_WallDamage_AppliesToWallOnly(bool isWall, double expected)
        {
            ITargetable target = isWall ? AddWall(NEAR) : AddRival(NEAR, false);
            self.Stats.AddModifier(new StatModifier(EStatType.WallDamage, EStatModType.PercentAdd, 1d), this);
            attacker.TryAttack(target, false);
            MethodInfo getMultiplier = typeof(UnitAttacker).GetMethod("GetMultiplier", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.AreEqual(expected, (double)getMultiplier.Invoke(attacker, null), 0.0001d);
        }

        // 자폭하는 병사는 대상에 닿으면 때리는 대신 자폭을 한 번 알리고 쓰러진다
        [TestCase(true)]
        [TestCase(false)]
        public void Tick_SelfDestructInReach_ExplodesAndPerishes(bool isWall)
        {
            MakeSelfDestruct();
            if (isWall) AddWall(NEAR);
            else AddRival(NEAR, false);
            brain.Tick(STEP);
            Assert.IsTrue(attacker.IsSpent);
            brain.Tick(STEP);
            Assert.IsTrue(self.IsDead);
            Assert.AreEqual(1, CountSelfDestructs());
        }

        // 가다가 쓰러진 자폭 병사는 자폭을 알리지 않는다
        [Test]
        public void Perish_SelfDestructOnTheWay_DoesNotExplode()
        {
            MakeSelfDestruct();
            AddRival(FAR, false);
            brain.Tick(STEP);
            self.Perish();
            brain.Tick(STEP);
            Assert.IsTrue(self.IsDead);
            Assert.AreEqual(0, CountSelfDestructs());
        }

        // 자폭 스킬을 가진 병사로 바꾼다
        private void MakeSelfDestruct()
        {
            UnitData data = New<UnitData>();
            TriggerAbility ability = new TriggerAbility(ETrigger.SelfDestructed, ETriggerSide.Ours, ENeighborArea.Self, 1f, ENeighborArea.Self, new BlastEffect());
            SkillData skill = New<SkillData>();
            typeof(SkillData).GetField("ability", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(skill, ability);
            typeof(UnitData).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(data, new List<SkillData> { skill });
            typeof(Unit).GetProperty(nameof(Unit.Data)).SetValue(self, data);
        }

        // 평타가 없는 병사는 스킬을 쓸 때만 공격 동작을 알리고, 받을 때는 알리지 않는다
        [TestCase(false, 1)]
        [TestCase(true, 0)]
        public void HandleSkillShown_CastOnly_NotifiesAttacked(bool isHit, int expected)
        {
            Build(false);
            int attacks = 0;
            self.OnAttacked += () => attacks++;
            MethodInfo handler = typeof(Unit).GetMethod("HandleSkillShown", BindingFlags.NonPublic | BindingFlags.Instance);
            handler.Invoke(self, new object[] { New<SkillData>(), isHit });
            Assert.AreEqual(expected, attacks);
        }

        // 사건 줄에 쌓인 자폭 수를 센다
        private int CountSelfDestructs()
        {
            int count = 0;
            triggerEventQueue.Advance(TriggerEventQueue.CHAIN_DELAY, true);
            while (triggerEventQueue.TryDequeue(out TriggerEvent triggerEvent, out int _)) if (triggerEvent.Trigger == ETrigger.SelfDestructed) count++;
            return count;
        }

        // 움직일 병사와 그 행동 고르기를 새로 만든다
        private void Build(bool isFlying)
        {
            self = NewUnit(Vector3.zero, isFlying, out mover);
            PlacedPart part = new PlacedPart(New<BarracksPieceData>(), Vector2Int.zero, 0);
            effectBank.Open(part);
            typeof(Unit).GetProperty(nameof(Unit.Part)).SetValue(self, part);
            typeof(Unit).GetField("effectBank", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(self, effectBank);
            typeof(Entity).GetProperty(nameof(Entity.Caster)).SetValue(self, new SkillCaster(self));
            RivalField rivalField = new RivalField(rivals);
            UnitTargeting targeting = new UnitTargeting(self, rivalField);
            typeof(Unit).GetField("targeting", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(self, targeting);
            triggerEventQueue = new TriggerEventQueue();
            triggerEventQueue.Open();
            attacker = new UnitAttacker(self, triggerEventQueue, EDuelSide.Player);
            brain = new UnitBrain(self, mover, targeting, attacker);
        }

        // 병사가 때릴 수 있는 층을 정한다
        private void SetAttackLayer(EAttackLayer layer)
        {
            UnitData data = New<UnitData>();
            typeof(UnitData).GetField("attackLayer", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(data, layer);
            typeof(Unit).GetProperty(nameof(Unit.Data)).SetValue(self, data);
        }

        // 그 거리에 적 병사를 세운다, 공중이면 다 떠오른 채로 둔다
        private Unit AddRival(float distance, bool isFlying)
        {
            const float RISE_TIME = 2f;   // 다 떠오르는 시간 (초)
            Unit rival = NewUnit(Vector3.right * distance, isFlying, out UnitMover rivalMover);
            rivalMover.TickHeight(RISE_TIME);
            rivals.Add(rival);
            return rival;
        }

        // 그 거리에 맞을 지점이 하나인 적 성벽을 세운다
        private WallSpot AddWall(float distance)
        {
            const double WALL_HP = 100d;   // 성벽 체력
            GameObject item = new GameObject("Castle");
            created.Add(item);
            Castle castle = item.AddComponent<Castle>();
            CastleWall castleWall = (CastleWall)typeof(Castle).GetField("castleWall", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(castle);
            castleWall.Refill(WALL_HP);
            GameObject point = new GameObject("WallSpot");
            created.Add(point);
            point.transform.position = Vector3.right * distance;
            WallSpot spot = point.AddComponent<WallSpot>();
            spot.Init(castle);
            castle.SetWall(new[] { spot });
            rivals.Add(castle);
            return spot;
        }

        // 체력과 사거리·이동 속도를 가진 병사를 만든다
        private Unit NewUnit(Vector3 position, bool isFlying, out UnitMover unitMover)
        {
            GameObject item = new GameObject("Unit");
            created.Add(item);
            item.transform.position = position;
            Unit unit = item.AddComponent<Unit>();
            StatContainer stats = TestStats.Create();
            Raise(stats, EStatType.MaxHp, 10d);
            Raise(stats, EStatType.AttackRange, RANGE);
            Raise(stats, EStatType.MoveSpeed, 2d);
            typeof(Entity).GetProperty(nameof(Entity.Stats)).SetValue(unit, stats);
            unit.Refill();
            unitMover = isFlying ? new AirMover(item.transform, 0f) : (UnitMover)new GroundMover(item.transform, 0f);
            unit.SetMover(unitMover);
            return unit;
        }

        // 스탯을 그 값으로 맞춘다
        private static void Raise(StatContainer stats, EStatType type, double value)
        {
            if (!stats.Contains(type)) stats.AddStat(new ModifierStat(type, value));
            else stats.AddModifier(new StatModifier(type, EStatModType.Flat, value - stats.GetValue(type)), stats);
        }

        // 지울 목록에 넣은 에셋을 만든다
        private T New<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            created.Add(asset);
            return asset;
        }
    }
}
