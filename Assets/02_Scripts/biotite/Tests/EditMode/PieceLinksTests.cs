using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using WagonSystem;

namespace RunSystem.Tests
{
    // 조립 화면에 보여 줄 기물 연결 계산 검증
    public class PieceLinksTests
    {
        private readonly List<Object> created = new List<Object>();
        private WagonLayout layout;

        // 빈 3×3 차대를 만든다
        [SetUp]
        public void SetUp()
        {
            layout = new WagonLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), new EffectBank());
        }

        // 만든 기물을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 맞닿은 포탑만 받는 기물로 잡고 칸은 맞닿은 네 칸이다
        [Test]
        public void Find_AdjacentTurretTarget_ListsOnlyMatchingNeighbor()
        {
            PlacedPart giver = Place(EWagonPartKind.Support, 3, 3, Ability(ETrigger.DuelStart, ENeighborArea.Self, ENeighborArea.Adjacent, EWagonPartKind.Turret));
            PlacedPart turret = Place(EWagonPartKind.Turret, 4, 3);
            Place(EWagonPartKind.Armor, 2, 3);
            Place(EWagonPartKind.Turret, 4, 4);
            PieceLinks links = new PieceLinks(layout.Board, giver);
            CollectionAssert.AreEqual(new[] { turret }, links.Receivers);
            Assert.AreEqual(4, links.Cells.Count);
            CollectionAssert.AreEqual(new[] { giver }, new PieceLinks(layout.Board, turret).Givers);
        }

        // 마차 전체에 주는 효과는 칸 없이 받는 기물만 보인다
        [Test]
        public void Find_AllArea_HasNoCells()
        {
            PlacedPart giver = Place(EWagonPartKind.Support, 2, 2, Ability(ETrigger.DuelStart, ENeighborArea.Self, ENeighborArea.All, EWagonPartKind.Turret));
            PlacedPart turret = Place(EWagonPartKind.Turret, 4, 4);
            PieceLinks links = new PieceLinks(layout.Board, giver);
            Assert.AreEqual(0, links.Cells.Count);
            CollectionAssert.AreEqual(new[] { turret }, links.Receivers);
        }

        // 이웃의 공격에 반응하는 기물은 그 이웃을 주는 기물로 본다
        [Test]
        public void Find_AdjacentTrigger_ListsTriggeringNeighborAsGiver()
        {
            PlacedPart owner = Place(EWagonPartKind.Support, 3, 3, Ability(ETrigger.Fired, ENeighborArea.Adjacent, ENeighborArea.Self, EWagonPartKind.Turret));
            PlacedPart turret = Place(EWagonPartKind.Turret, 3, 4);
            CollectionAssert.AreEqual(new[] { turret }, new PieceLinks(layout.Board, owner).Givers);
        }

        // 아직 안 놓은 기물은 놓을 자리 기준으로 보고 옮기는 원래 자리는 무시한다
        [Test]
        public void Find_GhostWithIgnored_SkipsOriginalPart()
        {
            PlacedPart origin = Place(EWagonPartKind.Turret, 2, 2, Ability(ETrigger.DuelStart, ENeighborArea.Self, ENeighborArea.Adjacent, EWagonPartKind.Turret));
            PlacedPart other = Place(EWagonPartKind.Turret, 4, 3);
            PlacedPart ghost = new PlacedPart(origin.Data, new Vector2Int(3, 3), 0);
            CollectionAssert.AreEqual(new[] { other }, new PieceLinks(layout.Board, ghost, origin).Receivers);
        }

        // 툴팁의 범위는 맞닿은 칸은 넷, 앞쪽은 두 칸까지, 마차 전체는 없다
        [TestCase(ENeighborArea.Adjacent, 4)]
        [TestCase(ENeighborArea.Around, 8)]
        [TestCase(ENeighborArea.Front, 2)]
        [TestCase(ENeighborArea.Row, 4)]
        [TestCase(ENeighborArea.OnTop, 1)]
        [TestCase(ENeighborArea.All, 0)]
        public void Reach_EachArea_CountsCellsWithinLimit(ENeighborArea area, int expected)
        {
            PlacedPart giver = Place(EWagonPartKind.Support, 3, 3, Ability(ETrigger.DuelStart, ENeighborArea.Self, area, EWagonPartKind.Turret));
            Assert.AreEqual(expected, PieceLinks.Reach(new EffectAccount(giver)).Count);
        }

        // 앞쪽 범위는 기물이 바라보는 방향으로 두 칸이다
        [TestCase(0, 0, -1)]
        [TestCase(1, 1, 0)]
        [TestCase(2, 0, 1)]
        [TestCase(3, -1, 0)]
        public void Reach_Front_FollowsRotation(int rotation, int x, int y)
        {
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(x, y), new Vector2Int(x, y) * 2 }, ReachOf(ENeighborArea.Front, rotation));
        }

        // 같은 줄 범위는 90° 돌리면 세로줄이 된다
        [TestCase(0, 1, 0)]
        [TestCase(1, 0, 1)]
        [TestCase(2, 1, 0)]
        [TestCase(3, 0, 1)]
        public void Reach_Row_FollowsRotation(int rotation, int x, int y)
        {
            Vector2Int step = new Vector2Int(x, y);
            CollectionAssert.AreEquivalent(new[] { step * -2, step * -1, step, step * 2 }, ReachOf(ENeighborArea.Row, rotation));
        }

        // 그 범위에 효과를 주는 한 칸 기물을 돌려 닿는 칸을 구한다
        private List<Vector2Int> ReachOf(ENeighborArea area, int rotation)
        {
            PlacedPart giver = Place(EWagonPartKind.Support, 3, 3, Ability(ETrigger.DuelStart, ENeighborArea.Self, area, EWagonPartKind.Turret));
            return PieceLinks.Reach(new EffectAccount(new PlacedPart(giver.Data, giver.Position, rotation)));
        }

        // 우리 편 사건에 반응하는 능력을 만든다
        private static TriggerAbility Ability(ETrigger trigger, ENeighborArea triggerArea, ENeighborArea targetArea, EWagonPartKind kind)
        {
            TriggerAbility ability = new TriggerAbility(trigger, ETriggerSide.Ours, triggerArea, 1f, targetArea, null);
            SetField(ability, "targetKinds", new List<EWagonPartKind> { kind });
            return ability;
        }

        // 한 칸 기물을 만들어 놓는다
        private PlacedPart Place(EWagonPartKind kind, int x, int y, params TriggerAbility[] abilities)
        {
            WagonPartData data = ScriptableObject.CreateInstance<WagonPartData>();
            created.Add(data);
            SetField(data, "kind", kind);
            SetField(data, "abilities", new List<TriggerAbility>(abilities));
            Assert.IsTrue(layout.TryRestore(data, new Vector2Int(x, y), 0));
            return layout.Placed[layout.Placed.Count - 1];
        }

        // 비공개 필드를 채운다
        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }
    }
}
