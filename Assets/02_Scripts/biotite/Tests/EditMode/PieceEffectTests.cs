using System;
using System.Collections.Generic;
using System.Reflection;
using Combat;
using NUnit.Framework;
using Stats;
using UnityEngine;
using CastleSystem;
using Object = UnityEngine.Object;

namespace RunSystem.Tests
{
    // 공격 보너스·막사가 받은 강화·합체 규칙 검증
    public class PieceEffectTests
    {
        private readonly List<Object> created = new List<Object>();
        private CastleLayout layout;

        // 빈 3×3 차대를 만든다
        [SetUp]
        public void SetUp()
        {
            layout = new CastleLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), new EffectBank());
        }

        // 만든 것을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 강화는 받는 쪽에 따라 건물 몫과 행동 몫(포탑·막사의 병사)으로 나뉜다
        [TestCase(true, EStatReceiver.Piece, EStatType.MaxHp, 0, 1)]
        [TestCase(true, EStatReceiver.Unit, EStatType.MaxHp, 0, 1)]
        [TestCase(true, EStatReceiver.Both, EStatType.MaxHp, 0, 1)]
        [TestCase(true, EStatReceiver.Piece, EStatType.Evasion, 1, 0)]
        [TestCase(true, EStatReceiver.Unit, EStatType.Evasion, 0, 1)]
        [TestCase(true, EStatReceiver.Both, EStatType.Evasion, 1, 1)]
        [TestCase(false, EStatReceiver.Piece, EStatType.Attack, 0, 1)]
        [TestCase(false, EStatReceiver.Unit, EStatType.Attack, 0, 0)]
        [TestCase(false, EStatReceiver.Both, EStatType.Evasion, 1, 0)]
        public void StatBoost_Receiver_SplitsBetweenPieceAndAction(bool isBarracks, EStatReceiver receiver, EStatType type, int toPiece, int toAction)
        {
            PieceData piece = isBarracks ? ScriptableObject.CreateInstance<BarracksPieceData>() : ScriptableObject.CreateInstance<TurretPieceData>();
            created.Add(piece);
            EffectAccount account = new EffectAccount(new PlacedPart(piece, Vector2Int.zero, 0));
            account.StatBoosts.AddDuelBoost(new StatModifier(type, EStatModType.Flat, 1d), 0f, receiver: receiver);
            Assert.AreEqual(toPiece, account.Get(type));
            Assert.AreEqual(toAction, account.ActionStats.Count);
        }

        // 적이 조건에 맞을 때만, 그 스탯에만 보너스를 더한다
        [TestCase(EAttackCondition.HasStatus, EStatus.Burn, 1, EStatus.Burn, 0.3d)]
        [TestCase(EAttackCondition.HasStatus, EStatus.Burn, 1, EStatus.Slow, 0d)]
        [TestCase(EAttackCondition.StatusKinds, EStatus.Burn, 1, EStatus.Slow, 0.3d)]
        [TestCase(EAttackCondition.StatusKinds, EStatus.Burn, 2, EStatus.Slow, 0d)]
        [TestCase(EAttackCondition.Unhurt, EStatus.Burn, 1, EStatus.Slow, 0d)]
        [TestCase(EAttackCondition.Healthier, EStatus.Burn, 1, EStatus.Slow, 0d)]
        public void AttackBonus_ModifyShot_OnlyWhenTargetMatches(EAttackCondition kind, EStatus wanted, int count, EStatus given, double expected)
        {
            AttackBonus effect = new AttackBonus();
            SetField(effect, "condition", kind);
            SetField(effect, "status", wanted);
            SetField(effect, "count", count);
            SetField(effect, "stat", new StatModifier(EStatType.Damage, EStatModType.PercentAdd, 0.3d));
            PieceData piece = Piece();
            Place(piece, 2, 2);
            layout.EffectBank.Of(layout.Placed[0]).AddAttackBonus(effect, 1d);
            Unit target = NewUnit(10d);
            target.SetHpRatio(0.5f);   // 다친 적이라 체력 조건에는 맞지 않는다
            target.Status.TryAdd(given, 1d, null);
            AttackDraft draft = NewDraft(1, target);
            layout.EffectBank.Of(layout.Placed[0]).ModifyAttack(draft);
            Assert.AreEqual(1d + expected, draft.Get(EStatType.Damage, 1d), 0.0001d);
            Assert.AreEqual(1d, draft.Get(EStatType.CritChance, 1d));
        }

        // 때리는 쪽의 상태가 조건에 맞을 때만, 쌓이는 조건은 최대까지만 붙는다
        [TestCase(EAttackCondition.FullHp, 1, 0f, 1.5d)]
        [TestCase(EAttackCondition.FirstAttacks, 5, 0f, 1d)]
        [TestCase(EAttackCondition.FirstAttacks, 6, 0f, 1.5d)]
        [TestCase(EAttackCondition.EveryNth, 3, 0f, 1.5d)]
        [TestCase(EAttackCondition.EveryNth, 4, 0f, 1d)]
        [TestCase(EAttackCondition.Rested, 3, 0f, 1.5d)]
        [TestCase(EAttackCondition.Rested, 5, 0f, 1d)]
        [TestCase(EAttackCondition.Streak, 1, 0f, 3d)]
        [TestCase(EAttackCondition.Streak, 1, 1f, 2d)]
        public void AttackBonus_ModifyShot_FollowsAttackerState(EAttackCondition condition, int count, float max, double expected)
        {
            AttackDraft draft = NewDraft(6);
            draft.Idle = 4f;
            draft.Streak = 4;
            Bonus(condition, count, max, EStatModType.PercentAdd, 0.5d).ModifyAttack(draft, 1d);
            Assert.AreEqual(expected, draft.Get(EStatType.Damage, 1d), 0.0001d);
        }

        // 거대 병사 보너스는 체력이 아니라 병사 타입을 본다
        [TestCase(EUnitType.Giant, 10d, 1.5d)]
        [TestCase(EUnitType.Tank, 5000d, 1d)]
        public void AttackBonus_Giant_ChecksUnitTypeNotHp(EUnitType type, double maxHp, double expected)
        {
            UnitData data = ScriptableObject.CreateInstance<UnitData>();
            created.Add(data);
            SetField(data, "type", type);
            Unit unit = NewUnit(maxHp);
            typeof(Unit).GetProperty(nameof(Unit.Data)).SetValue(unit, data);
            AttackDraft draft = new AttackDraft();
            draft.Reset(unit, 10d, 10d, 1);
            Bonus(EAttackCondition.Giant, 1, 0f, EStatModType.PercentAdd, 0.5d).ModifyAttack(draft, 1d);
            Assert.AreEqual(expected, draft.Get(EStatType.Damage, 1d), 0.0001d);
        }

        // N번째마다 보너스가 둘이면 각자 세고, 배율은 더한 뒤에 곱한다
        [TestCase(3, 5.4d)]
        [TestCase(2, 1.5d)]
        public void Shot_Get_MultipliesAfterAdding(int number, double expected)
        {
            AttackDraft draft = NewDraft(number);
            Bonus(EAttackCondition.EveryNth, 3, 0f, EStatModType.PercentMult, 1d).ModifyAttack(draft, 1d);
            Bonus(EAttackCondition.EveryNth, 3, 0f, EStatModType.PercentMult, 0.8d).ModifyAttack(draft, 1d);
            Bonus(EAttackCondition.FirstAttacks, 3, 0f, EStatModType.PercentAdd, 0.5d).ModifyAttack(draft, 1d);
            Assert.AreEqual(expected, draft.Get(EStatType.Damage, 1d), 0.0001d);
        }

        // 새 공격을 적으면 앞 공격에서 고친 것이 남지 않는다
        [Test]
        public void Shot_Begin_ClearsPreviousChanges()
        {
            AttackDraft draft = NewDraft(1);
            Bonus(EAttackCondition.FirstAttacks, 3, 0f, EStatModType.PercentAdd, 0.5d).ModifyAttack(draft, 1d);
            Assert.AreEqual(1.5d, draft.Get(EStatType.Damage, 1d), 0.0001d);
            draft.Reset(null, 1d, 1d, 2);
            Assert.AreEqual(1d, draft.Get(EStatType.Damage, 1d));
        }

        // 체력 10/10인 쪽이 때리는 공격을 적는다
        private static AttackDraft NewDraft(int number, ITargetable target = null)
        {
            AttackDraft draft = new AttackDraft();
            draft.Reset(target, 10d, 10d, number);
            return draft;
        }

        // 피해를 올리는 공격 보너스 효과를 만든다
        private static AttackBonus Bonus(EAttackCondition condition, int count, float max, EStatModType modType, double value)
        {
            AttackBonus effect = new AttackBonus();
            SetField(effect, "condition", condition);
            SetField(effect, "count", count);
            SetField(effect, "max", max);
            SetField(effect, "stat", new StatModifier(EStatType.Damage, modType, value));
            return effect;
        }

        // 맞닿은 두 재료는 하나로 합쳐진다
        [Test]
        public void Evolve_AdjacentMaterials_FuseIntoResult()
        {
            PieceData first = Piece();
            PieceData second = Piece();
            PieceData result = Piece();
            Place(first, 2, 2);
            Place(second, 3, 2);
            layout.Evolve(new[] { Recipe(result, first, second) });
            Assert.AreEqual(1, layout.Placed.Count);
            Assert.AreEqual(result, layout.Placed[0].Data);
        }

        // 재료 셋이 한 줄로 이어져 있으면 양끝이 떨어져 있어도 합쳐진다
        [Test]
        public void Evolve_ThreeMaterialsInChain_FuseIntoResult()
        {
            PieceData first = Piece();
            PieceData second = Piece();
            PieceData third = Piece();
            PieceData result = Piece();
            Place(first, 2, 2);
            Place(second, 3, 2);
            Place(third, 4, 2);
            layout.Evolve(new[] { Recipe(result, first, third, second) });
            Assert.AreEqual(1, layout.Placed.Count);
            Assert.AreEqual(result, layout.Placed[0].Data);
        }

        // 합체로 생긴 기물은 그 판에 다시 합쳐지지 않고 다음 판에 합쳐진다
        [Test]
        public void Evolve_ChainRecipe_OneStepPerRound()
        {
            PieceData first = Piece();
            PieceData second = Piece();
            PieceData middle = Piece();
            PieceData extra = Piece();
            PieceData final = Piece();
            Place(first, 3, 2);
            Place(second, 2, 2);
            Place(extra, 4, 2);
            FusionRecipe[] recipes = { Recipe(middle, first, second), Recipe(final, middle, extra) };
            layout.Evolve(recipes);
            Assert.AreEqual(2, layout.Placed.Count);
            layout.Evolve(recipes);
            Assert.AreEqual(1, layout.Placed.Count);
            Assert.AreEqual(final, layout.Placed[0].Data);
        }

        // 같은 기물은 재료 칸이 둘일 때만 서로 짝이다
        [Test]
        public void Matches_SamePiece_NeedsTwoSlots()
        {
            PieceData piece = Piece();
            PieceData other = Piece();
            Assert.IsFalse(Recipe(Piece(), piece, other).Matches(piece, piece));
            Assert.IsTrue(Recipe(Piece(), piece, piece, other).Matches(piece, piece));
            Assert.IsTrue(Recipe(Piece(), piece, other).Matches(other, piece));
        }

        // 떨어져 있는 재료는 합쳐지지 않는다
        [Test]
        public void Evolve_Far_DoesNotFuse()
        {
            PieceData first = Piece();
            PieceData second = Piece();
            Place(first, 2, 2);
            Place(second, 4, 2);
            layout.Evolve(new[] { Recipe(Piece(), first, second) });
            Assert.AreEqual(2, layout.Placed.Count);
        }

        // 맞닿은 재료는 합체될 묶음으로 찾되 놓인 기물은 그대로 둔다
        [Test]
        public void GetFusionGroups_AdjacentMaterials_ReturnsGroupWithoutChanging()
        {
            PieceData first = Piece();
            PieceData second = Piece();
            PlacedPart a = Place(first, 2, 2);
            PlacedPart b = Place(second, 3, 2);
            List<List<PlacedPart>> groups = layout.Fusion.GetGroups(new[] { Recipe(Piece(), first, second) });
            Assert.AreEqual(1, groups.Count);
            CollectionAssert.AreEquivalent(new[] { a, b }, groups[0]);
            Assert.AreEqual(2, layout.Placed.Count);
        }

        // 떨어져 있는 재료는 합체될 묶음이 아니다
        [Test]
        public void GetFusionGroups_Far_ReturnsNone()
        {
            PieceData first = Piece();
            PieceData second = Piece();
            Place(first, 2, 2);
            Place(second, 4, 2);
            Assert.AreEqual(0, layout.Fusion.GetGroups(new[] { Recipe(Piece(), first, second) }).Count);
        }

        // 재료로 합체 하나를 만든다
        private static FusionRecipe Recipe(PieceData result, params PieceData[] materials)
        {
            return new FusionRecipe(materials, result);
        }

        // 최대 체력이 그 값인 병사를 만든다
        private Unit NewUnit(double maxHp)
        {
            GameObject item = new GameObject("Unit");
            created.Add(item);
            Unit unit = item.AddComponent<Unit>();
            StatContainer stats = TestStats.Create();
            stats.AddModifier(new StatModifier(EStatType.MaxHp, EStatModType.Flat, maxHp - stats.GetValue(EStatType.MaxHp)), this);
            typeof(Entity).GetProperty(nameof(Entity.Stats)).SetValue(unit, stats);
            return unit;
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

        // 기물을 그 칸에 놓는다
        private PlacedPart Place(PieceData data, int x, int y)
        {
            Assert.IsTrue(layout.TryRestore(data, new Vector2Int(x, y), 0));
            return layout.Placed[layout.Placed.Count - 1];
        }

        // 쉰 초만큼 피해가 쌓이고, 쉰 적이 없는 첫 공격에는 붙지 않는다
        [TestCase(3.9f, 1.45d)]
        [TestCase(0.5f, 1d)]
        [TestCase(float.PositiveInfinity, 1d)]
        public void IdleBonus_ModifyAttack_CountsWholeSeconds(float idle, double expected)
        {
            AttackDraft draft = NewDraft(1);
            draft.Idle = idle;
            Bonus(EAttackCondition.Idle, 1, 0f, EStatModType.PercentAdd, 0.15d).ModifyAttack(draft, 1d);
            Assert.AreEqual(expected, draft.Get(EStatType.Damage, 1d), 0.0001d);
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
