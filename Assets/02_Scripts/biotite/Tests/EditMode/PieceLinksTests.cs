using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using CastleSystem;

namespace RunSystem.Tests
{
    // 조립 화면에 보여 줄 기물 연결 계산 검증
    public class PieceLinksTests
    {
        private readonly List<Object> created = new List<Object>();
        private CastleLayout layout;

        // 빈 3×3 차대를 만든다
        [SetUp]
        public void SetUp()
        {
            layout = new CastleLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), new EffectBank());
        }

        // 만든 기물을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 별 칸의 포탑만 받는 기물로 잡고 칸은 별 네 칸이다
        [Test]
        public void Find_StarTurretTarget_ListsOnlyMatchingNeighbor()
        {
            PlacedPart giver = Place(EPieceKind.Support, 3, 3, Ability(ETrigger.DuelStart, ENeighborArea.Self, ENeighborArea.Star, EPieceKind.Turret));
            PlacedPart turret = Place(EPieceKind.Turret, 4, 3);
            Place(EPieceKind.Armor, 2, 3);
            Place(EPieceKind.Turret, 4, 4);
            PieceLinks links = new PieceLinks(layout.Board, giver);
            CollectionAssert.AreEqual(new[] { turret }, links.Receivers);
            Assert.AreEqual(4, links.Cells.Count);
            CollectionAssert.AreEqual(new[] { giver }, new PieceLinks(layout.Board, turret).Givers);
        }

        // 성 전체에 주는 효과는 칸 없이 받는 기물만 보인다
        [Test]
        public void Find_AllArea_HasNoCells()
        {
            PlacedPart giver = Place(EPieceKind.Support, 2, 2, Ability(ETrigger.DuelStart, ENeighborArea.Self, ENeighborArea.All, EPieceKind.Turret));
            PlacedPart turret = Place(EPieceKind.Turret, 4, 4);
            PieceLinks links = new PieceLinks(layout.Board, giver);
            Assert.AreEqual(0, links.Cells.Count);
            CollectionAssert.AreEqual(new[] { turret }, links.Receivers);
        }

        // 이웃의 공격에 반응하는 기물은 그 이웃을 주는 기물로 본다
        [Test]
        public void Find_StarTrigger_ListsTriggeringNeighborAsGiver()
        {
            PlacedPart owner = Place(EPieceKind.Support, 3, 3, Ability(ETrigger.Fired, ENeighborArea.Star, ENeighborArea.Self, EPieceKind.Turret));
            PlacedPart turret = Place(EPieceKind.Turret, 3, 4);
            CollectionAssert.AreEqual(new[] { turret }, new PieceLinks(layout.Board, owner).Givers);
        }

        // 받을 막사의 병사에게 주는 능력은 별 칸 막사만 받고, 발동시킨 기물은 받지 않는다
        [Test]
        public void Find_BarracksUnitsTarget_ListsOnlyTargetBarracks()
        {
            TriggerAbility ability = UnitAbility(EUnitSource.Barracks, ENeighborArea.All, ENeighborArea.Star);
            PlacedPart giver = Place(EPieceKind.Support, 3, 3, ability);
            PlacedPart barracks = Place(EPieceKind.Barracks, 4, 3);
            PlacedPart far = Place(EPieceKind.Barracks, 4, 4);
            CollectionAssert.AreEqual(new[] { barracks }, new PieceLinks(layout.Board, giver).Receivers);
            CollectionAssert.IsEmpty(new PieceLinks(layout.Board, far).Givers);
        }

        // 사건을 일으킨 병사가 받는 능력은 그 병사를 내보낸 막사가 받는 기물이다
        [Test]
        public void Find_EventUnitTarget_ListsTriggeringBarracks()
        {
            TriggerAbility ability = UnitAbility(EUnitSource.Event, ENeighborArea.Star, ENeighborArea.Self);
            PlacedPart giver = Place(EPieceKind.Support, 3, 3, ability);
            PlacedPart barracks = Place(EPieceKind.Barracks, 4, 3);
            PieceLinks links = new PieceLinks(layout.Board, giver);
            CollectionAssert.AreEqual(new[] { barracks }, links.Receivers);
            CollectionAssert.IsEmpty(links.Givers);
        }

        // 부대 전체가 받는 능력은 받는 기물이 없고, 별 칸에서 발동시키는 기물은 돕는 기물이다
        [Test]
        public void Find_WholeArmyTarget_ListsTriggeringNeighborAsGiver()
        {
            TriggerAbility ability = UnitAbility(EUnitSource.Ours, ENeighborArea.Star, ENeighborArea.Self);
            PlacedPart giver = Place(EPieceKind.Support, 3, 3, ability);
            PlacedPart barracks = Place(EPieceKind.Barracks, 4, 3);
            PieceLinks links = new PieceLinks(layout.Board, giver);
            CollectionAssert.IsEmpty(links.Receivers);
            CollectionAssert.AreEqual(new[] { barracks }, links.Givers);
        }

        // 아직 안 놓은 기물은 놓을 자리 기준으로 보고 옮기는 원래 자리는 무시한다
        [Test]
        public void Find_GhostWithIgnored_SkipsOriginalPart()
        {
            PlacedPart origin = Place(EPieceKind.Turret, 2, 2, Ability(ETrigger.DuelStart, ENeighborArea.Self, ENeighborArea.Star, EPieceKind.Turret));
            PlacedPart other = Place(EPieceKind.Turret, 4, 3);
            PlacedPart ghost = new PlacedPart(origin.Data, new Vector2Int(3, 3), 0);
            CollectionAssert.AreEqual(new[] { other }, new PieceLinks(layout.Board, ghost, origin).Receivers);
        }

        // 알맞은 기물이 놓인 별만 켜지고 다른 종류가 놓인 별은 꺼져 있다
        [Test]
        public void LitStars_StarTurretTarget_LightsOnlyTurretCell()
        {
            PlacedPart giver = Place(EPieceKind.Support, 3, 3, Ability(ETrigger.DuelStart, ENeighborArea.Self, ENeighborArea.Star, EPieceKind.Turret));
            PlacedPart turret = Place(EPieceKind.Turret, 4, 3);
            Place(EPieceKind.Armor, 2, 3);
            PieceLinks links = new PieceLinks(layout.Board, giver);
            Assert.AreEqual(4, links.Stars.Count);
            CollectionAssert.AreEqual(new[] { turret.Position }, links.LitStars);
        }

        // 땅 끝에 놓아도 땅이 없는 칸의 별까지 모두 나오고 칠할 칸은 땅만 나온다
        [Test]
        public void Stars_AtDeckEdge_ListsStarsOffDeck()
        {
            PlacedPart giver = Place(EPieceKind.Support, 2, 2, Ability(ETrigger.DuelStart, ENeighborArea.Self, ENeighborArea.Star, EPieceKind.Turret));
            PieceLinks links = new PieceLinks(layout.Board, giver);
            Assert.AreEqual(giver.Stars.Count, links.Stars.Count);
            Assert.AreEqual(2, links.Cells.Count);
            Assert.IsEmpty(links.LitStars);
        }

        // 성 전체에 주는 효과를 받을 뿐인 기물은 별 칸에 있어도 별을 켜지 않는다
        [Test]
        public void LitStars_OnlyAllAreaMatches_StaysEmpty()
        {
            PlacedPart giver = Place(EPieceKind.Support, 3, 3,
                Ability(ETrigger.DuelStart, ENeighborArea.Self, ENeighborArea.All, EPieceKind.Armor),
                Ability(ETrigger.DuelStart, ENeighborArea.Self, ENeighborArea.Star, EPieceKind.Turret));
            PlacedPart armor = Place(EPieceKind.Armor, 4, 3);
            PieceLinks links = new PieceLinks(layout.Board, giver);
            CollectionAssert.AreEqual(new[] { armor }, links.Receivers);
            Assert.IsEmpty(links.LitStars);
        }

        // 별 두 개를 덮은 큰 기물은 별을 하나만 켠다
        [Test]
        public void LitStars_PieceOnTwoStars_LightsOne()
        {
            PlacedPart giver = Place(EPieceKind.Support, 3, 3, Ability(ETrigger.DuelStart, ENeighborArea.Self, ENeighborArea.Star, EPieceKind.Turret));
            SetField(giver.Data, "stars", new List<Vector2Int> { Vector2Int.right, new Vector2Int(1, 1) });
            PieceData tall = ScriptableObject.CreateInstance<PieceData>();
            created.Add(tall);
            SetField(tall, "kind", EPieceKind.Turret);
            SetField(tall, "shape", new List<Vector2Int> { Vector2Int.zero, Vector2Int.up });
            Assert.IsTrue(layout.TryRestore(tall, new Vector2Int(4, 3), 0));
            Assert.AreEqual(1, new PieceLinks(layout.Board, giver).LitStars.Count);
        }

        // 우리 편 사건에 반응하는 능력을 만든다
        private static TriggerAbility Ability(ETrigger trigger, ENeighborArea triggerArea, ENeighborArea targetArea, EPieceKind kind)
        {
            TriggerAbility ability = new TriggerAbility(trigger, ETriggerSide.Ours, triggerArea, 1f, targetArea, null);
            SetField(ability, "targetKinds", new List<EPieceKind> { kind });
            return ability;
        }

        // 막사의 병사가 받는 능력을 만든다
        private static TriggerAbility UnitAbility(EUnitSource from, ENeighborArea triggerArea, ENeighborArea targetArea)
        {
            TriggerAbility ability = Ability(ETrigger.Fired, triggerArea, targetArea, EPieceKind.Barracks);
            object unitPick = new UnitPick();
            SetField(unitPick, "from", from);
            SetField(ability, "isUnitTargeted", true);
            SetField(ability, "unitPick", unitPick);
            return ability;
        }

        // 한 칸 기물을 만들어 놓는다
        private PlacedPart Place(EPieceKind kind, int x, int y, params TriggerAbility[] abilities)
        {
            PieceData data = ScriptableObject.CreateInstance<PieceData>();
            created.Add(data);
            SetField(data, "kind", kind);
            SetField(data, "abilities", new List<TriggerAbility>(abilities));
            if (PieceStarsTests.UsesStar(data)) SetField(data, "stars", PieceStarsTests.Cross());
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
