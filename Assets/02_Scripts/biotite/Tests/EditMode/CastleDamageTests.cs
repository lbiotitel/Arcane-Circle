using System;
using System.Collections.Generic;
using System.Reflection;
using Combat;
using Items;
using NUnit.Framework;
using Stats;
using UnityEngine;
using CastleSystem;
using Object = UnityEngine.Object;

namespace RunSystem.Tests
{
    // 성벽 체력, 부대에 회복·보호막·대가 나누기, 병사의 방어 검증
    public class CastleDamageTests
    {
        private const double UNIT = 20d;          // 병사 하나의 체력
        private const double FULL = UNIT * 3d;    // 병사 셋의 체력
        private const double WALL = 100d;         // 기물이 없을 때 성벽의 체력
        private double ArmyHp => units[0].Hp + units[1].Hp + units[2].Hp;   // 남은 병사 체력의 합
        private readonly List<Object> created = new List<Object>();
        private readonly List<Unit> units = new List<Unit>();
        private CastleLayout layout;
        private Castle castle;
        private readonly PartLineup lineup = new PartLineup();
        private UnitArmy army;
        private PartBody body;
        private TriggerEventQueue triggerEventQueue;

        // 기물 하나와 병사 셋을 가진 성을 만들어 돌격시킨다
        [SetUp]
        public void SetUp()
        {
            layout = new CastleLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), new EffectBank());
            castle = NewObject("Castle").AddComponent<Castle>();
            triggerEventQueue = new TriggerEventQueue();
            triggerEventQueue.Open();
            castle.JoinDuel(triggerEventQueue, EDuelSide.Player);
            for (int i = 0; i < 3; i++) units.Add(NewUnit(UNIT));
            army = new UnitArmy(null, castle, lineup, new List<Entity>(), new List<Entity>(), layout.EffectBank, triggerEventQueue);
            SetField(army, "alive", new List<Unit>(units));
            body = NewBody();
            lineup.Set(new List<PartBody> { body });
            castle.WallHp = WALL;
            castle.Refill();
            army.Refill(FULL);
            army.Health.Begin();
        }

        // 만든 것을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) if (item != null) Object.DestroyImmediate(item);
            created.Clear();
            units.Clear();
        }

        // 병사의 공격으로 성벽을 최대 체력 비율만큼 깎는다
        private void HitWall(double ratio)
        {
            castle.TakeDamage(Damage(castle.MaxHp * ratio, units[0]));
        }

        // 성벽이 처음 절반이 될 때 한 번만 알리고, 다시 채우면 또 알린다
        [Test]
        public void OnHalved_WallHalf_RaisedOncePerDuel()
        {
            int count = 0;
            castle.OnHalved += () => count++;
            HitWall(0.4d);
            Assert.AreEqual(0, count);
            HitWall(0.2d);
            HitWall(0.2d);
            Assert.AreEqual(1, count);
            castle.Refill();
            HitWall(0.6d);
            Assert.AreEqual(2, count);
        }

        // 관전 화면에서 남의 체력을 보일 때는 절반이 되어도 알리지 않는다
        [Test]
        public void OnHalved_ShownHp_NotRaised()
        {
            int count = 0;
            castle.OnHalved += () => count++;
            castle.ShowWall(WALL * 0.3d, WALL);
            Assert.AreEqual(0, count);
        }

        // 지원군은 빈자리의 절반이고, 한 명이 안 되는 몫은 다음으로 넘긴다
        [TestCase(12, 6, 6)]
        [TestCase(4, 2, 2)]
        [TestCase(3, 1, 2)]
        [TestCase(1, 0, 1)]
        [TestCase(0, 0, 0)]
        public void CountReinforcement_ByVacancy_SendsHalf(int vacancy, int first, int second)
        {
            float carried = 0f;
            Assert.AreEqual(first, Barracks.CountReinforcement(vacancy, ref carried));
            Assert.AreEqual(second, Barracks.CountReinforcement(vacancy, ref carried));
        }

        // 자리가 다 차면 넘겨 둔 몫도 버린다
        [Test]
        public void CountReinforcement_Full_ClearsCarried()
        {
            float carried = 0.5f;
            Barracks.CountReinforcement(0, ref carried);
            Assert.AreEqual(0f, carried);
        }

        // 대결이 길어져 받은 가속만큼 기물의 속도도 빨라진다
        [Test]
        public void DuelHaste_Doubled_DoublesSpeed()
        {
            double before = body.Speed;
            body.DuelHaste = 2d;
            Assert.AreEqual(before * 2d, body.Speed, 0.001d);
        }

        // 성벽은 병사의 공격에만 깎이고, 병사가 맞아도 그대로다
        [Test]
        public void TakeDamage_Wall_OnlyByUnits()
        {
            double full = castle.MaxHp;
            units[1].TakeDamage(Damage(5d));
            castle.TakeDamage(Damage(50d));
            Assert.AreEqual(full, castle.Hp, 0.001d);
            castle.TakeDamage(Damage(50d, units[0]));
            Assert.AreEqual(full - 50d, castle.Hp, 0.001d);
        }

        // 성벽은 회복으로 차지 않고, 다 깎이면 부서진다
        [Test]
        public void TakeDamage_FullHp_BreaksWall()
        {
            HitWall(0.5d);
            army.Health.Heal(body, FULL);
            Assert.AreEqual(castle.MaxHp * 0.5d, castle.Hp, 0.001d);
            HitWall(0.5d);
            Assert.IsTrue(castle.IsDead);
        }

        // 회복은 다친 병사에게 다친 만큼 나뉘고 최대까지만 찬다
        [Test]
        public void Heal_Hurt_SplitsByMissingHp()
        {
            units[0].TakeDamage(Damage(12d));
            units[1].TakeDamage(Damage(4d));
            Assert.AreEqual(8d, army.Health.Heal(body, 8d), 0.001d);
            Assert.AreEqual(UNIT - 6d, units[0].Hp, 0.001d);
            Assert.AreEqual(UNIT - 2d, units[1].Hp, 0.001d);
            Assert.AreEqual(8d, army.Health.Heal(body, 50d), 0.001d);
            Assert.AreEqual(FULL, ArmyHp, 0.001d);
        }

        // 쓰러진 병사는 회복으로 되살아나지 않는다
        [Test]
        public void Heal_DeadUnit_StaysDead()
        {
            units[0].TakeDamage(Damage(UNIT));
            army.Health.Heal(body, 50d);
            Assert.IsTrue(units[0].IsDead);
            Assert.AreEqual(UNIT * 2d, ArmyHp, 0.001d);
        }

        // 보호막은 병사들에게 나뉘고 시작 체력의 절반까지만 쌓인다
        [Test]
        public void AddShield_OverLimit_SplitsUpToHalf()
        {
            army.Health.AddShield(body, 9d);
            Assert.AreEqual(3d, units[2].Shield, 0.001d);
            army.Health.AddShield(body, FULL);
            Assert.AreEqual(FULL * 0.5d, army.Health.Shield, 0.001d);
        }

        // 병사의 보호막이 체력보다 먼저 깎이고 철갑은 보호막을 무시한다
        [TestCase(false, 20d, 2d)]
        [TestCase(true, 12d, 10d)]
        public void TakeDamage_Shield_SpentUnlessPiercing(bool isPiercing, double hp, double shield)
        {
            units[0].AddShield(10d);
            units[0].TakeDamage(Damage(8d, isPiercing ? Piercer() : null));
            Assert.AreEqual(hp, units[0].Hp, 0.001d);
            Assert.AreEqual(shield, units[0].Shield, 0.001d);
        }

        // 보호막을 빼앗기면 가진 만큼만 잃는다
        [Test]
        public void TakeShield_MoreThanHeld_TakesAll()
        {
            army.Health.AddShield(body, 9d);
            Assert.AreEqual(9d, army.Health.TakeShield(50d), 0.001d);
            Assert.AreEqual(0d, army.Health.Shield, 0.001d);
        }

        // 대가는 남은 체력만큼 나눠 내고 그것으로 쓰러지지는 않는다
        [Test]
        public void Pay_TooMuch_NeverKills()
        {
            army.Health.Pay(body, 6d);
            Assert.AreEqual(UNIT - 2d, units[0].Hp, 0.001d);
            army.Health.Pay(body, FULL * 10d);
            foreach (Unit unit in units) Assert.IsFalse(unit.IsDead);
        }

        // 돌격 전에 받은 보호막과 대가는 돌격할 때 나뉜다
        [Test]
        public void Begin_PendingShieldAndPay_AppliesOnCharge()
        {
            army.Refill(FULL);
            army.Health.AddShield(body, 6d);
            army.Health.Pay(body, 3d);
            Assert.AreEqual(0d, units[0].Shield, 0.001d);
            army.Health.Begin();
            Assert.AreEqual(2d, units[0].Shield, 0.001d);
            Assert.AreEqual(UNIT - 1d, units[0].Hp, 0.001d);
        }

        // 기물이 준 회복·보호막·대가는 그 기물의 사건으로 한 번씩 알린다
        [Test]
        public void Health_GivenByPiece_RaisesEventOnce()
        {
            body.Lose(6d);
            body.Heal(6d);
            body.AddShield(6d);
            Dictionary<ETrigger, int> counts = new Dictionary<ETrigger, int>();
            triggerEventQueue.Advance(TriggerEventQueue.CHAIN_DELAY, true);
            while (triggerEventQueue.TryDequeue(out TriggerEvent raised, out int _))
            {
                Assert.AreEqual(body.Part, raised.Part);
                counts[raised.Trigger] = counts.TryGetValue(raised.Trigger, out int count) ? count + 1 : 1;
            }
            Assert.AreEqual(1, counts[ETrigger.Drained]);
            Assert.AreEqual(1, counts[ETrigger.Restored]);
            Assert.AreEqual(1, counts[ETrigger.Shielded]);
        }

        // 부대를 새로 만들어도 다시 채우면 체력 기준과 기물의 방어가 돌아온다
        [Test]
        public void Refill_NewArmy_RestoresHpAndDefence()
        {
            SetPassive(Passive(Stat(EStatType.Evasion, 0.2d)));
            UnitArmy rebuilt = new UnitArmy(null, castle, lineup, new List<Entity>(), new List<Entity>(), layout.EffectBank, triggerEventQueue);
            Assert.AreEqual(0d, rebuilt.Health.StartHp);
            rebuilt.Refill(FULL);
            Assert.AreEqual(FULL, rebuilt.Health.StartHp, 0.001d);
            Assert.AreEqual(0.2d, rebuilt.Defence.Evasion, 0.001d);
        }

        // 성벽이 처음으로 10% 줄 때마다 한 번씩, 부서질 때까지 9번 알린다
        [Test]
        public void TakeDamage_EachTenPercent_RaisesOnce()
        {
            HitWall(0.25d);
            Assert.AreEqual(2, CountEvents(ETrigger.HpStep));
            HitWall(0.04d);
            Assert.AreEqual(0, CountEvents(ETrigger.HpStep));
            HitWall(1d);
            Assert.AreEqual(7, CountEvents(ETrigger.HpStep));
        }

        // 기물의 피해 한도는 병사가 한 번에 받는 피해를 막는다
        [Test]
        public void TakeDamage_DamageCap_LimitsAmount()
        {
            UseDefence(units[0]);
            SetPassive(Passive(Stat(EStatType.DamageCap, 6d)));
            units[0].TakeDamage(Damage(15d));
            Assert.AreEqual(UNIT - 6d, units[0].Hp, 0.001d);
        }

        // 기물들의 회피와 반사는 최대까지만 더해진다
        [Test]
        public void Refresh_ManyDefences_StopAtMax()
        {
            const double MOST = 0.4d;
            SetPassive(Passive(Stat(EStatType.Evasion, 0.7d)));
            Assert.AreEqual(MOST, army.Defence.Evasion, 0.001d);
            SetPassive(Passive(Stat(EStatType.ReflectChance, 0.7d)));
            Assert.AreEqual(MOST, army.Defence.ReflectChance, 0.001d);
        }

        // 넉백 힘만큼 밀려나고 힘이 0이면 밀리지 않는다
        [TestCase(0d)]
        [TestCase(0.3d)]
        [TestCase(1.2d)]
        public void Unit_KnockbackPower_PushesThatFar(double power)
        {
            const float STEP = 0.001f;      // 한 번에 흘릴 시간 (초)
            const int STEPS = 1000;         // 다 밀려날 때까지 흘릴 횟수
            const float TOLERANCE = 0.02f;  // 거리 오차 (m)
            Unit unit = NewUnit(30d);
            GroundMover mover = new GroundMover(unit.transform, 0f);
            SetField(unit, "mover", mover);
            SetField(unit, "targeting", new UnitTargeting(unit, new RivalField(new List<Entity>())));
            unit.TakeDamage(new DamageContext(1d, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, power));
            for (int i = 0; i < STEPS; i++) mover.TickKnockback(STEP);
            Assert.AreEqual((float)power, Mathf.Abs(unit.transform.position.x), TOLERANCE);
        }

        // 병사는 가시 피해를 피할 수 있지만 도트 피해는 피하지 못한다
        [Test]
        public void Unit_Evasion_BlocksThornsNotDots()
        {
            Unit unit = NewUnit(30d);
            unit.Stats.AddModifier(new StatModifier(EStatType.Evasion, EStatModType.Flat, 1d), this);
            unit.TakeDamage(new DamageContext(5d, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, null, true));
            Assert.AreEqual(30d, unit.Hp, 0.001d);
            unit.Perish();
            Assert.IsTrue(unit.IsDead);
        }

        // 병사는 쓰러질 피해를 한 번만 체력 1로 버틴다
        [Test]
        public void Unit_LastStand_SurvivesOnce()
        {
            Unit unit = NewUnit(30d);
            unit.EffectAccount.AddEffect(new SurviveOncePassiveEffect(), unit.Part, 1d);
            unit.TakeDamage(Damage(50d));
            Assert.AreEqual(1d, unit.Hp, 0.001d);
            unit.TakeDamage(Damage(50d));
            Assert.IsTrue(unit.IsDead);
        }

        // 옆에 지키는 병사가 있으면 쓰러질 피해를 한 번만 대신 받는다
        [Test]
        public void Unit_Guarded_HandsOverLethalHitOnce()
        {
            const double HP = 10d;
            Unit victim = NewUnit(HP);
            Unit guard = NewUnit(HP * 3d);
            guard.Stats.AddModifier(new StatModifier(EStatType.Guard, EStatModType.Flat, 1d), this);
            victim.FindGuard = _ => guard.CanGuard ? guard : null;
            victim.TakeDamage(Damage(HP));
            Assert.AreEqual(HP, victim.Hp);
            Assert.AreEqual(HP * 2d, guard.Hp);
            victim.TakeDamage(Damage(HP));
            Assert.IsTrue(victim.IsDead);
        }

        // 받는 원거리 피해 감소는 사거리가 긴 병사의 공격만 줄인다
        [TestCase(2d, 6d)]
        [TestCase(3.5d, 8d)]
        public void Unit_RangedTaken_CutsShotsOnly(double range, double expected)
        {
            Unit victim = NewUnit(10d);
            victim.Stats.AddModifier(new StatModifier(EStatType.RangedTaken, EStatModType.PercentMult, -0.5d), this);
            Unit attacker = NewUnit(10d);
            attacker.Stats.AddStat(new ModifierStat(EStatType.AttackRange, range));
            victim.TakeDamage(Damage(4d, attacker));
            Assert.AreEqual(expected, victim.Hp, 0.0001d);
        }

        // 줄에 쌓인 사건을 모두 꺼내 그 종류만 센다
        private int CountEvents(ETrigger trigger)
        {
            int count = 0;
            triggerEventQueue.Advance(TriggerEventQueue.CHAIN_DELAY, true);
            while (triggerEventQueue.TryDequeue(out TriggerEvent triggerEvent, out int _)) if (triggerEvent.Trigger == trigger) count++;
            return count;
        }

        // 병사가 기물들의 방어 효과를 받게 한다
        private void UseDefence(Unit unit)
        {
            SetField(unit, "defence", army.Defence);
        }

        // 기물에 패시브를 주고 다시 계산한다
        private void SetPassive(PassiveAbility passive)
        {
            SetField(body.Part.Data, "passives", new List<PassiveAbility> { passive });
            layout.EffectBank.RefreshPassives(layout.Board);
            army.Defence.Refresh(lineup.All);
        }

        // 조립 모델에 기물을 놓고 몸을 만든다
        private PartBody NewBody()
        {
            Assert.IsTrue(layout.TryRestore(Piece(), new Vector2Int(2, 2), 0));
            PartBody made = NewObject("Body").AddComponent<PartBody>();
            typeof(PartBody).GetProperty(nameof(PartBody.Part)).SetValue(made, layout.Placed[0]);
            typeof(PartBody).GetProperty(nameof(PartBody.Stats)).SetValue(made, TestStats.Create());
            typeof(PartBody).GetProperty(nameof(PartBody.EffectBank)).SetValue(made, layout.EffectBank);
            SetField(made, "armyHealth", army.Health);
            return made;
        }

        // 체력을 가득 채운 병사를 만든다
        private Unit NewUnit(double hp)
        {
            Unit unit = NewObject("Unit").AddComponent<Unit>();
            SetStats(unit, hp);
            unit.Refill();
            typeof(Unit).GetProperty(nameof(Unit.Part)).SetValue(unit, new PlacedPart(Piece(), Vector2Int.zero, 0));
            SetField(unit, "effectBank", layout.EffectBank);
            layout.EffectBank.Open(unit.Part);
            return unit;
        }

        // 최대 체력이 그 값인 스탯을 넣는다
        private static void SetStats(Entity entity, double maxHp)
        {
            StatContainer stats = TestStats.Create();
            stats.AddModifier(new StatModifier(EStatType.MaxHp, EStatModType.Flat, maxHp - stats.GetValue(EStatType.MaxHp)), entity);
            typeof(Entity).GetProperty(nameof(Entity.Stats)).SetValue(entity, stats);
        }

        // 철갑 패시브를 가진 공격 기물을 만든다
        private PlacedPart Piercer()
        {
            PieceData data = Piece();
            SetField(data, "passives", new List<PassiveAbility> { Passive(Stat(EStatType.Piercing, 1d)) });
            CastleLayout other = new CastleLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), layout.EffectBank);
            Assert.IsTrue(other.TryRestore(data, new Vector2Int(2, 2), 0));
            return other.Placed[0];
        }

        // 배율과 크리티컬이 없는 피해를 만든다
        private static DamageContext Damage(double amount, object attacker = null)
        {
            return new DamageContext(amount, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, attacker);
        }

        // 한 칸 기물을 만든다
        private PieceData Piece()
        {
            PieceData data = ScriptableObject.CreateInstance<PieceData>();
            created.Add(data);
            SetField(data, "kind", EPieceKind.Armor);
            SetField(data, "stars", PieceStarsTests.Cross());
            return data;
        }

        // 더하는 스탯 효과를 만든다
        private static StatPassiveEffect Stat(EStatType type, double value)
        {
            StatPassiveEffect effect = new StatPassiveEffect();
            SetField(effect, "stat", new StatModifier(type, EStatModType.Flat, value));
            return effect;
        }

        // 효과 하나를 그 범위에 거는 패시브를 만든다
        private static PassiveAbility Passive(PassiveEffect effect, ENeighborArea area = ENeighborArea.Self)
        {
            PassiveAbility passive = new PassiveAbility();
            SetField(passive, "area", area);
            SetField(passive, "effects", new List<PassiveEffect> { effect });
            return passive;
        }

        // 지울 목록에 넣은 오브젝트를 만든다
        private GameObject NewObject(string name)
        {
            GameObject item = new GameObject(name);
            created.Add(item);
            return item;
        }

        // 비공개 필드를 채운다
        private static void SetField(object target, string name, object value)
        {
            Type type = target.GetType();
            FieldInfo field = null;
            for (; field == null; type = type.BaseType) field = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            field.SetValue(target, value);
        }
    }
}
