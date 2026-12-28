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

        private readonly List<Object> created = new List<Object>();
        private WagonLayout player;
        private WagonLayout enemy;
        private TriggerRunner runner;
        private RecordEffect effect;

        // 빈 마차 둘과 능력 실행기를 준비한다
        [SetUp]
        public void SetUp()
        {
            player = new WagonLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(2, 2), new EffectBank());
            enemy = new WagonLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(2, 2), player.EffectBank);
            runner = new TriggerRunner(new DuelEventQueue());
            effect = new RecordEffect();
        }

        // 만든 기물을 없앤다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 판자의 능력은 위에 놓인 기물의 사건만 세고 위에 놓인 기물만 대상으로 한다
        [Test]
        public void Tick_PlankOwner_ReactsAndTargetsOnlyOnTop()
        {
            PlacedPart plank = Place(player, 2, 2, new TriggerAbility(ETrigger.Broken, ETriggerSide.Ours, ENeighborArea.OnTop, 1, ENeighborArea.OnTop, effect));
            SetField(plank.Data, "kind", EWagonPartKind.Plank);
            PlacedPart onTop = Place(player, 2, 2);
            PlacedPart beside = Place(player, 3, 2);
            Begin();
            Raise(ETrigger.Broken, EDuelSide.Player, beside, 1);
            Assert.AreEqual(0, effect.Calls);
            Raise(ETrigger.Broken, EDuelSide.Player, onTop, 1);
            Assert.AreEqual(1, effect.Calls);
            CollectionAssert.AreEqual(new[] { onTop }, effect.Targets);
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
            PlacedPart owner = Place(player, 2, 2, new TriggerAbility(ETrigger.Broken, ETriggerSide.Enemy, ENeighborArea.All, 1, ENeighborArea.Self, effect));
            PlacedPart other = Place(enemy, 2, 2);
            Begin();
            Raise(ETrigger.Broken, EDuelSide.Player, owner, 1);
            Assert.AreEqual(0, effect.Calls);
            Raise(ETrigger.Broken, EDuelSide.Enemy, other, 1);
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

        // 부서진 기물은 자기가 부서진 사건에만 반응한다
        [Test]
        public void Tick_BrokenOwner_ReactsOnlyToItsOwnBreak()
        {
            RecordEffect died = new RecordEffect();
            PlacedPart owner = Place(player, 1, 1,
                new TriggerAbility(ETrigger.Broken, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect),
                new TriggerAbility(ETrigger.UnitDied, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, died));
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
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Star, effect));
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
            effect.OnApply = () => runner.DuelEventQueue.Enqueue(new DuelEvent(ETrigger.Fired, EDuelSide.Player, owner, Vector3.zero));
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

        // 종족 특성는 기물 없이도 우리 편 어디서 난 사건이든 센다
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
            effect.OnApply = () => runner.DuelEventQueue.Enqueue(new DuelEvent(ETrigger.Fired, EDuelSide.Player, owner, Vector3.zero));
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

        // 부서진 적 기물의 능력을 가져오면 그 뒤로는 자기 능력처럼 센다
        [Test]
        public void Inherit_BrokenEnemy_OwnerUsesItsAbility()
        {
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.Broken, ETriggerSide.Enemy, ENeighborArea.All, 1, ENeighborArea.Self, new CopyAbilityEffect(), 1));
            PlacedPart foe = Place(enemy, 2, 2, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect));
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Assert.AreEqual(0, effect.Calls);
            SetBroken(foe);
            Raise(ETrigger.Broken, EDuelSide.Enemy, foe, 1);
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Assert.AreEqual(1, effect.Calls);
            CollectionAssert.AreEqual(new[] { owner }, effect.Targets);
        }

        // 횟수 채우기는 우리 편 그 종류 기물의 횟수만 채운다
        [Test]
        public void Charge_FillsCountOfOwnKind()
        {
            AdvanceCountEffect charge = new AdvanceCountEffect();
            SetField(charge, "kind", EWagonPartKind.Turret);
            SetField(charge, "amount", 2d);
            RecordEffect foe = new RecordEffect();
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, charge, 1));
            Place(player, 3, 3, new TriggerAbility(ETrigger.UnitDied, ETriggerSide.Both, ENeighborArea.All, 3, ENeighborArea.Self, effect));
            Place(enemy, 3, 3, new TriggerAbility(ETrigger.UnitDied, ETriggerSide.Both, ENeighborArea.All, 3, ENeighborArea.Self, foe));
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Raise(ETrigger.UnitDied, EDuelSide.Player, null, 1);
            Assert.AreEqual(1, effect.Calls);
            Assert.AreEqual(0, foe.Calls);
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

        // 주사위를 굴리면 굴린 수만큼 사건이 나고 눈이 양으로 담긴다
        [Test]
        public void Dice_RaisesEventPerRoll()
        {
            DiceEffect dice = new DiceEffect();
            SetField(dice, "count", 2);
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, dice));
            Place(player, 3, 3, new TriggerAbility(ETrigger.DiceRolled, ETriggerSide.Ours, ENeighborArea.All, 2, ENeighborArea.Self, effect));
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            runner.Tick(0.1f);
            Assert.AreEqual(1, effect.Calls);
        }

        // 필요한 횟수를 줄이는 패시브는 2번 아래로는 줄이지 못한다
        [Test]
        public void CountCut_LowersNeededCountDownToTwo()
        {
            PlacedPart owner = Place(player, 1, 1, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 5, ENeighborArea.Self, effect));
            AddPassive(owner, new StatModifier(EStatType.CountCut, EStatModType.Flat, 10d));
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
            AddPassive(owner, new StatModifier(EStatType.DeathDouble, EStatModType.Flat, 2d));
            Begin();
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 1);
            Assert.AreEqual(0, effect.Calls);
            runner.Tick(2f);
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 1);
            Raise(ETrigger.UnitDied, EDuelSide.Player, owner, 1);
            Assert.AreEqual(2, effect.Calls);
        }

        // 자신이나 그 범위의 기물에 스탯을 주는 패시브를 단다
        private static void AddPassive(PlacedPart part, StatModifier stat, ENeighborArea area = ENeighborArea.Self)
        {
            StatPassiveEffect line = new StatPassiveEffect();
            SetField(line, "stat", stat);
            PassiveAbility passive = new PassiveAbility();
            SetField(passive, "area", area);
            SetField(passive, "effects", new List<PassiveEffect> { line });
            SetField(part.Data, "passives", new List<PassiveAbility> { passive });
        }

        // 마차 모형 없이 대결을 시작하고 시작 사건을 흘려보낸다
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
            player.EffectBank.RefreshPassives(player.Board);
            StatModifier slowed = new StatModifier(EStatType.ActionSpeed, EStatModType.PercentMult, slow);
            foreach (Object item in created)
            {
                GameObject bodyObject = item as GameObject;
                if (bodyObject == null) continue;
                PartBody body = bodyObject.GetComponent<PartBody>();
                body.Stats.AddModifier(slowed, this);
            }
            for (float time = 0f; time < DURATION; time += TICK) runner.Tick(TICK);
            Assert.AreEqual(expected, effect.Calls);
        }

        // 막사가 받은 속도는 병사에게 가지 않고 소환만 빠르게 한다
        [Test]
        public void ActionSpeed_OnBarracks_StaysOnPiece()
        {
            PlacedPart camp = PlaceBarracks(2f);
            EffectAccount account = player.EffectBank.Of(camp);
            account.StatBoosts.AddDuelBoost(new StatModifier(EStatType.ActionSpeed, EStatModType.PercentAdd, 0.5d), 0f);
            player.EffectBank.RefreshPassives(player.Board);
            List<StatModifier> unitStats = new List<StatModifier>();
            account.AppendUnitStats(unitStats);
            Assert.AreEqual(1.5d, account.Speed, 0.001d);
            Assert.IsEmpty(unitStats);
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
            Place(player, 3, 3, new TriggerAbility(ETrigger.Activated, ETriggerSide.Ours, ENeighborArea.All, 1f, ENeighborArea.Self, reaction));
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
            typeof(PartDuelState).GetProperty(nameof(PartDuelState.IsBroken)).SetValue(camp.PartDuelState, false);
            runner.Tick(0.1f);
            Assert.AreEqual(2, effect.Calls);
        }

        // 기다린 시간을 더하면 본 행동이 그만큼 빨라진다
        [Test]
        public void Hasten_Action_FiresEarlier()
        {
            SpawnWaitEffect hasten = new SpawnWaitEffect();
            SetField(hasten, "seconds", 9.95f);
            PlaceBarracks(10f);
            PlacedPart owner = Place(player, 3, 3, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.All, hasten));
            Begin();
            Assert.AreEqual(1, effect.Calls);
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Assert.AreEqual(2, effect.Calls);
        }

        // 본 행동을 가진 막사를 만들어 놓는다
        private PlacedPart PlaceBarracks(float interval)
        {
            BarracksPieceData data = ScriptableObject.CreateInstance<BarracksPieceData>();
            created.Add(data);
            SetField(data, "kind", EWagonPartKind.Barracks);
            SetField(data, "abilities", new List<TriggerAbility> { new TriggerAbility(interval, 1f, effect) });
            PlacedPart part = new PlacedPart(data, new Vector2Int(1, 1), 0);
            ((List<PlacedPart>)player.Placed).Add(part);
            player.EffectBank.Open(part);
            return part;
        }

        // 조립 모델의 기물마다 몸을 만들어 한쪽을 준비한다
        private DuelTeam Team(EDuelSide side, WagonLayout layout, params TriggerAbility[] traits)
        {
            List<PartBody> bodies = new List<PartBody>();
            foreach (PlacedPart part in layout.Placed)
            {
                if (part.Data.IsPlank) continue;
                GameObject item = new GameObject("Body");
                created.Add(item);
                PartBody body = item.AddComponent<PartBody>();
                typeof(PartBody).GetProperty(nameof(PartBody.Part)).SetValue(body, part);
                typeof(PartBody).GetProperty(nameof(PartBody.Stats)).SetValue(body, TestStats.Create());
                typeof(PartBody).GetProperty(nameof(PartBody.EffectBank)).SetValue(body, layout.EffectBank);
                bodies.Add(body);
            }
            return new DuelTeam(side, layout, null, bodies, traits);
        }

        // 병사마다 횟수를 따로 세면 병사 하나에 한 번씩만 발동한다
        [Test]
        public void Tick_TimesPerUnit_FiresOncePerUnit()
        {
            TriggerAbility ability = new TriggerAbility(ETrigger.Hit, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect, 1);
            SetField(ability, "isLimitPerUnit", true);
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
            effect.OnApply = () => { foreach (Unit unit in units) runner.DuelEventQueue.Enqueue(new DuelEvent(ETrigger.UnitSpawned, EDuelSide.Player, owner, Vector3.zero, unit: unit)); };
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
            AddPassive(owner, new StatModifier(EStatType.AbilityRepeat, EStatModType.Flat, 1d));
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, owner, 1);
            Assert.AreEqual(2, effect.Calls);
        }

        // 별로 되풀이를 주면 별 칸의 기물만 효과를 두 번 낸다
        [Test]
        public void Tick_StarAbilityRepeat_RepeatsOnlyStarredPiece()
        {
            RecordEffect far = new RecordEffect();
            PlacedPart mirror = Place(player, 1, 1);
            PlacedPart starred = Place(player, 2, 1, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, effect));
            PlacedPart other = Place(player, 4, 4, new TriggerAbility(ETrigger.Fired, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, far));
            AddPassive(mirror, new StatModifier(EStatType.AbilityRepeat, EStatModType.Flat, 1d), ENeighborArea.Star);
            Begin();
            Raise(ETrigger.Fired, EDuelSide.Player, starred, 1);
            Raise(ETrigger.Fired, EDuelSide.Player, other, 1);
            Assert.AreEqual(2, effect.Calls);
            Assert.AreEqual(1, far.Calls);
        }

        // 서로의 출전을 두 번마다 따라 하는 막사 둘은 끝없이 이어지지 않는다
        [Test]
        public void Tick_TwoSquadFollowers_StopAfterOneFollow()
        {
            RecordEffect second = new RecordEffect();
            PlacedPart first = Place(player, 1, 1, new TriggerAbility(ETrigger.SquadOut, ETriggerSide.Ours, ENeighborArea.Star, 2, ENeighborArea.Self, effect));
            PlacedPart other = Place(player, 2, 1, new TriggerAbility(ETrigger.SquadOut, ETriggerSide.Ours, ENeighborArea.Star, 2, ENeighborArea.Self, second));
            effect.OnApply = () => runner.DuelEventQueue.Enqueue(new DuelEvent(ETrigger.SquadOut, EDuelSide.Player, first, Vector3.zero));
            second.OnApply = () => runner.DuelEventQueue.Enqueue(new DuelEvent(ETrigger.SquadOut, EDuelSide.Player, other, Vector3.zero));
            Begin();
            Raise(ETrigger.SquadOut, EDuelSide.Player, other, 2);
            for (int i = 0; i < 50; i++) runner.Tick(0.1f);
            Assert.AreEqual(1, effect.Calls);
            Assert.AreEqual(0, second.Calls);
        }

        // 본 행동(소환)은 되풀이하지 않는다
        [Test]
        public void Tick_AbilityRepeat_SkipsAction()
        {
            AddPassive(PlaceBarracks(2f), new StatModifier(EStatType.AbilityRepeat, EStatModType.Flat, 1d));
            Begin();
            Assert.AreEqual(1, effect.Calls);
        }

        // 화상을 겹치게 하는 기물이 부서지면 최대 겹이 돌아온다
        [Test]
        public void MaxStat_GiverBroken_ReturnsZero()
        {
            PlacedPart gate = Place(player, 2, 2);
            AddPassive(gate, new StatModifier(EStatType.BurnStacks, EStatModType.Flat, 3d));
            DuelTeam team = Team(EDuelSide.Player, player);
            player.EffectBank.RefreshPassives(player.Board);
            Assert.AreEqual(3d, team.MaxStat(EStatType.BurnStacks));
            SetBroken(gate);
            Assert.AreEqual(0d, team.MaxStat(EStatType.BurnStacks));
        }

        // 정한 막사의 병사가 일으킨 사건에만 발동하고, 부대로 나온 병사를 뺄 수도 있다
        [TestCase(EAbilityCheck.UnitIs, true, true, 1)]
        [TestCase(EAbilityCheck.UnitIs, false, false, 0)]
        [TestCase(EAbilityCheck.SummonedUnit, true, false, 1)]
        [TestCase(EAbilityCheck.SummonedUnit, true, true, 0)]
        public void Tick_UnitCondition_ChecksPieceAndMain(EAbilityCheck check, bool isSamePiece, bool isMain, int expected)
        {
            BarracksPieceData camp = ScriptableObject.CreateInstance<BarracksPieceData>();
            created.Add(camp);
            object condition = new TriggerCondition();
            SetField(condition, "check", check);
            SetField(condition, "unitPiece", camp);
            TriggerAbility ability = new TriggerAbility(ETrigger.UnitSpawned, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.Self, effect);
            SetField(ability, "condition", condition);
            PlacedPart owner = Place(player, 2, 2, ability);
            Unit unit = CreateUnit(10d);
            typeof(Unit).GetProperty(nameof(Unit.Piece)).SetValue(unit, isSamePiece ? camp : null);
            typeof(Unit).GetProperty(nameof(Unit.IsMain)).SetValue(unit, isMain);
            Begin();
            RaiseBy(ETrigger.UnitSpawned, owner, unit);
            Assert.AreEqual(expected, effect.Calls);
        }

        // 회복량이 오른 기물은 더 많이 회복시킨다
        [Test]
        public void ChangeHp_HealPower_HealsMore()
        {
            ChangeHpEffect heal = new ChangeHpEffect();
            SetField(heal, "amount", 2f);
            TriggerAbility ability = new TriggerAbility(ETrigger.UnitSpawned, ETriggerSide.Ours, ENeighborArea.Self, 1, ENeighborArea.Self, heal);
            SetField(ability, "isUnitTargeted", true);
            PlacedPart owner = Place(player, 2, 2, ability);
            AddPassive(owner, new StatModifier(EStatType.HealPower, EStatModType.Flat, 0.5d));
            Unit unit = CreateUnit(10d);
            unit.Stats.Decrease(EStatType.Hp, 8d);
            Begin();
            RaiseBy(ETrigger.UnitSpawned, owner, unit);
            Assert.AreEqual(5d, unit.Hp, 0.0001d);
        }

        // 그 병사가 일으킨 사건을 넣고 처리한다
        private void RaiseBy(ETrigger trigger, PlacedPart part, Unit unit)
        {
            runner.DuelEventQueue.Enqueue(new DuelEvent(trigger, EDuelSide.Player, part, Vector3.zero, unit: unit));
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
            for (int i = 0; i < count; i++) runner.DuelEventQueue.Enqueue(new DuelEvent(trigger, side, part, Vector3.zero));
            runner.Tick(0.1f);
        }

        // 능력을 가진 한 칸 기물을 만들어 놓는다
        private PlacedPart Place(WagonLayout layout, int x, int y, params TriggerAbility[] abilities)
        {
            WagonPartData data = ScriptableObject.CreateInstance<WagonPartData>();
            created.Add(data);
            SetField(data, "kind", EWagonPartKind.Turret);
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

        // 기물을 부서진 상태로 만든다
        private static void SetBroken(PlacedPart part)
        {
            typeof(PartDuelState).GetProperty(nameof(PartDuelState.IsBroken)).SetValue(part.PartDuelState, true);
        }

        // 기물의 비공개 필드를 채운다
        private static void SetField(object target, string name, object value)
        {
            (target is WagonPartData ? typeof(WagonPartData) : target.GetType()).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }
    }
}
