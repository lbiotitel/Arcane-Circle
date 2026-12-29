using System;
using System.Collections.Generic;
using System.Reflection;
using Combat;
using Items;
using NUnit.Framework;
using Stats;
using UnityEngine;
using WagonSystem;
using Object = UnityEngine.Object;

namespace RunSystem.Tests
{
    // 부대 체력의 합과 회복·보호막·대가 나누기, 병사의 방어 검증
    public class CastleDamageTests
    {
        private const double UNIT = 20d;          // 병사 하나의 체력
        private const double FULL = UNIT * 3d;    // 병사 셋의 체력
        private readonly List<Object> created = new List<Object>();
        private readonly List<Unit> units = new List<Unit>();
        private WagonLayout layout;
        private Castle castle;
        private PartBody body;
        private DuelEventQueue duelEventQueue;

        // 기물 하나와 병사 셋을 가진 성을 만들어 돌격시킨다
        [SetUp]
        public void SetUp()
        {
            layout = new WagonLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), new EffectBank());
            castle = NewObject("Castle").AddComponent<Castle>();
            SetStats(castle, 0d);
            duelEventQueue = new DuelEventQueue();
            duelEventQueue.Open();
            castle.JoinDuel(duelEventQueue, EDuelSide.Player);
            body = NewBody();
            castle.SetParts(new List<PartBody> { body });
            for (int i = 0; i < 3; i++) units.Add(NewUnit(UNIT));
            UnitArmy army = new UnitArmy(null, castle, new List<Entity>(), new List<Entity>(), layout.EffectBank, duelEventQueue);
            SetField(army, "alive", new List<Unit>(units));
            castle.SetArmy(army);
            castle.Refill(FULL);
            castle.Begin();
        }

        // 만든 것을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) if (item != null) Object.DestroyImmediate(item);
            created.Clear();
            units.Clear();
        }

        // 우리 체력은 살아 있는 병사들의 합이고, 성은 맞지 않는다
        [Test]
        public void Hp_SumsUnits_CastleIsNeverHit()
        {
            units[1].TakeDamage(Damage(5d));
            castle.TakeDamage(Damage(50d));
            Assert.AreEqual(FULL - 5d, castle.Hp, 0.001d);
            units[0].TakeDamage(Damage(UNIT * 2d));
            Assert.AreEqual(FULL - UNIT - 5d, castle.Hp, 0.001d);
            Assert.AreEqual(FULL, castle.StartHp, 0.001d);
        }

        // 회복은 다친 병사에게 다친 만큼 나뉘고 최대까지만 찬다
        [Test]
        public void Heal_Hurt_SplitsByMissingHp()
        {
            units[0].TakeDamage(Damage(12d));
            units[1].TakeDamage(Damage(4d));
            Assert.AreEqual(8d, castle.Heal(body, 8d), 0.001d);
            Assert.AreEqual(UNIT - 6d, units[0].Hp, 0.001d);
            Assert.AreEqual(UNIT - 2d, units[1].Hp, 0.001d);
            Assert.AreEqual(8d, castle.Heal(body, 50d), 0.001d);
            Assert.AreEqual(FULL, castle.Hp, 0.001d);
        }

        // 쓰러진 병사는 회복으로 되살아나지 않는다
        [Test]
        public void Heal_DeadUnit_StaysDead()
        {
            units[0].TakeDamage(Damage(UNIT));
            castle.Heal(body, 50d);
            Assert.IsTrue(units[0].IsDead);
            Assert.AreEqual(UNIT * 2d, castle.Hp, 0.001d);
        }

        // 보호막은 병사들에게 나뉘고 시작 체력의 절반까지만 쌓인다
        [Test]
        public void AddShield_OverLimit_SplitsUpToHalf()
        {
            castle.AddShield(body, 9d);
            Assert.AreEqual(3d, units[2].Shield, 0.001d);
            castle.AddShield(body, FULL);
            Assert.AreEqual(FULL * 0.5d, castle.Shield, 0.001d);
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
            castle.AddShield(body, 9d);
            Assert.AreEqual(9d, castle.TakeShield(50d), 0.001d);
            Assert.AreEqual(0d, castle.Shield, 0.001d);
        }

        // 대가는 남은 체력만큼 나눠 내고 그것으로 쓰러지지는 않는다
        [Test]
        public void Pay_TooMuch_NeverKills()
        {
            castle.Pay(body, 6d);
            Assert.AreEqual(UNIT - 2d, units[0].Hp, 0.001d);
            castle.Pay(body, FULL * 10d);
            foreach (Unit unit in units) Assert.IsFalse(unit.IsDead);
        }

        // 돌격 전에 받은 보호막과 대가는 돌격할 때 나뉜다
        [Test]
        public void Begin_PendingShieldAndPay_AppliesOnCharge()
        {
            castle.Refill(FULL);
            castle.AddShield(body, 6d);
            castle.Pay(body, 3d);
            Assert.AreEqual(0d, units[0].Shield, 0.001d);
            castle.Begin();
            Assert.AreEqual(2d, units[0].Shield, 0.001d);
            Assert.AreEqual(UNIT - 1d, units[0].Hp, 0.001d);
        }

        // 체력이 처음으로 10% 줄 때마다 한 번씩 알리고, 회복한 뒤 다시 지나도 알리지 않는다
        [Test]
        public void CountSteps_EachTenPercent_RaisesOnce()
        {
            CastleHealth health = (CastleHealth)typeof(Castle).GetField("castleHealth", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(castle);
            units[0].TakeDamage(Damage(FULL * 0.25d));
            health.CountSteps();
            Assert.AreEqual(2, CountEvents(ETrigger.HpStep));
            castle.Heal(body, FULL);
            health.CountSteps();
            units[1].TakeDamage(Damage(FULL * 0.2d));
            health.CountSteps();
            Assert.AreEqual(0, CountEvents(ETrigger.HpStep));
            foreach (Unit unit in units) unit.TakeDamage(Damage(FULL));
            health.CountSteps();
            Assert.AreEqual(7, CountEvents(ETrigger.HpStep));
        }

        // 기물의 피해 한도는 병사가 한 번에 받는 피해를 막는다
        [Test]
        public void TakeDamage_DamageCap_LimitsAmount()
        {
            UseCastle(units[0]);
            SetPassive(Passive(Stat(EStatType.DamageCap, 6d)));
            units[0].TakeDamage(Damage(15d));
            Assert.AreEqual(UNIT - 6d, units[0].Hp, 0.001d);
        }

        // 기물들의 회피와 반사는 최대까지만 더해진다
        [Test]
        public void RefreshStats_ManyDefences_StopAtMax()
        {
            const double MOST = 0.4d;
            SetPassive(Passive(Stat(EStatType.Evasion, 0.7d)));
            Assert.AreEqual(MOST, castle.Evasion, 0.001d);
            SetPassive(Passive(Stat(EStatType.ReflectChance, 0.7d)));
            Assert.AreEqual(MOST, castle.ReflectChance, 0.001d);
        }

        // 대결 배율은 맞은 피해에만 곱하고 대가로 잃는 체력에는 곱하지 않는다
        [Test]
        public void DamageScale_AppliesToHitsOnly()
        {
            UseCastle(units[0]);
            castle.DamageScale = 2d;
            units[0].TakeDamage(Damage(5d));
            Assert.AreEqual(UNIT - 10d, units[0].Hp, 0.001d);
            units[0].Pay(5d);
            Assert.AreEqual(UNIT - 15d, units[0].Hp, 0.001d);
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
            duelEventQueue.Advance(DuelEventQueue.CHAIN_DELAY, true);
            while (duelEventQueue.TryDequeue(out DuelEvent duelEvent, out int _)) if (duelEvent.Trigger == trigger) count++;
            return count;
        }

        // 병사가 성의 방어 효과를 받게 한다
        private void UseCastle(Unit unit)
        {
            SetField(unit, "castle", castle);
        }

        // 기물에 패시브를 주고 다시 계산한다
        private void SetPassive(PassiveAbility passive)
        {
            SetField(body.Part.Data, "passives", new List<PassiveAbility> { passive });
            layout.EffectBank.RefreshPassives(layout.Board);
            castle.RefreshStats(new List<StatModifier>());
        }

        // 조립 모델에 기물을 놓고 몸을 만든다
        private PartBody NewBody()
        {
            Assert.IsTrue(layout.TryRestore(Piece(), new Vector2Int(2, 2), 0));
            PartBody made = NewObject("Body").AddComponent<PartBody>();
            typeof(PartBody).GetProperty(nameof(PartBody.Part)).SetValue(made, layout.Placed[0]);
            typeof(PartBody).GetProperty(nameof(PartBody.Stats)).SetValue(made, TestStats.Create());
            typeof(PartBody).GetProperty(nameof(PartBody.EffectBank)).SetValue(made, layout.EffectBank);
            SetField(made, "castle", castle);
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
            WagonPartData data = Piece();
            SetField(data, "passives", new List<PassiveAbility> { Passive(Stat(EStatType.Piercing, 1d)) });
            WagonLayout other = new WagonLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), layout.EffectBank);
            Assert.IsTrue(other.TryRestore(data, new Vector2Int(2, 2), 0));
            return other.Placed[0];
        }

        // 배율과 크리티컬이 없는 피해를 만든다
        private static DamageContext Damage(double amount, object attacker = null)
        {
            return new DamageContext(amount, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, attacker);
        }

        // 한 칸 기물을 만든다
        private WagonPartData Piece()
        {
            WagonPartData data = ScriptableObject.CreateInstance<WagonPartData>();
            created.Add(data);
            SetField(data, "kind", EWagonPartKind.Armor);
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
