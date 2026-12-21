using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Stats;
using UnityEngine;
using WagonSystem;
using Object = UnityEngine.Object;

namespace RunSystem.Tests
{
    // AbilityRunner의 조건 판정·횟수·연쇄 제한과 PartBoosts 강화 규칙 검증
    public class AbilityRunnerTests
    {
        // 발동한 횟수와 받은 대상을 적어 두는 효과
        private class RecordEffect : AbilityEffect
        {
            public int Calls;
            public List<PlacedPart> Targets = new List<PlacedPart>();
            public Action OnApply;

            // 발동을 적고 정해 둔 일을 한다
            public override void Apply(AbilityContext context)
            {
                Calls++;
                Targets.Clear();
                foreach (PartBody body in context.Targets) Targets.Add(body.Part);
                OnApply?.Invoke();
            }

            // 문구는 쓰지 않는다
            public override string Describe(double scale)
            {
                return string.Empty;
            }
        }

        private readonly List<Object> created = new List<Object>();
        private WagonLayout player;
        private WagonLayout enemy;
        private AbilityRunner runner;
        private RecordEffect effect;

        // 빈 마차 둘과 능력 실행기를 준비한다
        [SetUp]
        public void SetUp()
        {
            player = new WagonLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(2, 2));
            enemy = new WagonLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(2, 2));
            runner = new AbilityRunner(new DuelEvents());
            effect = new RecordEffect();
        }

        // 만든 기물을 없앤다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 세 번째 사건마다 한 번 발동한다
        [Test]
        public void Tick_EveryThird_FiresOncePerThreeEvents()
        {
            PlacedPart owner = Place(player, 2, 2, new PieceAbility(ETrigger.UnitDied, ETriggerSide.Ours, ENeighborArea.All, 3, ENeighborArea.Self, effect));
            Begin();
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 7);
            Assert.AreEqual(2, effect.Calls);
        }

        // 능력이 발동할 때만 그 기물과 능력을 알린다
        [Test]
        public void OnFired_EveryThird_ReportsOwnerAndAbility()
        {
            PieceAbility ability = new PieceAbility(ETrigger.UnitDied, ETriggerSide.Ours, ENeighborArea.All, 3, ENeighborArea.Self, effect);
            PlacedPart owner = Place(player, 2, 2, ability);
            List<(EDuelSide, PlacedPart, PieceAbility)> fired = new List<(EDuelSide, PlacedPart, PieceAbility)>();
            runner.OnFired += (side, part, source) => fired.Add((side, part, source));
            Begin();
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 2);
            Assert.AreEqual(0, fired.Count);
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 1);
            Assert.AreEqual(1, fired.Count);
            Assert.AreEqual((EDuelSide.Player, owner, ability), fired[0]);
        }

        // 필요한 횟수는 적힌 값 그대로이고 1보다 작아지지 않는다
        [Test]
        public void Every_UsesWrittenValueButNotBelowOne()
        {
            PieceAbility five = new PieceAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 5, ENeighborArea.Self, effect);
            PieceAbility zero = new PieceAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 0, ENeighborArea.Self, effect);
            Assert.AreEqual(5, five.Every);
            Assert.AreEqual(1, zero.Every);
        }

        // 적 사건에 반응하는 능력은 우리 편 사건에 발동하지 않는다
        [Test]
        public void Tick_EnemySide_IgnoresOwnEvents()
        {
            PlacedPart owner = Place(player, 2, 2, new PieceAbility(ETrigger.Broken, ETriggerSide.Enemy, ENeighborArea.All, 1, ENeighborArea.Self, effect));
            PlacedPart other = Place(enemy, 2, 2);
            Begin();
            Raise(ETrigger.Broken, EDuelSide.Player, owner, 1);
            Assert.AreEqual(0, effect.Calls);
            Raise(ETrigger.Broken, EDuelSide.Enemy, other, 1);
            Assert.AreEqual(1, effect.Calls);
        }

        // 이웃 사건에 반응하는 능력은 떨어진 기물과 자기 자신의 사건을 무시한다
        [Test]
        public void Tick_AdjacentArea_OnlyReactsToNeighbors()
        {
            PlacedPart owner = Place(player, 1, 1, new PieceAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Adjacent, 1, ENeighborArea.Self, effect));
            PlacedPart near = Place(player, 2, 1);
            PlacedPart far = Place(player, 4, 4);
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Raise(ETrigger.Fired, EDuelSide.Player, far, 1);
            Assert.AreEqual(0, effect.Calls);
            Raise(ETrigger.Fired, EDuelSide.Player, near, 1);
            Assert.AreEqual(1, effect.Calls);
        }

        // 부서진 기물은 자기가 부서진 사건에만 반응한다
        [Test]
        public void Tick_BrokenOwner_ReactsOnlyToItsOwnBreak()
        {
            RecordEffect died = new RecordEffect();
            PlacedPart owner = Place(player, 1, 1,
                new PieceAbility(ETrigger.Broken, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect),
                new PieceAbility(ETrigger.UnitDied, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, died));
            Begin();
            SetBroken(owner);
            Raise(ETrigger.Broken, EDuelSide.Player, owner, 1);
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 1);
            Assert.AreEqual(1, effect.Calls);
            Assert.AreEqual(0, died.Calls);
        }

        // 효과는 범위 안의 부서지지 않은 기물만 받는다
        [Test]
        public void Tick_Targets_SkipBrokenAndOutOfArea()
        {
            PlacedPart owner = Place(player, 1, 1, new PieceAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Adjacent, effect));
            PlacedPart near = Place(player, 2, 1);
            PlacedPart broken = Place(player, 1, 2);
            Place(player, 4, 4);
            Begin();
            SetBroken(broken);
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            CollectionAssert.AreEqual(new[] { near }, effect.Targets);
        }

        // 횟수 제한이 있는 능력은 대결마다 그만큼만 발동한다
        [Test]
        public void Tick_MaxTimes_StopsUntilNextDuel()
        {
            PlacedPart owner = Place(player, 1, 1, new PieceAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect, 1));
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 3);
            Assert.AreEqual(1, effect.Calls);
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Assert.AreEqual(2, effect.Calls);
        }

        // 자기 효과로 자기를 다시 부르는 연쇄는 쉬는 시간에 막혀 이어지지 않는다
        [Test]
        public void Tick_SelfChain_StopsByCooldown()
        {
            PlacedPart owner = Place(player, 1, 1, new PieceAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect));
            effect.OnApply = () => runner.Events.Raise(new DuelEvent(ETrigger.Fired, EDuelSide.Player, owner, Vector3.zero));
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            for (int i = 0; i < 50; i++) runner.Tick(0.1f);
            Assert.AreEqual(1, effect.Calls);
        }

        // 효과 도중 대결이 끝나면 남은 능력은 발동하지 않는다
        [Test]
        public void Tick_EndedByEffect_StopsRemaining()
        {
            PlacedPart owner = Place(player, 1, 1,
                new PieceAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect),
                new PieceAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect));
            effect.OnApply = () => runner.End();
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Assert.AreEqual(1, effect.Calls);
        }

        // 대결이 끝나면 이번 대결 강화는 사라지고 판 강화는 남는다
        [Test]
        public void End_Boosts_KeepsOnlyRunBoosts()
        {
            PlacedPart owner = Place(player, 1, 1);
            Begin();
            owner.Boosts.AddRun(Attack(0.01d));
            owner.Boosts.AddRun(Attack(0.01d));
            owner.Boosts.AddDuel(Attack(0.5d), 0f);
            runner.End();
            List<StatModifier> stats = new List<StatModifier>();
            owner.Boosts.AppendTo(stats);
            Assert.AreEqual(1, stats.Count);
            Assert.AreEqual(0.02d, stats[0].Value, 0.0001d);
        }

        // 시간이 정해진 강화는 시간이 지나면 빠진다
        [Test]
        public void Tick_TimedBoost_ExpiresAfterDuration()
        {
            PlacedPart owner = Place(player, 1, 1);
            Begin();
            owner.Boosts.AddDuel(Attack(0.5d), 1f);
            List<StatModifier> stats = new List<StatModifier>();
            runner.Tick(0.5f);
            owner.Boosts.AppendTo(stats);
            Assert.AreEqual(1, stats.Count);
            runner.Tick(0.6f);
            stats.Clear();
            owner.Boosts.AppendTo(stats);
            Assert.AreEqual(0, stats.Count);
        }

        // 종족 패시브는 기물 없이도 우리 편 어디서 난 사건이든 센다
        [Test]
        public void Passive_CountsEventsFromAnyOwnPart()
        {
            PlacedPart part = Place(player, 0, 0);
            PieceAbility passive = new PieceAbility(ETrigger.UnitDied, ETriggerSide.Ours, ENeighborArea.All, 3, ENeighborArea.All, effect);
            runner.Begin(Team(player, passive), Team(enemy));
            runner.Tick(0.1f);
            Raise(ETrigger.UnitDied, EDuelSide.Enemy, null, 3);
            Assert.AreEqual(0, effect.Calls);
            Raise(ETrigger.UnitDied, EDuelSide.Player, part, 3);
            Assert.AreEqual(1, effect.Calls);
        }

        // 마차 모형 없이 대결을 시작하고 시작 사건을 흘려보낸다
        private void Begin()
        {
            runner.Begin(Team(player), Team(enemy));
            runner.Tick(0.1f);
        }

        // 시간으로 세는 능력은 정한 초마다 발동한다
        [Test]
        public void Tick_Timer_FiresEveryInterval()
        {
            Place(player, 1, 1, new PieceAbility(ETrigger.Timer, ETriggerSide.Ours, ENeighborArea.Self, 2f, ENeighborArea.Self, effect));
            Begin();
            for (int i = 0; i < 50; i++) runner.Tick(0.1f);
            Assert.AreEqual(2, effect.Calls);
        }

        // 본 행동은 대결이 시작되자마자 한 번, 그 뒤 정한 초마다 발동한다
        [Test]
        public void Tick_Action_FiresAtStartAndEveryInterval()
        {
            PlaceBarracks(2f);
            Begin();
            Assert.AreEqual(1, effect.Calls);
            for (int i = 0; i < 45; i++) runner.Tick(0.1f);
            Assert.AreEqual(3, effect.Calls);
        }

        // 본 행동은 능력 발동에 반응하는 기물이 세지 않는다
        [Test]
        public void Tick_Action_NotCountedAsActivation()
        {
            PlaceBarracks(2f);
            RecordEffect reaction = new RecordEffect();
            Place(player, 3, 3, new PieceAbility(ETrigger.Activated, ETriggerSide.Ours, ENeighborArea.All, 1f, ENeighborArea.Self, reaction));
            Begin();
            for (int i = 0; i < 10; i++) runner.Tick(0.1f);
            Assert.AreEqual(1, effect.Calls);
            Assert.AreEqual(0, reaction.Calls);
        }

        // 부서진 막사는 멈추고 되살아나면 바로 본 행동을 한다
        [Test]
        public void Tick_ActionOwnerBroken_StopsThenFiresOnRevive()
        {
            PlacedPart camp = PlaceBarracks(2f);
            Begin();
            SetBroken(camp);
            for (int i = 0; i < 50; i++) runner.Tick(0.1f);
            Assert.AreEqual(1, effect.Calls);
            typeof(PartDuelState).GetProperty(nameof(PartDuelState.IsBroken)).SetValue(camp.Duel, false);
            runner.Tick(0.1f);
            Assert.AreEqual(2, effect.Calls);
        }

        // 기다린 시간을 더하면 본 행동이 그만큼 빨라진다
        [Test]
        public void Hasten_Action_FiresEarlier()
        {
            PlacedPart camp = PlaceBarracks(10f);
            Begin();
            runner.Hasten(camp, 9.95d);
            runner.Tick(0.1f);
            Assert.AreEqual(2, effect.Calls);
        }

        // 본 행동을 가진 막사를 만들어 놓는다
        private PlacedPart PlaceBarracks(float interval)
        {
            BarracksPieceData data = ScriptableObject.CreateInstance<BarracksPieceData>();
            created.Add(data);
            SetField(data, "kind", EWagonPartKind.Barracks);
            SetField(data, "abilities", new List<PieceAbility> { new PieceAbility(interval, 1f, effect) });
            PlacedPart part = new PlacedPart(data, new Vector2Int(1, 1), 0);
            ((List<PlacedPart>)player.Placed).Add(part);
            return part;
        }

        // 조립 모델의 기물마다 몸을 만들어 한쪽을 준비한다
        private DuelTeam Team(WagonLayout layout, params PieceAbility[] passives)
        {
            List<PartBody> bodies = new List<PartBody>();
            foreach (PlacedPart part in layout.Placed)
            {
                GameObject item = new GameObject("Body");
                created.Add(item);
                PartBody body = item.AddComponent<PartBody>();
                typeof(PartBody).GetProperty(nameof(PartBody.Part)).SetValue(body, part);
                typeof(PartBody).GetProperty(nameof(PartBody.Stats)).SetValue(body, TestStats.Create());
                bodies.Add(body);
            }
            return new DuelTeam(layout, null, bodies, passives);
        }

        // 병사마다 횟수를 따로 세면 병사 하나에 한 번씩만 발동한다
        [Test]
        public void Tick_TimesPerUnit_FiresOncePerUnit()
        {
            PieceAbility ability = new PieceAbility(ETrigger.Hit, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect, 1);
            SetField(ability, "timesPerUnit", true);
            PlacedPart owner = Place(player, 2, 2, ability);
            Unit first = CreateUnit(10d);
            Unit second = CreateUnit(10d);
            Begin();
            foreach (Unit unit in new[] { first, first, second }) RaiseBy(ETrigger.Hit, owner, unit);
            Assert.AreEqual(2, effect.Calls);
        }

        // 병사가 받는 능력은 쓰러뜨린 그 병사만 가득 회복시킨다
        [Test]
        public void Tick_TargetsUnit_HealsOnlyThatUnit()
        {
            HealthEffect heal = new HealthEffect();
            SetField(heal, "ratio", 1f);
            PieceAbility ability = new PieceAbility(ETrigger.Killed, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, heal);
            SetField(ability, "targetsUnit", true);
            PlacedPart owner = Place(player, 2, 2, ability);
            Unit killer = CreateUnit(10d);
            Unit other = CreateUnit(10d);
            killer.Stats.Decrease(EStatType.Hp, 7d);
            other.Stats.Decrease(EStatType.Hp, 7d);
            Begin();
            RaiseBy(ETrigger.Killed, owner, killer);
            Assert.AreEqual(10d, killer.Hp);
            Assert.AreEqual(3d, other.Hp);
        }

        // 조용한 능력은 나온 병사에게 걸리지만 능력 발동 사건으로 세지 않는다
        [Test]
        public void Tick_QuietAbility_ShieldsUnitWithoutActivated()
        {
            PieceAbility ability = new PieceAbility(ETrigger.UnitSpawned, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, new InvincibleEffect());
            SetField(ability, "targetsUnit", true);
            SetField(ability, "quiet", true);
            PlacedPart owner = Place(player, 2, 2, ability);
            Place(player, 3, 3, new PieceAbility(ETrigger.Activated, ETriggerSide.Ours, ENeighborArea.All, 1f, ENeighborArea.Self, effect));
            Unit unit = CreateUnit(10d);
            Begin();
            RaiseBy(ETrigger.UnitSpawned, owner, unit);
            runner.Tick(0.1f);
            Assert.IsTrue(unit.Status.HasFlag(EStatusFlag.Invincible));
            Assert.AreEqual(0, effect.Calls);
        }

        // 능력이 한꺼번에 부른 병사도 모두 조용한 능력을 받는다
        [Test]
        public void Tick_QuietAbility_CoversAllUnitsSpawnedByEffect()
        {
            PieceAbility guard = new PieceAbility(ETrigger.UnitSpawned, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, new InvincibleEffect());
            SetField(guard, "targetsUnit", true);
            SetField(guard, "quiet", true);
            PlacedPart owner = Place(player, 2, 2, guard, new PieceAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect));
            Unit[] units = { CreateUnit(10d), CreateUnit(10d) };
            effect.OnApply = () => { foreach (Unit unit in units) runner.Events.Raise(new DuelEvent(ETrigger.UnitSpawned, EDuelSide.Player, owner, Vector3.zero, unit: unit)); };
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            runner.Tick(0.1f);
            foreach (Unit unit in units) Assert.IsTrue(unit.Status.HasFlag(EStatusFlag.Invincible));
        }

        // 그 병사가 일으킨 사건을 넣고 처리한다
        private void RaiseBy(ETrigger trigger, PlacedPart part, Unit unit)
        {
            runner.Events.Raise(new DuelEvent(trigger, EDuelSide.Player, part, Vector3.zero, unit: unit));
            runner.Tick(0.1f);
        }

        // 체력을 가득 채운 병사를 만든다
        private Unit CreateUnit(double hp)
        {
            GameObject item = new GameObject("Unit");
            created.Add(item);
            Unit unit = item.AddComponent<Unit>();
            StatContainer stats = new StatContainer();
            ModifierStat maxHp = new ModifierStat(EStatType.MaxHp, hp);
            stats.AddStat(maxHp);
            stats.AddStat(new ResourceStat(EStatType.Hp, maxHp));
            typeof(Combat.Entity).GetProperty(nameof(Combat.Entity.Stats)).SetValue(unit, stats);
            return unit;
        }

        // 같은 사건을 여러 번 일으키고 처리한다
        private void Raise(ETrigger trigger, EDuelSide side, PlacedPart part, int count)
        {
            for (int i = 0; i < count; i++) runner.Events.Raise(new DuelEvent(trigger, side, part, Vector3.zero));
            runner.Tick(0.1f);
        }

        // 능력을 가진 한 칸 기물을 만들어 놓는다
        private PlacedPart Place(WagonLayout layout, int x, int y, params PieceAbility[] abilities)
        {
            WagonPartData data = ScriptableObject.CreateInstance<WagonPartData>();
            created.Add(data);
            SetField(data, "kind", EWagonPartKind.Turret);
            SetField(data, "abilities", new List<PieceAbility>(abilities));
            PlacedPart part = new PlacedPart(data, new Vector2Int(x, y), 0);
            ((List<PlacedPart>)layout.Placed).Add(part);
            return part;
        }

        // 공격력 비율 강화를 만든다
        private static StatModifier Attack(double value)
        {
            return new StatModifier(EStatType.Attack, EStatModType.PercentAdd, value);
        }

        // 기물을 부서진 상태로 만든다
        private static void SetBroken(PlacedPart part)
        {
            typeof(PartDuelState).GetProperty(nameof(PartDuelState.IsBroken)).SetValue(part.Duel, true);
        }

        // 기물의 비공개 필드를 채운다
        private static void SetField(object target, string name, object value)
        {
            (target is WagonPartData ? typeof(WagonPartData) : target.GetType()).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }
    }
}
