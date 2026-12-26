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
    // 마차가 맞는 순서와 체력 분배, 병사의 방어 검증
    public class WagonDamageTests
    {
        private const double CHASSIS = 100d;
        private const double PART = 20d;
        private readonly List<Object> created = new List<Object>();
        private readonly List<PartBody> bodies = new List<PartBody>();
        private WagonLayout layout;
        private Wagon wagon;
        private PartBody struck;
        private bool broke;
        private double lost;

        // 앞에서부터 앞·가운데·뒤 기물 셋을 놓은 마차를 만든다 (상대는 오른쪽)
        [SetUp]
        public void SetUp()
        {
            layout = new WagonLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), new EffectBank());
            wagon = NewObject("Wagon").AddComponent<Wagon>();
            SetStats(wagon, CHASSIS + PART * 3d);
            wagon.JoinDuel(new DuelEventQueue(), EDuelSide.Player);
            wagon.Lineup.FrontSide = 1f;
            for (int i = 0; i < 3; i++) bodies.Add(NewBody(i, 2f - i * 2f));
            Attach();
            wagon.Refill();
            Watch();
        }

        // 만든 것을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) if (item != null) Object.DestroyImmediate(item);
            created.Clear();
            bodies.Clear();
            struck = null;
            broke = false;
            lost = 0d;
        }

        // 맞은 기물만 깎이고 맞은 기물과 깎인 양이 알려진다
        [Test]
        public void TakeDamage_Part_LosesOwnHp()
        {
            bodies[1].TakeDamage(Damage(5d));
            Assert.AreEqual(PART - 5d, bodies[1].Hp, 0.001d);
            Assert.AreEqual(PART, bodies[0].Hp, 0.001d);
            Assert.AreEqual(CHASSIS + PART * 3d - 5d, wagon.Hp, 0.001d);
            Assert.AreEqual(bodies[1], struck);
            Assert.AreEqual(5d, lost, 0.001d);
            Assert.IsFalse(broke);
        }

        // 넘친 피해는 버려지고, 철갑이면 앞줄 기물부터 이어서 깎는다
        [TestCase(false, 20d, 20d)]
        [TestCase(true, 0d, 10d)]
        public void TakeDamage_Overflow_OnlyPiercingContinues(bool piercing, double front, double back)
        {
            bodies[1].TakeDamage(Damage(50d, piercing ? Piercer() : null));
            Assert.AreEqual(0d, bodies[1].Hp, 0.001d);
            Assert.AreEqual(front, bodies[0].Hp, 0.001d);
            Assert.AreEqual(back, bodies[2].Hp, 0.001d);
            Assert.AreEqual(bodies[1], struck);
            Assert.IsTrue(broke);
        }

        // 철갑이 기물을 모두 부수면 차체까지 이어진다
        [Test]
        public void TakeDamage_PiercingAllParts_HitsChassis()
        {
            bodies[0].TakeDamage(Damage(PART * 3d + 7d, Piercer()));
            Assert.AreEqual(CHASSIS - 7d, wagon.Hp, 0.001d);
            Assert.AreEqual(wagon, wagon.GetTarget(Vector3.zero));
        }

        // 차체를 직접 맞히면 맞은 기물 없이 차체가 깎인다
        [Test]
        public void TakeDamage_Chassis_ReportsNoPart()
        {
            foreach (PartBody body in bodies) body.TakeDamage(Damage(PART));
            wagon.TakeDamage(Damage(10d));
            Assert.AreEqual(CHASSIS - 10d, wagon.Hp, 0.001d);
            Assert.IsNull(struck);
            Assert.AreEqual(10d, lost, 0.001d);
        }

        // 보호막이 먼저 깎이고 철갑은 보호막을 무시한다
        [TestCase(false, 20d, 2d)]
        [TestCase(true, 12d, 10d)]
        public void TakeDamage_Shield_SpentUnlessPiercing(bool piercing, double hp, double shield)
        {
            bodies[0].AddShield(10d);
            bodies[0].TakeDamage(Damage(8d, piercing ? Piercer() : null));
            Assert.AreEqual(hp, bodies[0].Hp, 0.001d);
            Assert.AreEqual(shield, bodies[0].Shield, 0.001d);
            Assert.AreEqual(shield, wagon.Shield, 0.001d);
        }

        // 한 번에 받는 피해는 한도까지만 들어온다
        [Test]
        public void TakeDamage_DamageCap_LimitsAmount()
        {
            SetPassives(1, Passive(Stat(EStatType.DamageCap, 6d)));
            bodies[1].TakeDamage(Damage(15d));
            Assert.AreEqual(PART - 6d, bodies[1].Hp, 0.001d);
        }

        // 이웃이 나눠 받는 몫만큼 맞은 기물이 덜 깎인다
        [Test]
        public void TakeDamage_Guarded_SharesWithGuardian()
        {
            GuardNeighborPassiveEffect share = new GuardNeighborPassiveEffect();
            SetField(share, "ratio", 0.5f);
            SetPassives(0, Passive(share, ENeighborArea.Star));
            bodies[1].TakeDamage(Damage(10d));
            Assert.AreEqual(PART - 5d, bodies[1].Hp, 0.001d);
            Assert.AreEqual(PART - 5d, bodies[0].Hp, 0.001d);
        }

        // 대결 배율은 맞은 피해에만 곱하고 대가로 잃는 체력에는 곱하지 않는다
        [Test]
        public void DamageScale_AppliesToHitsOnly()
        {
            wagon.DamageScale = 2d;
            bodies[0].TakeDamage(Damage(5d));
            bodies[1].Lose(5d);
            Assert.AreEqual(PART - 10d, bodies[0].Hp, 0.001d);
            Assert.AreEqual(PART - 5d, bodies[1].Hp, 0.001d);
        }

        // 대가로 잃는 체력은 보호막을 거치지 않고 다른 기물로 넘치지 않는다
        [Test]
        public void Lose_IgnoresShieldWithoutOverflow()
        {
            bodies[0].AddShield(10d);
            bodies[0].Lose(PART + 50d);
            Assert.AreEqual(0d, bodies[0].Hp, 0.001d);
            Assert.AreEqual(PART, bodies[1].Hp, 0.001d);
            Assert.AreEqual(bodies[0], struck);
            Assert.AreEqual(PART, lost, 0.001d);
            Assert.IsTrue(broke);
        }

        // 함께 닳으면 차체와 기물이 저마다 최대 체력 비율만큼 깎인다
        [Test]
        public void Wear_CutsEveryPartByRatio()
        {
            wagon.DamageScale = 3d;
            bodies[0].AddShield(10d);
            wagon.Wear(0.1d);
            foreach (PartBody body in bodies) Assert.AreEqual(PART * 0.9d, body.Hp, 0.001d);
            Assert.AreEqual((CHASSIS + PART * 3d) * 0.9d, wagon.Hp, 0.001d);
            Assert.IsNull(struck);
        }

        // 맞은 뒤 다른 기물이 이어서 맞아도 바깥 피해의 알림이 바뀌지 않는다
        [Test]
        public void TakeDamage_Nested_KeepsOuterReport()
        {
            List<(PartBody body, bool broke)> reports = new List<(PartBody body, bool broke)>();
            bool nested = false;
            wagon.OnStruck += (body, _, isBroken) =>
            {
                if (!nested)
                {
                    nested = true;
                    bodies[2].TakeDamage(Damage(PART));
                }
                reports.Add((body, isBroken));
            };
            bodies[0].TakeDamage(Damage(3d));
            Assert.AreEqual(PART - 3d, bodies[0].Hp, 0.001d);
            Assert.AreEqual(0d, bodies[2].Hp, 0.001d);
            Assert.AreEqual((bodies[2], true), reports[0]);
            Assert.AreEqual((bodies[0], false), reports[1]);
        }

        // 포탑은 상대 쪽으로 가장 나온 줄부터 노리고, 도발한 기물을 먼저 노린다
        [Test]
        public void GetTarget_FrontRowFirst_UnlessTaunted()
        {
            Assert.AreEqual(bodies[0], wagon.GetTarget(Vector3.zero));
            Taunt(bodies[2], 1);
            Assert.AreEqual(bodies[2], wagon.GetTarget(Vector3.zero));
            bodies[2].TakeDamage(Damage(1d, new PlacedPart(Piece(), Vector2Int.zero, 0)));
            Assert.AreEqual(bodies[0], wagon.GetTarget(Vector3.zero));
            bodies[0].TakeDamage(Damage(PART));
            Assert.AreEqual(bodies[1], wagon.GetTarget(Vector3.zero));
        }

        // 뒷줄과 약한 기물 조준은 그 기물을 고른다
        [Test]
        public void FindAimed_BackRowAndWeakest()
        {
            bodies[1].TakeDamage(Damage(5d));
            Assert.AreEqual(bodies[2], wagon.FindAimed(EAim.BackRow));
            Assert.AreEqual(bodies[1], wagon.FindAimed(EAim.Weakest));
            Assert.IsNull(wagon.FindAimed(EAim.None));
        }

        // 되살린 기물은 그 비율의 체력으로 돌아오고 마차 체력에 더해진다
        [Test]
        public void TryRevivePart_Broken_ReturnsWithRatio()
        {
            bodies[0].TakeDamage(Damage(PART));
            Assert.IsTrue(wagon.TryRevivePart(bodies[0].Part, 0.5d));
            Assert.AreEqual(PART * 0.5d, bodies[0].Hp, 0.001d);
            Assert.AreEqual(CHASSIS + PART * 2.5d, wagon.Hp, 0.001d);
            Assert.IsFalse(wagon.TryRevivePart(bodies[0].Part, 0.5d));
        }

        // 흡혈은 다친 기물을 차례로 채우고 채운 양을 준다
        [Test]
        public void Heal_FillsHurtParts()
        {
            bodies[0].TakeDamage(Damage(5d));
            bodies[1].TakeDamage(Damage(5d));
            Assert.AreEqual(8d, wagon.Heal(8d), 0.001d);
            Assert.AreEqual(PART, bodies[0].Hp, 0.001d);
            Assert.AreEqual(PART - 2d, bodies[1].Hp, 0.001d);
            Assert.AreEqual(CHASSIS + PART * 3d - 2d, wagon.Hp, 0.001d);
        }

        // 최대 체력은 기물과 차체의 기본 체력 비율대로 나뉜다
        [Test]
        public void Refill_ScalesPartsByRatio()
        {
            wagon.Stats.AddModifier(new StatModifier(EStatType.MaxHp, EStatModType.Flat, wagon.MaxHp), this);
            wagon.Refill();
            Assert.AreEqual(PART * 2d, bodies[0].Hp, 0.001d);
            Assert.AreEqual(2d, bodies[0].HpScale, 0.001d);
            Assert.AreEqual((CHASSIS + PART * 3d) * 2d, wagon.Hp, 0.001d);
        }

        // 병사는 가시 피해를 피할 수 있지만 도트 피해는 피하지 못한다
        [Test]
        public void Unit_Evasion_BlocksThornsNotDots()
        {
            Unit unit = NewUnit(30d);
            unit.Stats.AddModifier(new StatModifier(EStatType.Evasion, EStatModType.Flat, 1d), this);
            unit.TakeDamage(new DamageContext(5d, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, null, true));
            Assert.AreEqual(30d, unit.Hp, 0.001d);
            typeof(Unit).GetMethod("Explode", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(unit, null);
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

        // 기물 몸을 마차에 붙인다
        private void Attach()
        {
            WagonHealth wagonHealth = (WagonHealth)typeof(Wagon).GetProperty("WagonHealth", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(wagon);
            wagonHealth.Init(wagon.Stats, CHASSIS);
            wagon.SetParts(bodies);
        }

        // 피해 알림을 적어 둔다
        private void Watch()
        {
            wagon.OnStruck += (body, result, isBroken) =>
            {
                struck = body;
                broke = isBroken;
                lost = result.Amount;
            };
        }

        // 적의 공격을 그 기물로 끌어온다
        private void Taunt(PartBody body, int count)
        {
            wagon.Lineup.Taunt(body, count);
        }

        // 그 기물에 패시브를 주고 다시 계산한다
        private void SetPassives(int index, PassiveAbility passive)
        {
            SetField(bodies[index].Part.Data, "passives", new List<PassiveAbility> { passive });
            layout.EffectBank.RefreshPassives(layout.Board);
        }

        // 조립 모델의 한 줄에 기물을 놓고 그 X에 몸을 세운다
        private PartBody NewBody(int index, float x)
        {
            Assert.IsTrue(layout.TryRestore(Piece(), new Vector2Int(2 + index, 2), 0));
            GameObject item = NewObject("Body");
            item.transform.position = new Vector3(x, 0f, 0f);
            PartBody body = item.AddComponent<PartBody>();
            typeof(PartBody).GetProperty(nameof(PartBody.Part)).SetValue(body, layout.Placed[index]);
            typeof(PartBody).GetProperty(nameof(PartBody.Stats)).SetValue(body, TestStats.Create());
            typeof(PartBody).GetProperty(nameof(PartBody.EffectBank)).SetValue(body, layout.EffectBank);
            SetField(body, "duelEventQueue", new DuelEventQueue());
            return body;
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
            SetField(data, "hp", (float)PART);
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
