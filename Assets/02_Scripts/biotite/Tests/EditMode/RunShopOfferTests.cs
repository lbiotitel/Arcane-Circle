using System.Collections.Generic;
using System.Linq;
using Currencies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace RunSystem.Tests
{
    // 상점 진열: 할인 값과 잠금
    public class RunShopOfferTests
    {
        private RunMapData map;
        private CurrencyContainer wallet;

        // 골드가 넉넉한 지갑과 판 규칙을 만든다
        [SetUp]
        public void SetUp()
        {
            map = ScriptableObject.CreateInstance<RunMapData>();
            wallet = new CurrencyContainer();
            wallet.Add(ECurrencyType.Gold, 1000);
        }

        // 만든 판 규칙을 지운다
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(map);
        }

        // 할인 확률이 1이면 모두 반값(올림), 0이면 모두 정가다
        [TestCase(0f, 1f)]
        [TestCase(1f, 0.5f)]
        public void Roll_DiscountChance_SetsPrice(float chance, float rate)
        {
            RunShop shop = CreateShop(chance);
            shop.Roll(1);
            for (int i = 0; i < RunShop.OFFER_COUNT; i++) Assert.AreEqual(Mathf.CeilToInt(shop.Offers[i].Price * rate), shop.PriceOf(i));
        }

        // 할인된 기물은 할인된 값만 내고, 되팔아도 이득이 없다
        [Test]
        public void TryBuy_Discounted_PaysDiscountedPrice()
        {
            RunShop shop = CreateShop(1f);
            shop.Roll(1);
            double before = shop.Gold;
            int price = shop.PriceOf(0);
            Assert.IsTrue(shop.TryBuy(0));
            Assert.AreEqual(before - price, shop.Gold);
            Assert.IsTrue(shop.TrySellStored(0));
            Assert.LessOrEqual(shop.Gold, before);
        }

        // 잠근 칸은 다시 뽑거나 다음 판이 되어도 기물과 값이 그대로다
        [Test]
        public void Roll_LockedOffer_Stays()
        {
            RunShop shop = CreateShop(0.5f);
            shop.Roll(1);
            WagonPartData piece = shop.Offers[2];
            int price = shop.PriceOf(2);
            shop.ToggleLock(2);
            for (int i = 0; i < 20; i++) Assert.IsTrue(shop.TryReroll());
            for (int round = 2; round <= 10; round++) shop.Roll(round);
            Assert.AreSame(piece, shop.Offers[2]);
            Assert.AreEqual(price, shop.PriceOf(2));
            Assert.IsTrue(shop.IsLocked(2));
        }

        // 잠금을 풀면 다시 뽑을 때 바뀐다
        [Test]
        public void ToggleLock_Twice_RerollsAgain()
        {
            RunShop shop = CreateShop(0f);
            shop.Roll(1);
            WagonPartData piece = shop.Offers[0];
            shop.ToggleLock(0);
            shop.ToggleLock(0);
            bool changed = false;
            for (int i = 0; i < 50 && !changed; i++)
            {
                shop.TryReroll();
                changed = shop.Offers[0] != piece;
            }
            Assert.IsTrue(changed);
        }

        // 모두 잠그면 다시 뽑지 못하고 골드도 줄지 않는다
        [Test]
        public void TryReroll_AllLocked_FailsWithoutPaying()
        {
            RunShop shop = CreateShop(0f);
            shop.Roll(1);
            for (int i = 0; i < RunShop.OFFER_COUNT; i++) shop.ToggleLock(i);
            double before = shop.Gold;
            Assert.IsFalse(shop.CanReroll);
            Assert.IsFalse(shop.TryReroll());
            Assert.AreEqual(before, shop.Gold);
        }

        // 잠근 기물을 사면 잠금이 풀려 다음에 새 기물이 나오고, 빈 칸은 잠기지 않는다
        [Test]
        public void TryBuy_LockedOffer_Unlocks()
        {
            RunShop shop = CreateShop(0f);
            shop.Roll(1);
            shop.ToggleLock(0);
            Assert.IsTrue(shop.TryBuy(0));
            shop.ToggleLock(0);
            Assert.IsFalse(shop.IsLocked(0));
            shop.TryReroll();
            Assert.IsNotNull(shop.Offers[0]);
        }

        // 마지막 칸을 잠가도 판자 보장은 다른 칸에 들어간다
        [Test]
        public void Roll_LastLocked_StillOffersPlank()
        {
            for (int run = 0; run < 20; run++)
            {
                RunShop shop = CreateShop(0f);
                shop.Roll(1);
                WagonPartData kept = shop.Offers[RunShop.OFFER_COUNT - 1];
                shop.ToggleLock(RunShop.OFFER_COUNT - 1);
                shop.Roll(RunShop.PLANK_GAP + 2);
                Assert.AreSame(kept, shop.Offers[RunShop.OFFER_COUNT - 1]);
                Assert.IsTrue(shop.Offers.Any(piece => piece != null && piece.IsPlank));
            }
        }

        // 할인 확률을 정한 오크 상점을 만든다
        private RunShop CreateShop(float discount)
        {
            SerializedObject serialized = new SerializedObject(map);
            SerializedProperty odds = serialized.FindProperty("gradeOdds");
            for (int i = 0; i < odds.arraySize; i++) odds.GetArrayElementAtIndex(i).FindPropertyRelative("discount").floatValue = discount;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            List<WagonPartData> pieces = new List<WagonPartData>();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData")) pieces.Add(AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid)));
            RunDeck deck = new RunDeck(pieces, map);
            deck.Begin(AssetDatabase.LoadAssetAtPath<FactionData>("Assets/05_ScriptableObjects/Factions/Faction_Orc.asset"));
            return new RunShop(deck, wallet, new WagonLayout(new Vector2Int(3, 3), new RectInt(0, 0, 3, 3), Vector2Int.one, new EffectBank()));
        }
    }
}
