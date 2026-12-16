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

        // 덱에는 다른 종족 성만 빠지고, 시작 패는 고른 종족의 성과 종족을 가리지 않은 기물로 준다
        [Test]
        public void Deck_ExcludesOtherCastlesAndIgnoresFaction()
        {
            List<WagonPartData> pieces = new List<WagonPartData>();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData")) pieces.Add(AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid)));
            FactionData orc = AssetDatabase.LoadAssetAtPath<FactionData>("Assets/05_ScriptableObjects/Factions/Faction_Orc.asset");
            RunDeck deck = new RunDeck(pieces, ScriptableObject.CreateInstance<RunMapData>());
            List<WagonPartData> hand = deck.Begin(orc);
            Assert.AreEqual(3, hand.Count);
            Assert.AreSame(orc.Castle, hand.Find(piece => piece.Kind == EWagonPartKind.Castle));
            Assert.LessOrEqual(deck.Pieces.Count, 101);
            Assert.IsFalse(deck.Pieces.Any(piece => piece.NotSold));
            Assert.IsTrue(deck.Pieces.All(piece => piece.Kind != EWagonPartKind.Castle || piece == orc.Castle));
            HashSet<EFaction> origins = new HashSet<EFaction>();
            for (int i = 0; i < 100; i++) foreach (WagonPartData piece in deck.Begin(orc)) origins.Add(piece.Faction);
            Assert.Greater(origins.Count, 2);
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

        // 골드가 있으면 기물을 사서 창고에 넣고 칸을 비우며, 모자라면 못 산다
        [Test]
        public void TryBuy_SpendsGoldOnceAndFillsStorage()
        {
            List<WagonPartData> pieces = new List<WagonPartData>();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData")) pieces.Add(AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid)));
            RunDeck deck = new RunDeck(pieces, ScriptableObject.CreateInstance<RunMapData>());
            deck.Begin(AssetDatabase.LoadAssetAtPath<FactionData>("Assets/05_ScriptableObjects/Factions/Faction_Orc.asset"));
            CurrencyContainer wallet = new CurrencyContainer();
            WagonLayout layout = new WagonLayout(new Vector2Int(3, 3), new RectInt(0, 0, 3, 3), Vector2Int.one);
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
