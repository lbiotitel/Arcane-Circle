using Items;
using System.Collections.Generic;
using System.Linq;
using Currencies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace RunSystem.Tests
{
    // 하트·트로피 성적과 매 판 상점 규칙
    public class RunRecordTests
    {
        // 하트를 다 잃으면 끝나고 우승은 아니다
        [Test]
        public void Lose_AllHearts_EndsWithoutClear()
        {
            RunRecord record = new RunRecord();
            for (int i = 1; i < RunRecord.MAX_HEARTS; i++) record.Lose();
            Assert.IsFalse(record.IsOver);
            record.Lose();
            Assert.IsTrue(record.IsOver);
            Assert.IsFalse(record.IsCleared);
        }

        // 트로피를 다 모으면 우승으로 끝난다
        [Test]
        public void Win_GoalTrophies_Clears()
        {
            RunRecord record = new RunRecord();
            for (int i = 1; i < RunRecord.GOAL_TROPHIES; i++) record.Win();
            Assert.IsFalse(record.IsOver);
            record.Win();
            Assert.IsTrue(record.IsOver);
            Assert.IsTrue(record.IsCleared);
        }

        // 시작 기물은 그 종족이 정한 셋이고 첫째만 타워다, 타워는 상점에 없고 나머지 둘은 꼭 있다
        [Test]
        public void Deck_GivesStartersAndHidesTowers()
        {
            List<WagonPartData> pieces = new List<WagonPartData>();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData")) pieces.Add(AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid)));
            FactionData orc = AssetDatabase.LoadAssetAtPath<FactionData>("Assets/05_ScriptableObjects/Factions/Faction_Orc.asset");
            RunDeck deck = new RunDeck(pieces, ScriptableObject.CreateInstance<RunMapData>());
            CollectionAssert.AreEqual(new[] { "orccastle", "goblincamp", "meat_oven" }, deck.Begin(orc).Select(piece => piece.Id));
            Assert.LessOrEqual(deck.Pieces.Count, 100);
            Assert.IsFalse(deck.Pieces.Any(piece => piece.IsShopExcluded));
            Assert.IsFalse(deck.Pieces.Any(piece => piece.IsTower));
            foreach (string guid in AssetDatabase.FindAssets("t:FactionData"))
            {
                FactionData faction = AssetDatabase.LoadAssetAtPath<FactionData>(AssetDatabase.GUIDToAssetPath(guid));
                deck.Begin(faction);
                Assert.AreEqual(3, faction.Starters.Count, faction.name);
                Assert.IsTrue(faction.Starters[0].IsTower, faction.name);
                Assert.IsTrue(faction.Starters.Skip(1).All(deck.Pieces.Contains), faction.name);
            }
        }

        // 첫 판에는 유니크·레전드가 나오지 않고, 늦은 판에는 네 등급이 모두 나온다
        [Test]
        public void Draw_FollowsGradeChanceOfRound()
        {
            List<WagonPartData> pieces = new List<WagonPartData>();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData")) pieces.Add(AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid)));
            RunDeck deck = new RunDeck(pieces, ScriptableObject.CreateInstance<RunMapData>());
            deck.Begin(AssetDatabase.LoadAssetAtPath<FactionData>("Assets/05_ScriptableObjects/Factions/Faction_Orc.asset"));
            HashSet<EItemGrade> late = new HashSet<EItemGrade>();
            for (int i = 0; i < 500; i++)
            {
                Assert.LessOrEqual(deck.Draw(1).Grade, EItemGrade.Rare);
                late.Add(deck.Draw(12).Grade);
            }
            Assert.AreEqual(4, late.Count);
        }

        // ㄱ자 기물은 뒤집은 모양과 같은 회전을 찾고, 두 번 뒤집으면 처음으로 돌아온다
        [Test]
        public void GetMirroredRotation_CornerShape_FlipsBack()
        {
            WagonPartData corner = AssetDatabase.LoadAssetAtPath<WagonPartData>("Assets/05_ScriptableObjects/Pieces/Part_CornerWall.asset");
            for (int i = 0; i < 4; i++)
            {
                Assert.AreNotEqual(i, corner.GetMirroredRotation(i));
                Assert.AreEqual(i, corner.GetMirroredRotation(corner.GetMirroredRotation(i)));
            }
        }

        // 한 칸 기물은 뒤집으면 왼쪽과 오른쪽 방향만 맞바뀐다
        [TestCase(0, 0)]
        [TestCase(1, 3)]
        [TestCase(2, 2)]
        [TestCase(3, 1)]
        public void GetMirroredRotation_SingleCell_SwapsLeftAndRight(int rotation, int expected)
        {
            WagonPartData scope = AssetDatabase.LoadAssetAtPath<WagonPartData>("Assets/05_ScriptableObjects/Pieces/Part_Scope.asset");
            Assert.AreEqual(expected, scope.GetMirroredRotation(rotation));
        }

        // 판자 없이 두 판이 지나면 다음 판 첫 진열에는 판자가 꼭 있다
        [Test]
        public void Roll_NoPlankForTwoRounds_OffersPlank()
        {
            for (int run = 0; run < 50; run++)
            {
                RunShop shop = CreateShop(new CurrencyContainer());
                int last = 0;
                for (int round = 1; round <= 14; round++)
                {
                    shop.Roll(round);
                    if (HasPlank(shop)) last = round;
                    Assert.LessOrEqual(round - last, RunShop.PLANK_GAP);
                }
            }
        }

        // 다시 뽑기에는 판자를 보장하지 않는다
        [Test]
        public void TryReroll_DoesNotGuaranteePlank()
        {
            CurrencyContainer wallet = new CurrencyContainer();
            wallet.Add(ECurrencyType.Gold, RunShop.REROLL_COST * 100);
            RunShop shop = CreateShop(wallet);
            shop.Roll(RunShop.PLANK_GAP + 1);
            Assert.IsTrue(HasPlank(shop));
            int missing = 0;
            for (int i = 0; i < 100; i++)
            {
                Assert.IsTrue(shop.TryReroll());
                if (!HasPlank(shop)) missing++;
            }
            Assert.Greater(missing, 0);
        }

        // 모든 기물로 오크 덱을 짠 상점을 만든다
        private static RunShop CreateShop(CurrencyContainer wallet)
        {
            List<WagonPartData> pieces = new List<WagonPartData>();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData")) pieces.Add(AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid)));
            RunDeck deck = new RunDeck(pieces, ScriptableObject.CreateInstance<RunMapData>());
            deck.Begin(AssetDatabase.LoadAssetAtPath<FactionData>("Assets/05_ScriptableObjects/Factions/Faction_Orc.asset"));
            return new RunShop(deck, wallet, new WagonLayout(new Vector2Int(3, 3), new RectInt(0, 0, 3, 3), Vector2Int.one, new EffectBank()));
        }

        // 진열에 판자가 있는지 본다
        private static bool HasPlank(RunShop shop)
        {
            return shop.Offers.Any(piece => piece != null && piece.IsPlank);
        }

        // 골드가 있으면 기물을 사서 창고에 넣고 칸을 비우며, 모자라면 못 산다
        [Test]
        public void TryBuy_SpendsGoldOnceAndFillsStorage()
        {
            List<WagonPartData> pieces = new List<WagonPartData>();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData")) pieces.Add(AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid)));
            RunDeck deck = new RunDeck(pieces, ScriptableObject.CreateInstance<RunMapData>());
            deck.Begin(AssetDatabase.LoadAssetAtPath<FactionData>("Assets/05_ScriptableObjects/Factions/Faction_Orc.asset"));
            CurrencyContainer wallet = new CurrencyContainer();
            WagonLayout layout = new WagonLayout(new Vector2Int(3, 3), new RectInt(0, 0, 3, 3), Vector2Int.one, new EffectBank());
            RunShop shop = new RunShop(deck, wallet, layout);
            shop.Roll(1);
            Assert.AreEqual(RunShop.OFFER_COUNT, shop.Offers.Count);
            WagonPartData piece = shop.Offers[0];
            Assert.IsFalse(shop.TryBuy(0));
            wallet.Add(ECurrencyType.Gold, piece.Price);
            Assert.IsTrue(shop.TryBuy(0));
            Assert.AreEqual(0d, shop.Gold);
            Assert.AreSame(piece, layout.Storage[0].Data);
            Assert.IsNull(shop.Offers[0]);
            Assert.IsFalse(shop.TryBuy(0));
        }
    }
}
