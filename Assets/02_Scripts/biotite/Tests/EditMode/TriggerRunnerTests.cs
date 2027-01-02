using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Combat;
using Items;
using NUnit.Framework;
using Skills;
using Stats;
using UnityEditor;
using UnityEngine;
using CastleSystem;
using Object = UnityEngine.Object;

namespace RunSystem.Tests
{
    // TriggerRunner의 조건 판정·횟수·연쇄 제한과 StatBoosts 강화 규칙 검증
    public class TriggerRunnerTests
    {
        // 발동한 횟수와 받은 대상을 적어 두는 효과
        private class RecordEffect : TriggerEffect
        {
            public int Calls;
            public List<PlacedPart> Targets = new List<PlacedPart>();
            public Action OnApply;

            // 발동을 적고 정해 둔 일을 한다
            public override void Apply(TriggerContext context)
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

        // 즉시 발동한 횟수만 적는 행동
        private class RecordAction : IPartAction
        {
            public int Activated;
            public StatContainer UnitBonusStats => null;

            // 발동한 횟수를 적는다
            public void Activate(int count, double multiplier)
            {
                Activated += count;
            }

            // 전투 스탯은 쓰지 않는다
            public StatContainer GetCombatStats()
            {
                return null;
            }

            // 나머지 행동은 하지 않는다
            public void Tick(float deltaTime) { }
            public void SetActive(bool isOn) { }
            public void RefreshStats() { }
            public void Cancel() { }
            public void Dispose() { }
        }

        private readonly List<Object> created = new List<Object>();
        private CastleLayout player;
        private CastleLayout enemy;
        private TriggerRunner runner;
        private RecordEffect effect;

