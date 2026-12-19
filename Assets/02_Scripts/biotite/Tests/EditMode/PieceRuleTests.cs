using System;
using System.Collections.Generic;
using System.Reflection;
using Items;
using NUnit.Framework;
using Stats;
using UnityEngine;
using WagonSystem;
using Object = UnityEngine.Object;

namespace RunSystem.Tests
{
    // 행동력·보호막·가시·합체·변신 규칙 검증
    public class PieceRuleTests
    {
        private readonly List<Object> created = new List<Object>();
        private WagonLayout layout;

        // 빈 3×3 차대를 만든다
        [SetUp]
        public void SetUp()
        {
            layout = new WagonLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3));
        }

        // 만든 것을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 행동력이 모자라면 쓰지 않고 그대로 둔다
        [Test]
        public void TrySpend_NotEnoughEnergy_KeepsCurrent()
        {
            EnergyPool energy = new EnergyPool();
            energy.Refill(10d);
            Assert.IsTrue(energy.TrySpend(8d));
            Assert.IsFalse(energy.TrySpend(3d));
            Assert.AreEqual(2d, energy.Current);
        }

        // 행동력은 최대를 넘게 차지 않는다
        [Test]
        public void Gain_OverMax_StopsAtMax()
        {
            EnergyPool energy = new EnergyPool();
            energy.Refill(10d);
            energy.TrySpend(1d);
            energy.Gain(5d);
            Assert.AreEqual(10d, energy.Current);
        }

        // 보호막이 체력보다 먼저 깎인다
        [Test]
        public void Absorb_WithShield_SpendsShieldFirst()
        {
            RunnerPart body = Body(20d);
            body.AddShield(5d);
            body.Absorb(8d);
            Assert.AreEqual(0d, body.Shield);
            Assert.AreEqual(17d, body.Hp);
        }

        // 대가로 잃는 체력은 보호막을 거치지 않는다
        [Test]
        public void Absorb_Piercing_IgnoresShield()
        {
            RunnerPart body = Body(20d);
            body.AddShield(5d);
            body.Absorb(8d, true);
            Assert.AreEqual(5d, body.Shield);
            Assert.AreEqual(12d, body.Hp);
        }

        // 보호막이 남아 있는 동안만 보호막 상태가 걸린다
        [Test]
        public void Shield_GainedAndSpent_TogglesStatus()
        {
            RunnerPart body = Body(20d);
            body.AddShield(5d);
            body.Absorb(3d);
            Assert.IsTrue(body.Status.Has(EStatus.Shield));
            body.Absorb(2d);
            Assert.IsFalse(body.Status.Has(EStatus.Shield));
        }

        // 무적이면 피해를 막고 시간이 다 되면 다시 맞는다
        [Test]
        public void Invincible_UntilExpired_BlocksDamage()
        {
            RunnerPart body = Body(20d);
            body.MakeInvincible(2f);
            body.Absorb(8d);
            Assert.AreEqual(20d, body.Hp);
            body.Status.Tick(2.1f);
            body.Absorb(8d);
            Assert.AreEqual(12d, body.Hp);
        }

        // 고치면 보호막과 무적이 함께 사라진다
        [Test]
        public void Repair_WithShieldAndInvincible_ClearsBoth()
        {
            RunnerPart body = Body(20d);
            body.AddShield(5d);
            body.MakeInvincible(2f);
            body.Repair(20d);
            Assert.AreEqual(0d, body.Shield);
            Assert.IsFalse(body.Status.Has(EStatus.Shield));
            Assert.IsFalse(body.IsInvincible);
        }

        // 기물의 가시 스탯은 적힌 값 그대로 걸린다
        [Test]
        public void RefreshRules_ThornsStat_AppliesWrittenValue()
        {
            WagonPartData piece = Piece();
            SetField(piece, "stats", new List<EquipmentStat> { new EquipmentStat(EStatType.Thorns, EStatModType.Flat, 4d) });
            PlacedPart part = Place(piece, 2, 2);
            layout.RefreshRules();
            Assert.AreEqual(4d, part.Thorns, 0.0001d);
        }

        // 맞닿은 두 재료는 하나로 합쳐진다
        [Test]
        public void Evolve_AdjacentMaterials_FuseIntoResult()
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            WagonPartData result = Piece();
            Place(first, 2, 2);
            Place(second, 3, 2);
            layout.Evolve(new[] { Recipe(result, first, second) }, null);
            Assert.AreEqual(1, layout.Placed.Count);
            Assert.AreEqual(result, layout.Placed[0].Data);
        }

        // 맞닿은 범위가 넓어진 기물도 대각선 재료와는 합체하지 않는다
        [Test]
        public void Evolve_WideReachDiagonal_DoesNotFuse()
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            TraitRule wide = new TraitRule();
            SetField(wide, "trait", ETrait.WideReach);
            SetField(first, "rules", new System.Collections.Generic.List<PieceRule> { wide });
            Place(first, 2, 2);
            Place(second, 3, 3);
            layout.RefreshRules();
            Assert.IsTrue(layout.Placed[0].Traits.Has(ETrait.WideReach));
            layout.Evolve(new[] { Recipe(Piece(), first, second) }, null);
            Assert.AreEqual(2, layout.Placed.Count);
        }

        // 재료 셋이 한 줄로 이어져 있으면 양끝이 떨어져 있어도 합쳐진다
        [Test]
        public void Evolve_ThreeMaterialsInChain_FuseIntoResult()
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            WagonPartData third = Piece();
            WagonPartData result = Piece();
            Place(first, 2, 2);
            Place(second, 3, 2);
            Place(third, 4, 2);
            layout.Evolve(new[] { Recipe(result, first, third, second) }, null);
            Assert.AreEqual(1, layout.Placed.Count);
            Assert.AreEqual(result, layout.Placed[0].Data);
        }

        // 합체로 생긴 기물은 그 판에 다시 합쳐지지 않고 다음 판에 합쳐진다
        [Test]
        public void Evolve_ChainRecipe_OneStepPerRound()
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            WagonPartData middle = Piece();
            WagonPartData extra = Piece();
            WagonPartData final = Piece();
            Place(first, 3, 2);
            Place(second, 2, 2);
            Place(extra, 4, 2);
            FusionRecipe[] recipes = { Recipe(middle, first, second), Recipe(final, middle, extra) };
            layout.Evolve(recipes, null);
            Assert.AreEqual(2, layout.Placed.Count);
            layout.Evolve(recipes, null);
            Assert.AreEqual(1, layout.Placed.Count);
            Assert.AreEqual(final, layout.Placed[0].Data);
        }

        // 같은 기물은 재료 칸이 둘일 때만 서로 짝이다
        [Test]
        public void Matches_SamePiece_NeedsTwoSlots()
        {
            WagonPartData piece = Piece();
            WagonPartData other = Piece();
            Assert.IsFalse(Recipe(Piece(), piece, other).Matches(piece, piece));
            Assert.IsTrue(Recipe(Piece(), piece, piece, other).Matches(piece, piece));
            Assert.IsTrue(Recipe(Piece(), piece, other).Matches(other, piece));
        }

        // 떨어져 있거나 잠근 재료는 합쳐지지 않는다
        [TestCase(4, false)]
        [TestCase(3, true)]
        public void Evolve_FarOrLocked_DoesNotFuse(int x, bool locked)
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            PlacedPart part = Place(first, 2, 2);
            Place(second, x, 2);
            if (locked) layout.ToggleLock(part);
            layout.Evolve(new[] { Recipe(Piece(), first, second) }, null);
            Assert.AreEqual(2, layout.Placed.Count);
        }

        // 맞닿은 재료는 합체될 묶음으로 찾되 놓인 기물은 그대로 둔다
        [Test]
        public void GetFusionGroups_AdjacentMaterials_ReturnsGroupWithoutChanging()
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            PlacedPart a = Place(first, 2, 2);
            PlacedPart b = Place(second, 3, 2);
            List<List<PlacedPart>> groups = layout.GetFusionGroups(new[] { Recipe(Piece(), first, second) });
            Assert.AreEqual(1, groups.Count);
            CollectionAssert.AreEquivalent(new[] { a, b }, groups[0]);
            Assert.AreEqual(2, layout.Placed.Count);
        }

        // 떨어져 있거나 잠근 재료는 합체될 묶음이 아니다
        [TestCase(4, false)]
        [TestCase(3, true)]
        public void GetFusionGroups_FarOrLocked_ReturnsNone(int x, bool locked)
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            PlacedPart part = Place(first, 2, 2);
            Place(second, x, 2);
            if (locked) layout.ToggleLock(part);
            Assert.AreEqual(0, layout.GetFusionGroups(new[] { Recipe(Piece(), first, second) }).Count);
        }

        // 정해진 판을 채우면 변하고 그전에는 그대로다
        [Test]
        public void Evolve_TransformRule_ChangesAfterRounds()
        {
            WagonPartData result = Piece();
            TransformRule rule = new TransformRule();
            SetField(rule, "result", result);
            WagonPartData piece = Piece();
            SetField(piece, "rules", new List<PieceRule> { rule });
            Place(piece, 2, 2);
            for (int round = 1; round <= 3; round++)
            {
                Assert.AreEqual(piece, layout.Placed[0].Data);
                layout.Grow();
                layout.Evolve(Array.Empty<FusionRecipe>(), null);
            }
            Assert.AreEqual(result, layout.Placed[0].Data);
        }

        // 재료로 합체 하나를 만든다
        private static FusionRecipe Recipe(WagonPartData result, params WagonPartData[] materials)
        {
            return new FusionRecipe(materials, result);
        }

        // 체력을 가득 채운 기물 몸을 만든다
        private RunnerPart Body(double hp)
        {
            GameObject item = new GameObject("Body");
            created.Add(item);
            RunnerPart body = item.AddComponent<RunnerPart>();
            typeof(RunnerPart).GetProperty(nameof(RunnerPart.Part)).SetValue(body, new PlacedPart(Piece(), Vector2Int.zero, 0));
            typeof(RunnerPart).GetProperty(nameof(RunnerPart.Stats)).SetValue(body, TestStats.Create());
            body.Repair(hp);
            return body;
        }

        // 한 칸 기물을 만든다
        private WagonPartData Piece()
        {
            WagonPartData data = ScriptableObject.CreateInstance<WagonPartData>();
            created.Add(data);
            SetField(data, "kind", EWagonPartKind.Armor);
            return data;
        }

        // 기물을 그 칸에 놓는다
        private PlacedPart Place(WagonPartData data, int x, int y)
        {
            Assert.IsTrue(layout.TryRestore(data, new Vector2Int(x, y), 0));
            return layout.Placed[layout.Placed.Count - 1];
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