        // 빈 성 둘과 능력 실행기를 준비한다
        [SetUp]
        public void SetUp()
        {
            player = new CastleLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(2, 2), new EffectBank());
            enemy = new CastleLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(2, 2), player.EffectBank);
            runner = new TriggerRunner(new TriggerEventQueue());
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
            PlacedPart owner = Place(player, 2, 2, new TriggerAbility(ETrigger.UnitDied, ETriggerSide.Ours, ENeighborArea.All, 3, ENeighborArea.Self, effect));
            Begin();
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 7);
            Assert.AreEqual(2, effect.Calls);
        }

        // 능력이 발동할 때만 그 기물과 능력을 알린다
        [Test]
        public void OnFired_EveryThird_ReportsOwnerAndAbility()
        {
            TriggerAbility ability = new TriggerAbility(ETrigger.UnitDied, ETriggerSide.Ours, ENeighborArea.All, 3, ENeighborArea.Self, effect);
            PlacedPart owner = Place(player, 2, 2, ability);
            List<(EDuelSide, PlacedPart, TriggerAbility)> fired = new List<(EDuelSide, PlacedPart, TriggerAbility)>();
            runner.OnFired += (side, part, source) => fired.Add((side, part, source));
            Begin();
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 2);
            Assert.AreEqual(0, fired.Count);
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 1);
            Assert.AreEqual(1, fired.Count);
            Assert.AreEqual((EDuelSide.Player, owner, ability), fired[0]);
        }

        // 지원군도 받는 돌격 능력만 지원군이 나올 때 다시 발동한다
        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void Tick_Reinforced_FiresOnlyChargeAbilityForReinforced(bool isForReinforced, int expected)
        {
            TriggerAbility ability = new TriggerAbility(ETrigger.Charged, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect);
            FieldInfo flag = typeof(TriggerAbility).GetField("isForReinforced", BindingFlags.Instance | BindingFlags.NonPublic);
            flag.SetValue(ability, isForReinforced);
            PlacedPart owner = Place(player, 2, 2, ability);
            Begin();
            Raise(ETrigger.Reinforced, EDuelSide.Player, owner, 1);
            Assert.AreEqual(expected, effect.Calls);
        }

        // 작은 북은 별 칸 막사의 뭉친 병사에게만 공격력을 준다
        [TestCase(0, 4, 4)]
        [TestCase(0, 3, 0)]
        [TestCase(1, 4, 0)]
        public void Tick_SmallDrum_BoostsCrowdedStarSquad(int distance, int unitCount, int expected)
        {
            PieceData drum = AssetDatabase.LoadAssetAtPath<PieceData>("Assets/05_ScriptableObjects/Pieces/Part_SmallDrum.asset");
            PlacedPart owner = new PlacedPart(drum, new Vector2Int(3, 2), 0);
            ((List<PlacedPart>)player.Placed).Add(owner);
            player.EffectBank.Open(owner);
            Vector2Int position = owner.Position + owner.Stars[0] + Vector2Int.left * distance;
            PlacedPart squad = PlaceBarracks(position);
            List<Unit> units = new List<Unit>();
            for (int i = 0; i < unitCount; i++) units.Add(NewUnit(squad));
            runner.Begin(Team(EDuelSide.Player, player, NewCastle(units)), Team(EDuelSide.Enemy, enemy));
            runner.Tick(1.1f);
            Assert.AreEqual(expected, units.FindAll(HasDuelBoost).Count);
        }

        // 가장 많이 다친 병사는 남은 체력이 아니라 비율로 고른다
        [Test]
        public void Collect_MostHurt_PicksLowestRatio()
        {
            PlacedPart squad = PlaceBarracks(new Vector2Int(2, 2));
            Unit small = NewUnit(squad), big = NewUnit(squad);
            big.Stats.AddModifier(new StatModifier(EStatType.MaxHp, EStatModType.Flat, big.MaxHp * 9d), this);
            big.Refill();
            big.SetHpRatio(0.5f);
            object pick = new UnitPick();
            SetField(pick, "from", EUnitSource.Ours);
            SetField(pick, "order", EUnitOrder.MostHurt);
            SetField(pick, "count", 1);
            DuelTeam team = Team(EDuelSide.Player, player, NewCastle(new List<Unit> { small, big }));
            List<Unit> picked = ((UnitPick)pick).Collect(team, null, new TriggerEvent(ETrigger.UnitTick, EDuelSide.Player, squad, Vector3.zero), team.Bodies);
            Assert.Greater(big.Hp, small.Hp);
            CollectionAssert.AreEqual(new[] { big }, picked);
        }

        // 다른 막사의 지원군에는 돌격 능력이 발동하지 않는다
        [Test]
        public void Tick_ReinforcedByOtherBarracks_DoesNotFire()
        {
            TriggerAbility ability = new TriggerAbility(ETrigger.Charged, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect);
            FieldInfo flag = typeof(TriggerAbility).GetField("isForReinforced", BindingFlags.Instance | BindingFlags.NonPublic);
            flag.SetValue(ability, true);
            Place(player, 2, 2, ability);
            PlacedPart other = Place(player, 3, 2);
            Begin();
            Raise(ETrigger.Reinforced, EDuelSide.Player, other, 1);
            Assert.AreEqual(0, effect.Calls);
        }

        // 필요한 횟수는 적힌 값 그대로이고 1보다 작아지지 않는다
        [Test]
        public void Every_UsesWrittenValueButNotBelowOne()
        {
            TriggerAbility five = new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 5, ENeighborArea.Self, effect);
            TriggerAbility zero = new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 0, ENeighborArea.Self, effect);
            Assert.AreEqual(5, five.Every);
            Assert.AreEqual(1, zero.Every);
        }

        // 적 사건에 반응하는 능력은 우리 편 사건에 발동하지 않는다
        [Test]
        public void Tick_EnemySide_IgnoresOwnEvents()
        {
            PlacedPart owner = Place(player, 2, 2, new TriggerAbility(ETrigger.Struck, ETriggerSide.Enemy, ENeighborArea.All, 1, ENeighborArea.Self, effect));
            PlacedPart other = Place(enemy, 2, 2);
            Begin();
            Raise(ETrigger.Struck, EDuelSide.Player, owner, 1);
            Assert.AreEqual(0, effect.Calls);
            Raise(ETrigger.Struck, EDuelSide.Enemy, other, 1);
            Assert.AreEqual(1, effect.Calls);
        }

        // 이웃 사건에 반응하는 능력은 떨어진 기물과 자기 자신의 사건을 무시한다
        [Test]
        public void Tick_StarArea_OnlyReactsToNeighbors()
        {
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Star, 1, ENeighborArea.Self, effect));
            PlacedPart near = Place(player, 2, 1);
            PlacedPart far = Place(player, 4, 4);
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Raise(ETrigger.Fired, EDuelSide.Player, far, 1);
            Assert.AreEqual(0, effect.Calls);
            Raise(ETrigger.Fired, EDuelSide.Player, near, 1);
            Assert.AreEqual(1, effect.Calls);
        }

        // 효과는 범위 안의 기물만 받는다
        [Test]
        public void Tick_Targets_SkipOutOfArea()
        {
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Star, effect));
            PlacedPart near = Place(player, 2, 1);
            Place(player, 4, 4);
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            CollectionAssert.AreEqual(new[] { near }, effect.Targets);
        }

        // 횟수 제한이 있는 능력은 대결마다 그만큼만 발동한다
        [Test]
        public void Tick_MaxTimes_StopsUntilNextDuel()
        {
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect, 1));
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
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect));
            effect.OnApply = () => runner.TriggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Fired, EDuelSide.Player, owner, Vector3.zero));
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
                new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect),
                new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect));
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
            player.EffectBank.Of(owner).StatBoosts.AddRunBoost(Attack(0.01d));
            player.EffectBank.Of(owner).StatBoosts.AddRunBoost(Attack(0.01d));
            player.EffectBank.Of(owner).StatBoosts.AddDuelBoost(Attack(0.5d), 0f);
            runner.End();
            List<StatModifier> stats = new List<StatModifier>();
            player.EffectBank.Of(owner).StatBoosts.AppendTo(stats);
            Assert.AreEqual(1, stats.Count);
            Assert.AreEqual(0.02d, stats[0].Value, 0.0001d);
        }

        // 시간이 정해진 강화는 시간이 지나면 빠진다
        [Test]
        public void Tick_TimedBoost_ExpiresAfterDuration()
        {
            PlacedPart owner = Place(player, 1, 1);
            Begin();
            player.EffectBank.Of(owner).StatBoosts.AddDuelBoost(Attack(0.5d), 1f);
            List<StatModifier> stats = new List<StatModifier>();
            runner.Tick(0.5f);
            player.EffectBank.Of(owner).StatBoosts.AppendTo(stats);
            Assert.AreEqual(1, stats.Count);
            runner.Tick(0.6f);
            stats.Clear();
            player.EffectBank.Of(owner).StatBoosts.AppendTo(stats);
            Assert.AreEqual(0, stats.Count);
        }

        // 칙령은 기물 없이도 우리 편 어디서 난 사건이든 센다
        [Test]
        public void Trait_CountsEventsFromAnyOwnPart()
        {
            PlacedPart part = Place(player, 0, 0);
            TriggerAbility trait = new TriggerAbility(ETrigger.UnitDied, ETriggerSide.Ours, ENeighborArea.All, 3, ENeighborArea.All, effect);
            runner.Begin(Team(EDuelSide.Player, player, trait), Team(EDuelSide.Enemy, enemy));
            runner.Tick(0.1f);
            Raise(ETrigger.UnitDied, EDuelSide.Enemy, null, 3);
            Assert.AreEqual(0, effect.Calls);
            Raise(ETrigger.UnitDied, EDuelSide.Player, part, 3);
            Assert.AreEqual(1, effect.Calls);
        }

        // 조용한 능력은 쉬는 시간 없이 이어지지만 연쇄 8단계에서 끊긴다
        [Test]
        public void Tick_QuietSelfChain_StopsAtMaxDepth()
        {
            TriggerAbility ability = new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect);
            SetField(ability, "isQuiet", true);
            PlacedPart owner = Place(player, 1, 1, ability);
            effect.OnApply = () => runner.TriggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Fired, EDuelSide.Player, owner, Vector3.zero));
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            for (int i = 0; i < 30; i++) runner.Tick(0.1f);
            Assert.AreEqual(9, effect.Calls);
        }

        // 늦게 나오는 효과는 정한 시간이 지나야 나온다
        [Test]
        public void Tick_Delay_AppliesAfterSeconds()
        {
            TriggerAbility ability = new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect);
            SetField(ability, "delay", 1f);
            PlacedPart owner = Place(player, 1, 1, ability);
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            runner.Tick(0.5f);
            Assert.AreEqual(0, effect.Calls);
            runner.Tick(0.6f);
            Assert.AreEqual(1, effect.Calls);
        }

        // 다시 발동은 대상 기물의 대결 시작 능력만 한 번 더 낸다
        [Test]
        public void Replay_FiresOnlyStartAbilitiesOfTargets()
        {
            RecordEffect fired = new RecordEffect();
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Star, new ReplayStartEffect()));
            Place(player, 2, 1,
                new TriggerAbility(ETrigger.DuelStart, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, effect),
                new TriggerAbility(ETrigger.UnitDied, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, fired));
            Begin();
            Assert.AreEqual(1, effect.Calls);
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Assert.AreEqual(2, effect.Calls);
            Assert.AreEqual(0, fired.Calls);
        }

        // 효과를 내면 그 능력과 받은 대상을 알린다
        [Test]
        public void Apply_ShownAbility_RaisesApplied()
        {
            List<PlacedPart> owners = new List<PlacedPart>();
            runner.OnApplied += (ability, context) => owners.Add(context.Owner);
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.DuelStart, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, effect));
            Begin();
            CollectionAssert.AreEqual(new[] { owner }, owners);
        }

        // 효과가 일으킨 사건은 능력을 가진 편에서 난 것이 된다
        [Test]
        public void RaisedEvent_ComesFromOwnersSide()
        {
            ChangeHpEffect heal = new ChangeHpEffect();
            SetField(heal, "amount", 1f);
            RecordEffect ours = new RecordEffect();
            PlacedPart foe = Place(enemy, 2, 2, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Star, heal));
            Place(player, 1, 1,
                new TriggerAbility(ETrigger.Healed, ETriggerSide.Enemy, ENeighborArea.All, 1, ENeighborArea.Self, effect),
                new TriggerAbility(ETrigger.Healed, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, ours));
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Enemy, foe, 1);
            runner.Tick(0.1f);
            Assert.AreEqual(1, effect.Calls);
            Assert.AreEqual(0, ours.Calls);
        }

        // 바치기는 가장 많이 다친 병사만 쓰러뜨리고, 더 다친 자기 막사 병사와 큰 병사는 건너뛴다
        [Test]
        public void SacrificeHurt_SkipsOwnSquadAndGiant_KillsMostHurt()
        {
            PlacedPart priests = PlaceSacrificer();
            PlacedPart squad = PlaceBarracks(new Vector2Int(3, 3));
            PlacedPart giants = PlaceBarracks(new Vector2Int(0, 3));
            SetField(((BarracksPieceData)giants.Data).UnitData, "type", EUnitType.Giant);
            Unit priest = NewHurtUnit(priests, 0.1f);
            Unit giant = NewHurtUnit(giants, 0.2f);
            Unit light = NewHurtUnit(squad, 0.8f);
            Unit heavy = NewHurtUnit(squad, 0.3f);
            BeginWith(new List<Unit> { priest, giant, light, heavy });
            Raise(ETrigger.Fired, EDuelSide.Player, priests, 1);
            Assert.IsTrue(heavy.IsDead);
            Assert.IsFalse(priest.IsDead);
            Assert.IsFalse(giant.IsDead);
            Assert.IsFalse(light.IsDead);
        }

        // 자기 막사의 병사만 남으면 아무도 바치지 않는다
        [Test]
        public void SacrificeHurt_OnlyOwnSquad_KillsNobody()
        {
            PlacedPart priests = PlaceSacrificer();
            Unit priest = NewHurtUnit(priests, 0.1f);
            BeginWith(new List<Unit> { priest });
            Raise(ETrigger.Fired, EDuelSide.Player, priests, 1);
            Assert.IsFalse(priest.IsDead);
        }

        // 공격할 때마다 병사를 바치는 막사를 놓는다
        private PlacedPart PlaceSacrificer()
        {
            PlacedPart priests = PlaceBarracks();
            TriggerAbility ability = new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, new SacrificeHurtEffect());
            SetField(priests.Data, "abilities", new List<TriggerAbility> { ability });
            return priests;
        }

        // 체력이 그 비율만 남은 병사를 만든다
        private Unit NewHurtUnit(PlacedPart squad, float hpRatio)
        {
            Unit unit = NewUnit(squad);
            unit.SetHpRatio(hpRatio);
            return unit;
        }

        // 그 병사들을 거느리고 대결을 시작한다
        private void BeginWith(List<Unit> units)
        {
            CastleController castleController = NewCastle(units);
            runner.Begin(Team(EDuelSide.Player, player, castleController), Team(EDuelSide.Enemy, enemy));
            runner.Tick(0.1f);
        }

        // 계약 사제는 8초마다 다친 병사 하나를 바치고 남은 병사 모두의 공격력을 올린다
        [Test]
        public void Tick_PactPriests_SacrificesOneAndBoostsRest()
        {
            const float INTERVAL = 8.1f;   // 한 번 발동할 시간 (초)
            PlacedPart priests = PlaceAsset("Part_PactPriests");
            PlacedPart squad = PlaceBarracks(new Vector2Int(4, 4));
            Unit priest = NewMainUnit(priests);
            Unit hurt = NewHurtUnit(squad, 0.3f);
            Unit healthy = NewHurtUnit(squad, 1f);
            BeginWith(new List<Unit> { priest, hurt, healthy });
            runner.Tick(INTERVAL);
            Assert.IsTrue(hurt.IsDead);
            Assert.IsFalse(priest.IsDead);
            Assert.IsTrue(HasDuelBoost(priest));
            Assert.IsTrue(HasDuelBoost(healthy));
        }

        // 달의 무희는 여럿이어도 회피가 겹치지 않고, 회피한 병사만 빨라진다
        [Test]
        public void Tick_MoonDancers_GivesEvasionOnceAndSpeedsEvader()
        {
            const float INTERVAL = 1.1f;   // 한 번 발동할 시간 (초)
            PlacedPart dancers = PlaceAsset("Part_MoonDancers");
            Unit first = NewMainUnit(dancers);
            Unit second = NewMainUnit(dancers);
            const double EVASION = 0.15d;  // 받을 회피
            _ = new StatusStatApplier(second.Status, second.Stats);
            double before = second.Stats.GetValue(EStatType.Evasion);
            BeginWith(new List<Unit> { first, second });
            runner.Tick(INTERVAL);
            Assert.AreEqual(before + EVASION, second.Stats.GetValue(EStatType.Evasion), 0.001d);
            RaiseBy(ETrigger.Evaded, null, second);
            CollectionAssert.AreEqual(new[] { EStatType.ActionSpeed }, BoostTypes(second));
            Assert.AreEqual(0, BoostTypes(first).Count);
        }

        // 점쟁이는 여럿이어도 6초마다 막사에서 주사위를 한 번만 굴린다
        [Test]
        public void Tick_FortuneTellers_RollsOncePerSquad()
        {
            const float INTERVAL = 6.1f;   // 한 번 발동할 시간 (초)
            PlacedPart tellers = PlaceRecorded("Part_FortuneTellers", effect);
            BeginWith(new List<Unit> { NewMainUnit(tellers), NewMainUnit(tellers) });
            runner.Tick(INTERVAL);
            runner.Tick(0.1f);
            Assert.AreEqual(1, effect.Calls);
        }

        // 자폭하는 병사는 쓰러질 때 자기 공격력으로 터지는 스킬을 가진다
        [TestCase("PowderCarriers")]
        [TestCase("SuicideImpDen")]
        [TestCase("ClockworkBeetleDen")]
        public void Assets_SelfDestructUnit_BlastsOnDeath(string name)
        {
            UnitData unitData = AssetDatabase.LoadAssetAtPath<UnitData>($"Assets/05_ScriptableObjects/Units/Unit_{name}.asset");
            Assert.IsTrue(unitData.IsSelfDestruct);
            Assert.IsTrue(unitData.Abilities.Any(ability => ability.Trigger == ETrigger.UnitDied && ability.Effects.Any(blast => blast is BlastEffect)));
        }

        // 쓰러진 병사의 공격력으로 터지는 폭발은 그 자리에서 한 번 난다
        [Test]
        public void UnitDied_UnitAttackBlast_BlastsOnce()
        {
            BlastEffect blast = new BlastEffect();
            SetField(blast, "isUnitAttack", true);
            PlacedPart den = PlaceBarracks(new Vector2Int(1, 1));
            SetField(den.Data, "abilities", new List<TriggerAbility> { new TriggerAbility(ETrigger.UnitDied, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, blast) });
            Unit fallen = NewMainUnit(den);
            Place(player, 4, 4, new TriggerAbility(ETrigger.Blasted, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, effect));
            BeginWith(new List<Unit> { fallen });
            runner.TriggerEventQueue.Enqueue(new TriggerEvent(ETrigger.UnitDied, EDuelSide.Player, den, Vector3.zero, fallen));
            runner.Tick(0.1f);
            runner.Tick(0.1f);
            Assert.AreEqual(1, effect.Calls);
        }

        // 자폭은 반경 안의 성벽을 그 병사의 공격력과 성벽 피해만큼 깎고, 반경 밖의 성벽은 그대로 둔다
        [TestCase(1f, 1d)]
        [TestCase(3f, 0d)]
        public void BlastApply_SelfDestruct_DamagesWallInRadius(float distance, double rate)
        {
            const double WALL_RATE = 2d;   // 성벽에 주는 피해 배율
            Unit fallen = NewMainUnit(PlaceBarracks());
            StatContainer stats = fallen.Stats;
            stats.AddModifier(new StatModifier(EStatType.WallDamage, EStatModType.Flat, WALL_RATE - stats.GetValue(EStatType.WallDamage)), this);
            double expected = stats.GetValue(EStatType.Attack) * stats.GetValue(EStatType.Damage) * fallen.DamageRate * WALL_RATE;
            Assert.Greater(expected, 0d);
            Castle wall = BlastAtOrigin(fallen, true, distance);
            Assert.AreEqual(expected * rate, wall.MaxHp - wall.Hp, 0.001d);
        }

        // 자폭이 아닌 능력의 폭발은 적 병사만 맞히고 성벽은 깎지 않는다
        [Test]
        public void BlastApply_Ability_DamagesUnitsOnly()
        {
            Unit foe = NewFoe(1f);
            Castle wall = BlastAtOrigin(NewMainUnit(PlaceBarracks()), false, 1f, foe);
            Assert.Less(foe.Hp, foe.MaxHp);
            Assert.AreEqual(wall.MaxHp, wall.Hp);
        }

        // 중심은 반경 밖이어도 몸이 반경에 걸친 병사는 폭발에 맞는다
        [TestCase(0.5f, true)]
        [TestCase(0.1f, false)]
        public void BlastApply_BodyTouchesRadius_Hits(float bodyRadius, bool isHit)
        {
            const float OUTSIDE = 1.8f;   // 폭발 반경보다 조금 먼 거리 (m)
            Unit foe = NewFoe(OUTSIDE);
            CapsuleCollider capsuleCollider = foe.gameObject.AddComponent<CapsuleCollider>();
            capsuleCollider.radius = bodyRadius;
            SetField(foe, "capsuleCollider", capsuleCollider);
            BlastAtOrigin(NewMainUnit(PlaceBarracks()), true, OUTSIDE, foe);
            Assert.AreEqual(isHit, foe.Hp < foe.MaxHp);
        }

        // 자폭은 병사의 공격이라 반사에 막히고, 능력의 폭발은 막히지 않는다
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void BlastApply_ReflectingFoe_BlocksOnlySelfDestruct(bool isUnitAttack, bool isHit)
        {
            Unit foe = NewFoe(1f);
            ArmyDefence armyDefence = new ArmyDefence();
            typeof(ArmyDefence).GetProperty(nameof(ArmyDefence.ReflectChance)).SetValue(armyDefence, 1d);
            SetField(foe, "defence", armyDefence);
            BlastAtOrigin(NewMainUnit(PlaceBarracks()), isUnitAttack, 1f, foe);
            Assert.AreEqual(isHit, foe.Hp < foe.MaxHp);
        }

        // 원점에서 그만큼 떨어진 적 병사를 만든다
        private Unit NewFoe(float distance)
        {
            Unit foe = NewMainUnit(PlaceBarracks(new Vector2Int(3, 3)));
            foe.transform.position = Vector3.right * distance;
            return foe;
        }

        // 적 병사와 그만큼 떨어진 적 성벽을 세우고, 쓰러진 병사의 폭발을 원점에서 터뜨린 뒤 그 성벽의 성을 준다
        private Castle BlastAtOrigin(Unit fallen, bool isUnitAttack, float wallDistance, params Unit[] foes)
        {
            const double WALL_HP = 100000d;   // 한 번에 부서지지 않을 성벽 체력
            fallen.Stats.Decrease(EStatType.Hp, fallen.Hp);
            CastleController ours = NewCastle(new List<Unit>());
            CastleController theirs = NewCastle(new List<Unit>(foes));
            Castle wall = theirs.Castle;
            wall.WallHp = WALL_HP;
            wall.Refill();
            GameObject point = new GameObject("WallSpot");
            created.Add(point);
            point.transform.position = Vector3.right * wallDistance;
            WallSpot wallSpot = point.AddComponent<WallSpot>();
            wallSpot.Init(wall);
            wall.SetWall(new[] { wallSpot });
            typeof(CastleController).GetProperty(nameof(CastleController.Hostiles)).SetValue(ours, new List<Entity>(foes) { wall });
            BlastEffect blast = new BlastEffect();
            SetField(blast, "isUnitAttack", isUnitAttack);
            TriggerEvent died = new TriggerEvent(ETrigger.UnitDied, EDuelSide.Player, fallen.Part, Vector3.zero, fallen);
            blast.Apply(new TriggerContext(runner.TriggerEventQueue, null, Team(EDuelSide.Player, player, ours), Team(EDuelSide.Enemy, enemy, theirs), fallen.Part, died, null, null, 1, 1d));
            return wall;
        }

        // 막사 에셋을 베껴 놓고 주사위 대신 기록하는 효과를 내게 한다 (에셋은 그대로 둔다)
        private PlacedPart PlaceRecorded(string name, TriggerEffect recorded)
        {
            BarracksPieceData barracks = Object.Instantiate(AssetDatabase.LoadAssetAtPath<BarracksPieceData>($"Assets/05_ScriptableObjects/Pieces/{name}.asset"));
            UnitData unitData = Object.Instantiate(barracks.UnitData);
            List<SkillData> skills = new List<SkillData>();
            foreach (SkillData original in unitData.Skills)
            {
                if (!original.Ability.Effects.Any(rolled => rolled is DiceEffect)) continue;
                SkillData skill = Object.Instantiate(original);
                SetField(skill.Ability, "effects", new List<TriggerEffect> { recorded });
                skills.Add(skill);
                created.Add(skill);
            }
            SetField(unitData, "skills", skills);
            typeof(BarracksPieceData).GetField("unitData", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(barracks, unitData);
            created.Add(unitData);
            created.Add(barracks);
            PlacedPart part = new PlacedPart(barracks, new Vector2Int(1, 1), 0);
            ((List<PlacedPart>)player.Placed).Add(part);
            player.EffectBank.Open(part);
            return part;
        }

        // 성녀는 때리지 않고 6초마다 다친 병사를 회복하고 보호막을 준다
        [Test]
        public void Tick_Saintess_HealsAndShieldsWithoutAttack()
        {
            const float INTERVAL = 6.1f;   // 한 번 발동할 시간 (초)
            const double HEALED = 0.4d;    // 30%에서 10% 회복한 비율
            const double SHIELD = 0.1d;    // 채울 보호막 비율
            PlacedPart church = PlaceAsset("Part_Saintess");
            Unit hurt = NewHurtUnit(PlaceBarracks(new Vector2Int(4, 4)), 0.3f);
            BeginWith(new List<Unit> { NewMainUnit(church), hurt });
            runner.Tick(INTERVAL);
            Assert.IsNull(((BarracksPieceData)church.Data).UnitData.Attack);
            Assert.AreEqual(HEALED, hurt.Hp / hurt.MaxHp, 0.001d);
            Assert.AreEqual(SHIELD, hurt.Shield / hurt.MaxHp, 0.001d);
        }

        // 치유하는 병사는 공격하지 않지만 시간마다 쓰는 스킬은 남아 있다
        [TestCase("Part_Herbalists")]
        [TestCase("Part_PilgrimTent")]
        [TestCase("Part_SupplyBarracks")]
        public void Attack_Healers_HaveSkillOnly(string name)
        {
            UnitData unitData = ((BarracksPieceData)PlaceAsset(name).Data).UnitData;
            Assert.IsNull(unitData.Attack);
            Assert.AreEqual(ETrigger.UnitTick, unitData.Abilities.Single().Trigger);
        }

        // 제물을 바치는 기물은 대결을 시작할 때 부대 체력을 그 비율만큼 낸다
        [TestCase("Part_DemonKingThrone", 0.85d)]
        [TestCase("Part_SacrificeDais", 0.9d)]
        [TestCase("Part_MonarchCannon", 0.9d)]
        public void DuelStart_SacrificePieces_PayArmyHp(string name, double expected)
        {
            PlaceAsset(name);
            Unit unit = NewHurtUnit(PlaceBarracks(new Vector2Int(4, 4)), 1f);
            CastleController castleController = NewCastle(new List<Unit> { unit });
            castleController.Army.Health.Refill(unit.MaxHp);
            runner.Begin(Team(EDuelSide.Player, player, castleController), Team(EDuelSide.Enemy, enemy));
            runner.Tick(0.1f);
            castleController.Army.Health.Begin();
            Assert.AreEqual(expected, unit.Hp / unit.MaxHp, 0.001d);
        }

        // 대주술사가 살아 있으면 절반 아래가 된 병사만 무적이 되고 공격력이 오른다
        [Test]
        public void Halved_GreatShaman_ProtectsOnlyThatUnit()
        {
            PlacedPart tent = PlaceAsset("Part_GreatShaman");
            PlacedPart squad = PlaceBarracks(new Vector2Int(4, 4));
            Unit halved = NewHurtUnit(squad, 0.4f);
            Unit other = NewHurtUnit(squad, 1f);
            BeginWith(new List<Unit> { NewMainUnit(tent), halved, other });
            RaiseBy(ETrigger.UnitHalved, squad, halved);
            Assert.IsTrue(halved.Status.Has(EStatus.Invincible));
            CollectionAssert.AreEqual(new[] { EStatType.Attack }, BoostTypes(halved));
            Assert.IsFalse(other.Status.Has(EStatus.Invincible));
        }

        // 대주술사가 없으면 절반 아래가 되어도 아무 일이 없다
        [Test]
        public void Halved_GreatShamanFallen_DoesNothing()
        {
            PlaceAsset("Part_GreatShaman");
            PlacedPart squad = PlaceBarracks(new Vector2Int(4, 4));
            Unit halved = NewHurtUnit(squad, 0.4f);
            BeginWith(new List<Unit> { halved });
            RaiseBy(ETrigger.UnitHalved, squad, halved);
            Assert.IsFalse(halved.Status.Has(EStatus.Invincible));
        }

        // 증기 방패차는 4m 안의 병사만 원거리 피해를 줄이고 8초마다 보호막을 준다
        [Test]
        public void Tick_SteamShieldWagon_CoversOnlyNearUnits()
        {
            const float FAR = 5f;          // 닿지 않는 거리 (m)
            const float INTERVAL = 8.1f;   // 보호막까지의 시간 (초)
            const double SHIELD = 0.15d;   // 채울 보호막 비율
            PlacedPart garage = PlaceAsset("Part_SteamShieldWagon");
            PlacedPart squad = PlaceBarracks(new Vector2Int(4, 4));
            Unit near = NewHurtUnit(squad, 1f);
            Unit far = NewHurtUnit(squad, 1f);
            far.transform.position += Vector3.right * FAR;
            BeginWith(new List<Unit> { NewMainUnit(garage), near, far });
            runner.Tick(INTERVAL);
            Assert.IsTrue(near.Status.Has(EStatus.RangedGuard));
            Assert.AreEqual(SHIELD, near.Shield / near.MaxHp, 0.001d);
            Assert.IsFalse(far.Status.Has(EStatus.RangedGuard));
            Assert.AreEqual(0d, far.Shield);
        }

        // 영혼 인도자는 병사가 쓰러질 때마다 가까운 병사 하나를 키우고 1.9배에서 멈춘다
        [Test]
        public void UnitDied_SoulGuide_GrowsNearUnitUpToLimit()
        {
            const int DEATHS = 40;           // 두 병사가 모두 한도까지 크고도 남는 횟수
            const double LIMIT = 1.9d;       // 커질 수 있는 최대 배율
            PlacedPart boat = PlaceAsset("Part_SoulGuide");
            PlacedPart squad = PlaceBarracks(new Vector2Int(4, 4));
            Unit guide = NewMainUnit(boat);
            Unit near = NewHurtUnit(squad, 1f);
            BeginWith(new List<Unit> { guide, near });
            RaiseBy(ETrigger.UnitDied, squad, null);
            Assert.AreEqual(2.3d, guide.Strength + near.Strength, 0.001d);
            for (int i = 0; i < DEATHS; i++) RaiseBy(ETrigger.UnitDied, squad, null);
            Assert.AreEqual(LIMIT, near.Strength, 0.001d);
        }

        // 세계수의 여사제는 치명타마다 가장 다친 병사를 회복하고 20번째에 막사의 치명타 확률을 올린다
        [Test]
        public void Critical_WorldTreePriestess_HealsAndRaisesCritChance()
        {
            const int CRITS = 20;            // 확률이 오르는 치명타 수
            const double CHANCE = 0.05d;     // 오를 확률
            PlacedPart tree = PlaceAsset("Part_WorldTreePriestess");
            PlacedPart squad = PlaceBarracks(new Vector2Int(4, 4));
            Unit hurt = NewHurtUnit(squad, 0.3f);
            BeginWith(new List<Unit> { NewMainUnit(tree), hurt });
            RaiseBy(ETrigger.Critical, squad, hurt);
            Assert.AreEqual(0.38d, hurt.Hp / hurt.MaxHp, 0.001d);
            Assert.AreEqual(0d, SumBoosts(squad, EStatType.CritChance), 0.001d);
            for (int i = 1; i < CRITS; i++) RaiseBy(ETrigger.Critical, squad, hurt);
            Assert.AreEqual(CHANCE, SumBoosts(squad, EStatType.CritChance), 0.001d);
        }

        // 지옥 여제는 병사 10%가 쓰러질 때마다 막사 공격력을 60%까지 올린다
        [Test]
        public void UnitsLost_HellEmpress_RaisesAttackUpToLimit()
        {
            const int STEPS = 12;            // 한도를 넘기는 횟수
            const double STEP = 0.06d;       // 한 번에 오를 비율
            const double LIMIT = 0.6d;       // 최대 비율
            PlacedPart throne = PlaceAsset("Part_HellEmpress");
            PlacedPart squad = PlaceBarracks(new Vector2Int(4, 4));
            BeginWith(new List<Unit> { NewMainUnit(throne) });
            RaiseBy(ETrigger.UnitsLost, null, null);
            Assert.AreEqual(STEP, SumBoosts(squad, EStatType.Attack), 0.001d);
            for (int i = 1; i < STEPS; i++) RaiseBy(ETrigger.UnitsLost, null, null);
            Assert.AreEqual(LIMIT, SumBoosts(squad, EStatType.Attack), 0.001d);
        }

        // 지옥 여제가 쓰러지면 남은 병사가 무적이 되고, 다른 병사가 쓰러질 때는 아니다
        [Test]
        public void UnitDied_HellEmpress_GrantsInvincibleOnOwnDeath()
        {
            PlacedPart throne = PlaceAsset("Part_HellEmpress");
            PlacedPart squad = PlaceBarracks(new Vector2Int(4, 4));
            Unit left = NewHurtUnit(squad, 1f);
            BeginWith(new List<Unit> { left });
            RaiseBy(ETrigger.UnitDied, squad, null);
            Assert.IsFalse(left.Status.Has(EStatus.Invincible));
            RaiseBy(ETrigger.UnitDied, throne, null);
            Assert.IsTrue(left.Status.Has(EStatus.Invincible));
        }

        // 새싹 룬석은 대결을 시작할 때 지난 판만큼 쌓인 체력을 별 칸 막사의 병사에게만 주고, 대결이 끝나면 사라진다
        [TestCase(1, 0.03d)]
        [TestCase(3, 0.09d)]
        public void DuelStart_SproutRunestone_GrowsOnlyUnitHp(int growth, double expected)
        {
            PlacedPart rune = PlaceAsset("Part_SproutRunestone");
            typeof(PlacedPart).GetProperty(nameof(PlacedPart.Growth)).SetValue(rune, growth);
            PlacedPart camp = PlaceBarracks(rune.Position + rune.Stars[0]);
            PlacedPart turret = Place(player, 4, 4);
            Assert.AreEqual(0d, SumUnitHp(camp), 0.0001d);
            Begin();
            Assert.AreEqual(expected, SumUnitHp(camp), 0.0001d);
            Assert.AreEqual(0d, SumUnitHp(turret), 0.0001d);
            runner.End();
            Assert.AreEqual(0d, SumUnitHp(camp), 0.0001d);
        }

        // 막사의 병사가 받은 최대 체력 비율을 더한다
        private double SumUnitHp(PlacedPart part)
        {
            return player.EffectBank.Of(part).ActionStats.Where(stat => stat.Type == EStatType.MaxHp).Sum(stat => stat.Value);
        }

        // 마나 초롱은 대결을 시작할 때 별 칸 포탑에만 공격력을 준다
        [Test]
        public void DuelStart_ManaLantern_BoostsOnlyStarTurret()
        {
            PlacedPart lantern = PlaceAsset("Part_ManaLantern");
            Vector2Int star = lantern.Position + lantern.Stars[0];
            PlacedPart near = Place(player, star.x, star.y);
            PlacedPart far = Place(player, 4, 4);
            Begin();
            Assert.AreEqual(0.08d, SumBoosts(near, EStatType.Attack), 0.0001d);
            Assert.AreEqual(0d, SumBoosts(far, EStatType.Attack), 0.0001d);
        }

        // 불의 혀를 받은 포탑은 이번 대결 동안 화상 걸린 적에게만 더 아프다
        [TestCase(EStatus.Burn, 1.15d)]
        [TestCase(EStatus.Slow, 1d)]
        public void DuelStart_TongueOfFire_HurtsBurningMore(EStatus status, double expected)
        {
            PlacedPart tongue = PlaceAsset("Part_TongueOfFire");
            Vector2Int star = tongue.Position + tongue.Stars[0];
            PlacedPart turret = Place(player, star.x, star.y);
            Begin();
            Unit target = NewUnit(PlaceBarracks(new Vector2Int(4, 4)));
            target.Status.TryAdd(status, 1d, null);
            Assert.AreEqual(expected, DamageRate(turret, target), 0.0001d);
            runner.End();
            Assert.AreEqual(1d, DamageRate(turret, target), 0.0001d);
        }

        // 그 기물이 그 병사를 때릴 때 효과들이 정한 피해 배율을 구한다
        private double DamageRate(PlacedPart part, Unit target)
        {
            AttackDraft draft = new AttackDraft();
            draft.Reset(target, 10d, 10d, 1);
            player.EffectBank.Of(part).ModifyAttack(draft);
            return draft.Get(EStatType.Damage, 1d);
        }

        // 대결 시작 능력은 "능력 발동"으로 세지 않고 다른 능력은 센다
        [TestCase(ETrigger.DuelStart, 0)]
        [TestCase(ETrigger.Charged, 1)]
        public void Tick_StartAbility_IsNotCountedAsActivation(ETrigger trigger, int expected)
        {
            Place(player, 1, 1, new TriggerAbility(trigger, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, new RecordEffect()));
            Place(player, 3, 3, new TriggerAbility(ETrigger.Activated, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, effect));
            Begin();
            if (trigger != ETrigger.DuelStart) runner.Announce(trigger);
            for (int i = 0; i < 5; i++) runner.Tick(0.1f);
            Assert.AreEqual(expected, effect.Calls);
        }

        // 막사에 이번 대결 동안 쌓인 그 스탯의 합을 구한다
        private double SumBoosts(PlacedPart part, EStatType type)
        {
            List<StatModifier> boosts = new List<StatModifier>();
            player.EffectBank.Of(part).StatBoosts.AppendTo(boosts);
            double sum = 0d;
            foreach (StatModifier boost in boosts) if (boost.Type == type) sum += boost.Value;
            return sum;
        }

        // 저장된 기물 에셋을 우리 판에 놓는다
        private PlacedPart PlaceAsset(string name)
        {
            PieceData data = AssetDatabase.LoadAssetAtPath<PieceData>($"Assets/05_ScriptableObjects/Pieces/{name}.asset");
            PlacedPart part = new PlacedPart(data, new Vector2Int(1, 1), 0);
            ((List<PlacedPart>)player.Placed).Add(part);
            player.EffectBank.Open(part);
            return part;
        }

        // 막사가 부대로 내보낸 병사를 만든다
        private Unit NewMainUnit(PlacedPart squad)
        {
            Unit unit = NewUnit(squad);
            typeof(Unit).GetProperty(nameof(Unit.IsMain)).SetValue(unit, true);
            return unit;
        }

        // 이번 대결에 받은 강화의 스탯 종류를 모은다
        private static List<EStatType> BoostTypes(Unit unit)
        {
            List<StatModifier> boosts = new List<StatModifier>();
            unit.Boosts.AppendTo(boosts);
            return boosts.ConvertAll(boost => boost.Type);
        }

        // 필요한 횟수를 줄이는 강화는 2번 아래로는 줄이지 못한다
        [Test]
        public void CountCut_LowersNeededCountDownToTwo()
        {
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 5, ENeighborArea.Self, effect));
            AddBoost(owner, new StatModifier(EStatType.CountCut, EStatModType.Flat, 10d));
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Assert.AreEqual(0, effect.Calls);
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Assert.AreEqual(1, effect.Calls);
        }

        // 대결이 오래되면 우리 병사 죽음 하나를 둘로 센다
        [Test]
        public void DeathDouble_AfterTime_CountsDeathTwice()
        {
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.UnitDied, ETriggerSide.Ours, ENeighborArea.All, 2, ENeighborArea.Self, effect));
            AddBoost(owner, new StatModifier(EStatType.DeathDouble, EStatModType.Flat, 2d));
            Begin();
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 1);
            Assert.AreEqual(0, effect.Calls);
            runner.Tick(2f);
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 1);
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 1);
            Assert.AreEqual(2, effect.Calls);
        }

        // 게임 끝까지 남는 강화를 기물에 준다
        private void AddBoost(PlacedPart part, StatModifier stat)
        {
            player.EffectBank.Of(part).StatBoosts.AddRunBoost(stat);
        }

        // 그 스탯을 더하는 강화 효과를 만든다
        private static StatBoostEffect BoostEffect(EStatType type, double value)
        {
            StatBoostEffect boost = new StatBoostEffect();
            SetField(boost, "stat", new StatModifier(type, EStatModType.Flat, value));
            return boost;
        }

        // 수치 배율은 놓은 차례와 상관없이 먼저 걸려 강화를 키우고, 정해진 값은 그대로다
        [Test]
        public void DuelStart_PowerBoost_ScalesBoostsExceptFixed()
        {
            StatBoostEffect fixedCap = BoostEffect(EStatType.DamageCap, 15d);
            SetField(fixedCap, "isPowerIgnored", true);
            PlacedPart part = Place(player, 1, 1,
                new TriggerAbility(ETrigger.DuelStart, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, BoostEffect(EStatType.Thorns, 2d)),
                new TriggerAbility(ETrigger.DuelStart, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, fixedCap));
            PowerBoostEffect power = new PowerBoostEffect();
            SetField(power, "ratio", 1f);
            Place(player, 2, 1, new TriggerAbility(ETrigger.DuelStart, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Star, power));
            Begin();
            EffectAccount account = player.EffectBank.Of(part);
            Assert.AreEqual(4d, account.Thorns, 0.0001d);
            Assert.AreEqual(15d, account.Get(EStatType.DamageCap), 0.0001d);
            runner.End();
            Assert.AreEqual(1d, account.Power);
            Assert.AreEqual(0d, account.Thorns, 0.0001d);
        }

        // 운명을 건 선장은 대결을 시작하면 주사위를 두 번 굴리게 하고, 끝나면 사라진다
        [Test]
        public void DuelStart_FateGambler_GivesDiceAdvantage()
        {
            PlacedPart captain = PlaceAsset("Part_FateGamblerCaptain");
            Begin();
            Assert.Greater(player.EffectBank.Of(captain).Get(EStatType.DiceAdvantage), 0d);
            runner.End();
            Assert.AreEqual(0d, player.EffectBank.Of(captain).Get(EStatType.DiceAdvantage));
        }

        // 회복과 보호막은 양과 상관없이 효과가 나올 때마다 한 번씩 더해 센다
        [Test]
        public void Recovered_HealAndShield_CountsEachOnce()
        {
            ChangeHpEffect heal = new ChangeHpEffect();
            SetField(heal, "amount", 3f);
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.UnitSpawned, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, heal));
            SetField(owner.Data.Abilities[0], "effects", new List<TriggerEffect> { heal, new ShieldEffect() });
            SetField(owner.Data.Abilities[0], "isUnitTargeted", true);
            Place(player, 3, 3, new TriggerAbility(ETrigger.Recovered, ETriggerSide.Ours, ENeighborArea.All, 2, ENeighborArea.Self, effect));
            Begin();
            RaiseBy(ETrigger.UnitSpawned, owner, CreateUnit(10d));
            runner.Tick(0.1f);
            Assert.AreEqual(1, effect.Calls);
        }

        // 성 모형 없이 대결을 시작하고 시작 사건을 흘려보낸다
        private void Begin()
        {
            runner.Begin(Team(EDuelSide.Player, player), Team(EDuelSide.Enemy, enemy));
            runner.Tick(0.1f);
        }

        // 시간으로 세는 능력은 정한 초마다 발동한다
        [Test]
        public void Tick_Timer_FiresEveryInterval()
        {
            Place(player, 1, 1, new TriggerAbility(ETrigger.Timer, ETriggerSide.Ours, ENeighborArea.Self, 2f, ENeighborArea.Self, effect));
            Begin();
            for (int i = 0; i < 50; i++) runner.Tick(0.1f);
            Assert.AreEqual(2, effect.Calls);
        }

        // 속도를 받으면 시간으로 세는 능력도 그만큼 자주 발동하고, 둔화되면 느려진다
        [TestCase(1d, 0d, 5)]
        [TestCase(1d, -0.5d, 2)]
        public void Tick_TimerWithSpeed_FiresFaster(double speed, double slow, int expected)
        {
            const float INTERVAL = 2f;    // 능력 간격 (초)
            const float DURATION = 5f;    // 지켜볼 시간 (초)
            const float TICK = 0.25f;     // 한 번에 흘릴 시간 (초)
            TriggerAbility ability = new TriggerAbility(ETrigger.Timer, ETriggerSide.Ours, ENeighborArea.Self, INTERVAL, ENeighborArea.Self, effect);
            PlacedPart owner = Place(player, 1, 1, ability);
            Begin();
            player.EffectBank.Of(owner).StatBoosts.AddDuelBoost(new StatModifier(EStatType.ActionSpeed, EStatModType.PercentAdd, speed), 0f);
            StatModifier slowed = new StatModifier(EStatType.ActionSpeed, EStatModType.PercentMult, slow);
            foreach (Object item in created)
            {
                if (item is not GameObject bodyObject || !bodyObject.TryGetComponent(out PartBody body)) continue;   // 성은 건너뛴다
                body.Stats.AddModifier(slowed, this);
            }
            for (float time = 0f; time < DURATION; time += TICK) runner.Tick(TICK);
            Assert.AreEqual(expected, effect.Calls);
        }

        // 막사가 받은 속도는 막사에 남고 병사 스탯으로 옮겨 가지 않는다 (병사는 막사의 속도를 직접 읽는다)
        [Test]
        public void ActionSpeed_OnBarracks_StaysOnPiece()
        {
            PlacedPart camp = PlaceBarracks();
            EffectAccount account = player.EffectBank.Of(camp);
            account.StatBoosts.AddDuelBoost(new StatModifier(EStatType.ActionSpeed, EStatModType.PercentAdd, 0.5d), 0f);
            Assert.AreEqual(1.5d, account.Speed, 0.001d);
            Assert.IsEmpty(account.ActionStats);
        }

        // 병사가 타고난 회피는 막사 통장에 남지 않아 다른 병사에게 가지 않는다
        [Test]
        public void Evasion_OnUnitData_StaysOffPiece()
        {
            PlacedPart camp = PlaceBarracks();
            UnitData unitData = ((BarracksPieceData)camp.Data).UnitData;
            SetField(unitData, "statModifiers", new List<StatModifier> { new StatModifier(EStatType.Evasion, EStatModType.Flat, 0.3d) });
            Assert.AreEqual(0d, player.EffectBank.Of(camp).Evasion, 0.001d);
        }

        // 능력이 없는 막사를 만들어 놓는다
        private PlacedPart PlaceBarracks()
        {
            BarracksPieceData data = ScriptableObject.CreateInstance<BarracksPieceData>();
            created.Add(data);
            SetField(data, "kind", EPieceKind.Barracks);
            GiveUnit(data);
            PlacedPart part = new PlacedPart(data, new Vector2Int(1, 1), 0);
            ((List<PlacedPart>)player.Placed).Add(part);
            player.EffectBank.Open(part);
            return part;
        }

        // 우리 판에 막사를 놓는다
        private PlacedPart PlaceBarracks(Vector2Int position)
        {
            BarracksPieceData barracks = ScriptableObject.CreateInstance<BarracksPieceData>();
            created.Add(barracks);
            SetField(barracks, "kind", EPieceKind.Barracks);
            GiveUnit(barracks);
            PlacedPart squad = new PlacedPart(barracks, position, 0);
            ((List<PlacedPart>)player.Placed).Add(squad);
            player.EffectBank.Open(squad);
            return squad;
        }

        // 막사에 자기만의 병사 데이터를 준다
        private void GiveUnit(BarracksPieceData barracks)
        {
            UnitData unitData = ScriptableObject.CreateInstance<UnitData>();
            created.Add(unitData);
            typeof(BarracksPieceData).GetField("unitData", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(barracks, unitData);
        }

        // 그 병사들을 거느린 성을 만든다
        private CastleController NewCastle(List<Unit> units)
        {
            GameObject item = new GameObject("Castle");
            created.Add(item);
            Castle castle = item.AddComponent<Castle>();
            CastleController castleController = item.AddComponent<CastleController>();
            UnitArmy army = new UnitArmy(null, castle, castleController.Lineup, new List<Entity>(), new List<Entity>(), player.EffectBank, runner.TriggerEventQueue);
            SetField(army, "alive", units);
            typeof(CastleController).GetProperty(nameof(CastleController.Castle)).SetValue(castleController, castle);
            typeof(CastleController).GetProperty(nameof(CastleController.Army)).SetValue(castleController, army);
            typeof(CastleController).GetProperty(nameof(CastleController.Hostiles)).SetValue(castleController, new List<Entity>());
            return castleController;
        }

        // 그 막사가 내보낸 병사를 만든다
        private Unit NewUnit(PlacedPart squad)
        {
            GameObject item = new GameObject("Unit");
            created.Add(item);
            Unit unit = item.AddComponent<Unit>();
            typeof(Entity).GetProperty(nameof(Entity.Stats)).SetValue(unit, TestStats.Create());
            unit.Refill();
            typeof(Unit).GetProperty(nameof(Unit.Part)).SetValue(unit, squad);
            SetField(unit, "effectBank", player.EffectBank);
            typeof(Unit).GetProperty(nameof(Unit.Data)).SetValue(unit, ((BarracksPieceData)squad.Data).UnitData);
            return unit;
        }

        // 이번 대결에 받은 강화가 있는지 본다
        private static bool HasDuelBoost(Unit unit)
        {
            List<StatModifier> boosts = new List<StatModifier>();
            unit.Boosts.AppendTo(boosts);
            return boosts.Count > 0;
        }

        // 조립 모델의 기물마다 몸을 만들어 한쪽을 준비한다
        private DuelTeam Team(EDuelSide side, CastleLayout layout, params TriggerAbility[] traits)
        {
            return Team(side, layout, null, traits);
        }

        // 병사를 거느린 성 모형까지 붙여 대결하는 쪽을 만든다
        private DuelTeam Team(EDuelSide side, CastleLayout layout, CastleController castleController, params TriggerAbility[] traits)
        {
            List<PartBody> bodies = new List<PartBody>();
            UnitArmy army = (castleController != null ? castleController : NewCastle(new List<Unit>())).Army;
            foreach (PlacedPart part in layout.Placed)
            {
                GameObject item = new GameObject("Body");
                created.Add(item);
                PartBody body = item.AddComponent<PartBody>();
                typeof(PartBody).GetProperty(nameof(PartBody.Part)).SetValue(body, part);
                typeof(PartBody).GetProperty(nameof(PartBody.Stats)).SetValue(body, TestStats.Create());
                typeof(PartBody).GetProperty(nameof(PartBody.EffectBank)).SetValue(body, layout.EffectBank);
                SetField(body, "army", army);
                bodies.Add(body);
            }
            return new DuelTeam(side, layout, castleController, bodies, traits);
        }

        // 병사마다 횟수를 따로 세면 병사 하나에 한 번씩만 발동한다
        [Test]
        public void Tick_TimesPerUnit_FiresOncePerUnit()
        {
            TriggerAbility ability = new TriggerAbility(ETrigger.Hit, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect, 1);
            SetField(ability, "limitBy", ECountBy.Unit);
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
            ChangeHpEffect heal = new ChangeHpEffect();
            SetField(heal, "ratio", 1f);
            TriggerAbility ability = new TriggerAbility(ETrigger.Killed, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, heal);
            SetField(ability, "isUnitTargeted", true);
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
            TriggerAbility ability = new TriggerAbility(ETrigger.UnitSpawned, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, new GrantStatusEffect());
            SetField(ability, "isUnitTargeted", true);
            SetField(ability, "isQuiet", true);
            PlacedPart owner = Place(player, 2, 2, ability);
            Place(player, 3, 3, new TriggerAbility(ETrigger.Activated, ETriggerSide.Ours, ENeighborArea.All, 1f, ENeighborArea.Self, effect));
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
            TriggerAbility guard = new TriggerAbility(ETrigger.UnitSpawned, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, new GrantStatusEffect());
            SetField(guard, "isUnitTargeted", true);
            SetField(guard, "isQuiet", true);
            PlacedPart owner = Place(player, 2, 2, guard, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect));
            Unit[] units = { CreateUnit(10d), CreateUnit(10d) };
            effect.OnApply = () => { foreach (Unit unit in units) runner.TriggerEventQueue.Enqueue(new TriggerEvent(ETrigger.UnitSpawned, EDuelSide.Player, owner, Vector3.zero, unit: unit)); };
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            runner.Tick(0.1f);
            foreach (Unit unit in units) Assert.IsTrue(unit.Status.HasFlag(EStatusFlag.Invincible));
        }

        // 능력 되풀이를 받은 기물은 한 번 발동할 때 효과를 두 번 낸다
        [Test]
        public void Tick_AbilityRepeat_AppliesEffectTwice()
        {
            PlacedPart owner = Place(player, 2, 2, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect));
            AddBoost(owner, new StatModifier(EStatType.AbilityRepeat, EStatModType.Flat, 1d));
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Assert.AreEqual(2, effect.Calls);
        }

        // 별로 되풀이를 주면 별 칸의 기물만 효과를 두 번 낸다
        [Test]
        public void Tick_StarAbilityRepeat_RepeatsOnlyStarredPiece()
        {
            RecordEffect far = new RecordEffect();
            Place(player, 1, 1, new TriggerAbility(ETrigger.DuelStart, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Star, BoostEffect(EStatType.AbilityRepeat, 1d)));
            PlacedPart starred = Place(player, 2, 1, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect));
            PlacedPart other = Place(player, 4, 4, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, far));
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, starred, 1);
            Raise(ETrigger.Fired, EDuelSide.Player, other, 1);
            Assert.AreEqual(2, effect.Calls);
            Assert.AreEqual(1, far.Calls);
        }

        // 서로의 지원군을 두 번마다 따라 하는 막사 둘은 끝없이 이어지지 않는다
        [Test]
        public void Tick_TwoSquadFollowers_StopAfterOneFollow()
        {
            RecordEffect second = new RecordEffect();
            PlacedPart first = Place(player, 1, 1, new TriggerAbility(ETrigger.Reinforced, ETriggerSide.Ours, ENeighborArea.Star, 2, ENeighborArea.Self, effect));
            PlacedPart other = Place(player, 2, 1, new TriggerAbility(ETrigger.Reinforced, ETriggerSide.Ours, ENeighborArea.Star, 2, ENeighborArea.Self, second));
            effect.OnApply = () => runner.TriggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Reinforced, EDuelSide.Player, first, Vector3.zero));
            second.OnApply = () => runner.TriggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Reinforced, EDuelSide.Player, other, Vector3.zero));
            Begin();
            Raise(ETrigger.Reinforced, EDuelSide.Player, other, 2);
            for (int i = 0; i < 50; i++) runner.Tick(0.1f);
            Assert.AreEqual(1, effect.Calls);
            Assert.AreEqual(0, second.Calls);
        }

        // 정한 막사의 병사가 일으킨 사건에만 발동하고, 부대로 나온 병사를 뺄 수도 있다
        [TestCase(EAbilityCheck.UnitIs, true, true, 1)]
        [TestCase(EAbilityCheck.UnitIs, false, false, 0)]
        [TestCase(EAbilityCheck.SummonedUnit, true, false, 1)]
        [TestCase(EAbilityCheck.SummonedUnit, true, true, 0)]
        public void Tick_UnitCondition_ChecksUnitAndMain(EAbilityCheck check, bool isSameUnit, bool isMain, int expected)
        {
            UnitData soldier = ScriptableObject.CreateInstance<UnitData>();
            created.Add(soldier);
            object condition = new TriggerCondition();
            SetField(condition, "check", check);
            SetField(condition, "unitData", soldier);
            TriggerAbility ability = new TriggerAbility(ETrigger.UnitSpawned, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, effect);
            SetField(ability, "condition", condition);
            PlacedPart owner = Place(player, 2, 2, ability);
            Unit unit = CreateUnit(10d);
            typeof(Unit).GetProperty(nameof(Unit.Data)).SetValue(unit, isSameUnit ? soldier : null);
            typeof(Unit).GetProperty(nameof(Unit.IsMain)).SetValue(unit, isMain);
            Begin();
            RaiseBy(ETrigger.UnitSpawned, owner, unit);
            Assert.AreEqual(expected, effect.Calls);
        }

        // 병사를 고른 즉시 발동은 같은 막사라도 그 병사만 한 번 더 때리게 한다
        [Test]
        public void Tick_ActNowOnUnit_StrikesOnlyThatUnit()
        {
            PlacedPart master = PlaceAsset("Part_SwordMaster");
            PlacedPart squad = PlaceBarracks(master.Position + master.Stars[0]);
            Unit striker = NewFighter(squad);
            Unit other = NewFighter(squad);
            runner.Begin(Team(EDuelSide.Player, player, NewCastle(new List<Unit> { striker, other })), Team(EDuelSide.Enemy, enemy));
            runner.Tick(0.1f);
            const int ATTACKS = 3;   // 검술 사범이 세는 공격 수
            for (int i = 0; i < ATTACKS; i++) RaiseBy(ETrigger.Fired, squad, striker);
            Assert.AreEqual(1, CountStrikes(striker));
            Assert.AreEqual(0, CountStrikes(other));
        }

        // 병사를 고르지 않은 즉시 발동은 전처럼 기물을 발동시킨다
        [Test]
        public void Tick_ActNowOnPiece_ActivatesPiece()
        {
            PlacedPart owner = Place(player, 2, 2, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, new ActNowEffect()));
            DuelTeam team = Team(EDuelSide.Player, player);
            RecordAction action = new RecordAction();
            PartBody body = team.FindBody(owner);
            body.SetAction(action);
            runner.Begin(team, Team(EDuelSide.Enemy, enemy));
            runner.Tick(0.1f);
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Assert.AreEqual(1, action.Activated);
        }

        // 사망 사건은 쓰러진 병사가 정한 병사일 때만 발동한다
        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void Tick_UnitDiedCondition_ChecksFallenUnit(bool isSameUnit, int expected)
        {
            UnitData spirit = ScriptableObject.CreateInstance<UnitData>();
            created.Add(spirit);
            object condition = new TriggerCondition();
            SetField(condition, "check", EAbilityCheck.UnitIs);
            SetField(condition, "unitData", spirit);
            TriggerAbility ability = new TriggerAbility(ETrigger.UnitDied, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, effect);
            SetField(ability, "condition", condition);
            PlacedPart owner = Place(player, 2, 2, ability);
            Unit fallen = CreateUnit(10d);
            typeof(Unit).GetProperty(nameof(Unit.Data)).SetValue(fallen, isSameUnit ? spirit : null);
            Begin();
            runner.TriggerEventQueue.Enqueue(new TriggerEvent(ETrigger.UnitDied, EDuelSide.Player, owner, Vector3.zero, fallen));
            runner.Tick(0.1f);
            Assert.AreEqual(expected, effect.Calls);
        }

        // 추가 공격을 쌓을 수 있는 병사를 만든다
        private Unit NewFighter(PlacedPart squad)
        {
            Unit unit = NewUnit(squad);
            SetField(unit, "attacker", new UnitAttacker(unit, runner.TriggerEventQueue, EDuelSide.Player));
            return unit;
        }

        // 병사에게 쌓인 추가 공격 수를 센다
        private static int CountStrikes(Unit unit)
        {
            FieldInfo attackerField = typeof(Unit).GetField("attacker", BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo strikesField = typeof(UnitAttacker).GetField("strikes", BindingFlags.NonPublic | BindingFlags.Instance);
            object attacker = attackerField.GetValue(unit);
            Queue<double> strikes = (Queue<double>)strikesField.GetValue(attacker);
            return strikes.Count;
        }

        // 병사가 직접 맞힌 것에만 꿰뚫고, 꿰뚫은 피해가 다시 맞힘으로 세어져도 이어지지 않는다
        [Test]
        public void Tick_PierceOnUnitHit_FiresOnce()
        {
            const int TICKS = 30;   // 연쇄가 있으면 다 이어질 횟수
            UnitData soldier = ScriptableObject.CreateInstance<UnitData>();
            created.Add(soldier);
            object condition = new TriggerCondition();
            SetField(condition, "check", EAbilityCheck.UnitIs);
            SetField(condition, "unitData", soldier);
            TriggerAbility ability = new TriggerAbility(ETrigger.Hit, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect);
            SetField(ability, "isQuiet", true);
            SetField(ability, "condition", condition);
            PlacedPart owner = Place(player, 2, 2, ability);
            Unit unit = CreateUnit(10d);
            typeof(Unit).GetProperty(nameof(Unit.Data)).SetValue(unit, soldier);
            effect.OnApply = () => runner.TriggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Hit, EDuelSide.Player, owner, Vector3.zero));
            Begin();
            RaiseBy(ETrigger.Hit, owner, unit);
            for (int i = 0; i < TICKS; i++) runner.Tick(0.1f);
            Assert.AreEqual(1, effect.Calls);
        }

        // 적마다 한 번이면 같은 적에게는 다시 발동하지 않는다
        [Test]
        public void Tick_TimesPerTarget_FiresOncePerTarget()
        {
            TriggerAbility ability = new TriggerAbility(ETrigger.Hit, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect, 1);
            SetField(ability, "limitBy", ECountBy.Target);
            SetField(ability, "isQuiet", true);
            PlacedPart owner = Place(player, 2, 2, ability);
            Unit first = CreateUnit(10d);
            Unit second = CreateUnit(10d);
            Begin();
            foreach (Unit target in new[] { first, first, second }) runner.TriggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Hit, EDuelSide.Player, owner, Vector3.zero, target));
            runner.Tick(0.1f);
            Assert.AreEqual(2, effect.Calls);
        }

        // 병사마다 따로 세면 한 병사가 다 채워야 발동한다
        [TestCase(ECountBy.All, 1)]
        [TestCase(ECountBy.Unit, 0)]
        public void Tick_CountByUnit_NeedsSameUnit(ECountBy countBy, int expected)
        {
            TriggerAbility ability = new TriggerAbility(ETrigger.Killed, ETriggerSide.Ours, ENeighborArea.Self, 2, ENeighborArea.Self, effect);
            SetField(ability, "countBy", countBy);
            PlacedPart owner = Place(player, 2, 2, ability);
            Unit first = CreateUnit(10d);
            Begin();
            RaiseBy(ETrigger.Killed, owner, first);
            RaiseBy(ETrigger.Killed, owner, CreateUnit(10d));
            Assert.AreEqual(expected, effect.Calls);
            RaiseBy(ETrigger.Killed, owner, first);
            Assert.AreEqual(1, effect.Calls);
        }

        // 막사 하나에는 등급이 높은 기물 셋의 행동 효과만 붙는다
        [Test]
        public void Begin_FourSquadEffects_KeepsHighestGrades()
        {
            PlacedPart squad = Place(player, 0, 0);
            SetField(squad.Data, "kind", EPieceKind.Barracks);
            EItemGrade[] grades = { EItemGrade.Normal, EItemGrade.Legend, EItemGrade.Rare, EItemGrade.Unique };
            List<RecordEffect> effects = new List<RecordEffect>();
            for (int i = 0; i < grades.Length; i++)
            {
                RecordEffect record = new RecordEffect();
                effects.Add(record);
                TriggerAbility ability = new TriggerAbility(ETrigger.Clashed, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, record);
                SetField(ability, "isUnitTargeted", true);
                PlacedPart giver = Place(player, i + 1, 0, ability);
                typeof(ItemData).GetField("grade", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(giver.Data, grades[i]);
            }
            Begin();
            RaiseBy(ETrigger.Clashed, squad, CreateUnit(10d));
            CollectionAssert.AreEqual(new[] { 0, 1, 1, 1 }, effects.ConvertAll(record => record.Calls));
        }

        // 막사가 대결에서 쓰는 능력에는 병사 스킬도 들어간다
        [Test]
        public void AllAbilities_UnitSkill_Included()
        {
            UnitData unit = ScriptableObject.CreateInstance<UnitData>();
            created.Add(unit);
            SkillData skill = ScriptableObject.CreateInstance<SkillData>();
            created.Add(skill);
            SetField(skill, "ability", new TriggerAbility(ETrigger.DuelStart, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect));
            SetField(unit, "skills", new List<SkillData> { skill });
            BarracksPieceData camp = ScriptableObject.CreateInstance<BarracksPieceData>();
            created.Add(camp);
            Assert.AreEqual(0, camp.AllAbilities.Count());
            using SerializedObject serialized = new SerializedObject(camp);
            serialized.FindProperty("unitData").objectReferenceValue = unit;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreSame(unit.Abilities[0], camp.AllAbilities.Single());
        }

        // 고기 요리사는 요리사가 살아 있을 때만 적 셋이 쓰러지면 다친 병사를 회복한다
        [TestCase(true)]
        [TestCase(false)]
        public void UnitDied_MeatCooks_HealsOnlyWhileCookAlive(bool isCookAlive)
        {
            const float HURT = 0.3f;    // 다친 병사의 체력 비율
            const int KILLS = 3;        // 회복에 필요한 적 처치 수
            PlacedPart cooks = PlaceAsset("Part_MeatCooks");
            PlacedPart squad = PlaceBarracks(new Vector2Int(4, 4));
            Unit hurt = NewHurtUnit(squad, HURT);
            List<Unit> units = new List<Unit> { hurt };
            if (isCookAlive) units.Add(NewMainUnit(cooks));
            BeginWith(units);
            double before = hurt.Hp;
            Raise(ETrigger.UnitDied, EDuelSide.Enemy, null, KILLS);
            Assert.AreEqual(isCookAlive, hurt.Hp > before);
        }

        // 지원 막사의 능력은 병사 스킬에 있고, 스킬마다 VFX가 있다
        [TestCase("Part_DrumBarracks")]
        [TestCase("Part_ChargeTrumpeters")]
        [TestCase("Part_MeatCooks")]
        public void UnitSkill_SupportBarracks_HasVfx(string name)
        {
            BarracksPieceData barracks = (BarracksPieceData)PlaceAsset(name).Data;
            Assert.AreEqual(0, barracks.Abilities.Count);
            SkillData skill = barracks.UnitData.Skills.Single(item => !item.IsAttack);
            Assert.IsNotNull(skill.Vfx);
        }

        // 병사 스킬이 발동하면 그 스킬을 쓴 병사의 몸에서 쓰는 모습이 나온다
        [Test]
        public void Tick_UnitSkillWithVfx_ShowsOnUser()
        {
            const float INTERVAL = 1.1f;   // 한 번 발동할 시간 (초)
            PlacedPart singers = PlaceAsset("Part_ShantySingers");
            Unit singer = NewMainUnit(singers);
            typeof(Entity).GetProperty(nameof(Entity.Caster)).SetValue(singer, new SkillCaster(singer, new VfxPool()));
            singer.transform.position = Vector3.right;
            BeginWith(new List<Unit> { singer });
            runner.Tick(INTERVAL);
            SkillVfxData vfx = ((BarracksPieceData)singers.Data).UnitData.Skills.Single(skill => !skill.IsAttack).Vfx;
            Assert.IsNotNull(vfx);
            GameObject shown = GameObject.Find($"{vfx.Prefab.name}(Clone)");
            Assert.IsNotNull(shown);
            created.Add(shown);
            Assert.AreEqual(singer.Position + vfx.SpawnOffset, shown.transform.position);
        }

        // 대표가 쓰는 스킬도 병사마다 쓰는 스킬도 막사의 살아 있는 병사 모두에게 쓰는 모습이 나온다
        [TestCase("Part_PilgrimTent", 1.1f)]
        [TestCase("Part_ShantySingers", 1.1f)]
        public void Tick_SquadSkill_ShowsOnEveryMember(string name, float interval)
        {
            PlacedPart squad = PlaceAsset(name);
            List<Unit> units = new List<Unit> { NewMainUnit(squad), NewMainUnit(squad), NewMainUnit(squad) };
            List<Unit> shown = new List<Unit>();
            SkillVfxData vfx = ((BarracksPieceData)squad.Data).UnitData.Skills.Single(skill => !skill.IsAttack).Vfx;
            foreach (Unit unit in units)
            {
                SkillCaster caster = new SkillCaster(unit, new VfxPool());
                typeof(Entity).GetProperty(nameof(Entity.Caster)).SetValue(unit, caster);
                caster.OnSkillShown += (_, isHit) =>
                {
                    if (!isHit) shown.Add(unit);
                };
            }
            BeginWith(units);
            runner.Tick(interval);
            foreach (GameObject item in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None)) if (item.name == $"{vfx.Prefab.name}(Clone)") created.Add(item);
            CollectionAssert.AreEquivalent(units, shown);
        }

        // 뱃노래꾼은 여럿이거나 막사가 둘이어도 속도를 한 번만 올리고, 기물 배율만큼 세진다
        [TestCase(1, 1d, 1.15d)]
        [TestCase(2, 1d, 1.15d)]
        [TestCase(1, 2d, 1.3d)]
        public void Tick_ShantySingers_SpeedDoesNotStack(int squads, double power, double expected)
        {
            const float INTERVAL = 1.1f;   // 한 번 발동할 시간 (초)
            const int SQUAD = 3;           // 막사마다 병사 수
            Unit receiver = NewHurtUnit(PlaceBarracks(new Vector2Int(4, 4)), 1f);
            _ = new StatusStatApplier(receiver.Status, receiver.Stats);
            List<Unit> units = new List<Unit> { receiver };
            for (int i = 0; i < squads; i++)
            {
                PlacedPart singers = PlaceAsset("Part_ShantySingers");
                for (int j = 0; j < SQUAD; j++) units.Add(NewMainUnit(singers));
            }
            PowerBoostEffect boost = new PowerBoostEffect();
            SetField(boost, "ratio", (float)power - 1f);
            if (power > 1d) Place(player, 0, 4, new TriggerAbility(ETrigger.DuelStart, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.All, boost));
            BeginWith(units);
            runner.Tick(INTERVAL);
            Assert.AreEqual(expected, receiver.Stats.GetValue(EStatType.ActionSpeed), 0.001d);
        }

        // 뱃노래꾼과 채찍 감독관의 속도 버프는 같은 상태여도 더해진다
        [Test]
        public void Tick_SingersAndOverseers_SpeedAdds()
        {
            const float INTERVAL = 4.1f;   // 둘 다 한 번은 발동할 시간 (초)
            Unit receiver = NewHurtUnit(PlaceBarracks(new Vector2Int(4, 4)), 1f);
            _ = new StatusStatApplier(receiver.Status, receiver.Stats);
            BeginWith(new List<Unit> { receiver, NewMainUnit(PlaceAsset("Part_ShantySingers")), NewMainUnit(PlaceAsset("Part_WhipOverseers")) });
            runner.Tick(INTERVAL);
            Assert.AreEqual(1.4d, receiver.Stats.GetValue(EStatType.ActionSpeed), 0.001d);
        }

        // 세기를 정한 버프의 문구는 배율을 곱한 값으로 쓴다
        [Test]
        public void Describe_GrantWithAmount_WritesScaledValue()
        {
            GrantStatusEffect grant = new GrantStatusEffect();
            SetField(grant, "status", EStatus.SpeedBuff);
            SetField(grant, "duration", 1.5f);
            SetField(grant, "amount", 0.15d);
            Assert.AreEqual("속도 +30% (1.5초)", grant.Describe(2d));
        }

        // 빈자리는 부대 인원에서 그 막사의 산 병사를 뺀 수고, 넘쳐도 0이다
        [TestCase(5, 3)]
        [TestCase(2, 0)]
        [TestCase(1, 0)]
        public void CountVacancy_AliveUnits_CountsMissing(int squad, int expected)
        {
            PlacedPart barracks = PlaceBarracks();
            PlacedPart other = PlaceBarracks(new Vector2Int(4, 4));
            UnitArmy army = NewCastle(new List<Unit> { NewMainUnit(barracks), NewMainUnit(barracks), NewMainUnit(other) }).Army;
            Assert.AreEqual(expected, army.CountVacancy(barracks, squad));
        }

        // 하나로 합친 병사가 살아 있으면 빈자리가 없다
        [Test]
        public void CountVacancy_MergedAlive_IsZero()
        {
            PlacedPart barracks = PlaceBarracks();
            Unit giant = NewMainUnit(barracks);
            UnitArmy army = NewCastle(new List<Unit> { giant }).Army;
            SetField(army, "mergedUnits", new Dictionary<PlacedPart, Unit> { [barracks] = giant });
            Assert.AreEqual(0, army.CountVacancy(barracks, 12));
        }

        // 병사를 키우는 효과의 문구는 바뀌는 것만 쓴다
        [TestCase(0f, 0.4f, "크기 증가")]
        [TestCase(0f, 0f, "변화 없음")]
        [TestCase(-0.5f, -0.2f, "공격력·체력 -50%, 크기 감소")]
        [TestCase(0.3f, 0f, "공격력·체력 +30%")]
        [TestCase(1f, 0.2f, "공격력·체력 +100%, 크기 증가")]
        public void Describe_GrowUnit_WritesOnlyChanges(float strength, float size, string expected)
        {
            GrowUnitEffect grow = new GrowUnitEffect();
            SetField(grow, "strength", strength);
            SetField(grow, "size", size);
            Assert.AreEqual(expected, grow.Describe(1d));
        }

        // 되풀이하는 능력은 바로 한 번, 그 뒤 1초마다 정한 횟수만큼 더 나온다
        [Test]
        public void Tick_Repeats_AppliesEverySecond()
        {
            TriggerAbility ability = new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect);
            SetField(ability, "repeats", 3);
            PlacedPart owner = Place(player, 2, 2, ability);
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Assert.AreEqual(1, effect.Calls);
            for (int i = 0; i < 100; i++) runner.Tick(0.1f);
            Assert.AreEqual(4, effect.Calls);
        }

        // 차례로 내는 효과는 발동할 때마다 다음 것으로 넘어가고 끝나면 처음부터다
        [Test]
        public void Random_InOrder_CyclesOptions()
        {
            RecordEffect second = new RecordEffect();
            RandomEffect cycle = new RandomEffect();
            SetField(cycle, "options", new List<TriggerEffect> { effect, second });
            SetField(cycle, "isInOrder", true);
            Place(player, 2, 2, new TriggerAbility(ETrigger.Timer, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, cycle));
            Begin();
            for (int i = 0; i < 31; i++) runner.Tick(0.1f);
            Assert.AreEqual(2, effect.Calls);
            Assert.AreEqual(1, second.Calls);
        }

        // 변신은 체력 비율을 그대로 두고 최대 배율에서 멈춘다
        [Test]
        public void Grow_Repeated_StopsAtMax()
        {
            Unit unit = CreateUnit(10d);
            unit.Stats.Decrease(EStatType.Hp, 5d);
            for (int i = 0; i < 5; i++) unit.Grow(0.4d, 0f, 2d);
            Assert.AreEqual(2d, unit.Strength, 0.0001d);
            Assert.AreEqual(5d, unit.Hp, 0.0001d);
        }

        // 대결이 끝나면 끝날 때의 능력이 한 번 나온다
        [Test]
        public void Finish_DuelEnded_FiresOnce()
        {
            Place(player, 2, 2, new TriggerAbility(ETrigger.DuelEnded, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, effect));
            Begin();
            runner.Tick(0.1f);
            runner.Finish();
            runner.End();
            Assert.AreEqual(1, effect.Calls);
        }

        // 막사의 병사 수는 더한 뒤 비율을 곱하고 1명 아래로 내려가지 않는다
        [TestCase(10, 2d, 0.5d, 18)]
        [TestCase(10, 0d, -0.5d, 5)]
        [TestCase(1, 0d, -0.9d, 1)]
        public void CountSquad_Bonuses_AddsThenMultiplies(int squad, double add, double rate, int expected)
        {
            BarracksPieceData camp = ScriptableObject.CreateInstance<BarracksPieceData>();
            created.Add(camp);
            typeof(BarracksPieceData).GetField("unitSquad", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camp, squad);
            PlacedPart owner = Place(player, 2, 2);
            AddBoost(owner, new StatModifier(EStatType.SquadSize, EStatModType.Flat, add));
            AddBoost(owner, new StatModifier(EStatType.SquadRate, EStatModType.Flat, rate));
            Begin();
            Assert.AreEqual(expected, Barracks.CountSquad(camp, player.EffectBank.Of(owner)));
        }

        // 그 병사가 일으킨 사건을 넣고 처리한다
        private void RaiseBy(ETrigger trigger, PlacedPart part, Unit unit)
        {
            runner.TriggerEventQueue.Enqueue(new TriggerEvent(trigger, EDuelSide.Player, part, Vector3.zero, unit: unit));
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
            stats.AddStat(new ModifierStat(EStatType.HealTaken, 1d));
            typeof(Combat.Entity).GetProperty(nameof(Combat.Entity.Stats)).SetValue(unit, stats);
            PlacedPart squad = new PlacedPart(ScriptableObject.CreateInstance<PieceData>(), Vector2Int.zero, 0);
            created.Add(squad.Data);
            player.EffectBank.Open(squad);
            typeof(Unit).GetProperty(nameof(Unit.Part)).SetValue(unit, squad);
            SetField(unit, "effectBank", player.EffectBank);
            return unit;
        }

        // 같은 사건을 여러 번 일으키고 처리한다
        private void Raise(ETrigger trigger, EDuelSide side, PlacedPart part, int count)
        {
            for (int i = 0; i < count; i++) runner.TriggerEventQueue.Enqueue(new TriggerEvent(trigger, side, part, Vector3.zero));
            runner.Tick(0.1f);
        }

        // 능력을 가진 한 칸 기물을 만들어 놓는다
        private PlacedPart Place(CastleLayout layout, int x, int y, params TriggerAbility[] abilities)
        {
            PieceData data = ScriptableObject.CreateInstance<PieceData>();
            created.Add(data);
            SetField(data, "kind", EPieceKind.Turret);
            SetField(data, "abilities", new List<TriggerAbility>(abilities));
            SetField(data, "stars", PieceStarsTests.Cross());
            PlacedPart part = new PlacedPart(data, new Vector2Int(x, y), 0);
            ((List<PlacedPart>)layout.Placed).Add(part);
            layout.EffectBank.Open(part);
            return part;
        }

        // 공격력 비율 강화를 만든다
        private static StatModifier Attack(double value)
        {
            return new StatModifier(EStatType.Attack, EStatModType.PercentAdd, value);
        }

        // 기물의 비공개 필드를 채운다
        private static void SetField(object target, string name, object value)
        {
            (target is PieceData ? typeof(PieceData) : target.GetType()).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }
    }
}
