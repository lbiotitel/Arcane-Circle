using System.Collections.Generic;
using Currencies;
using Items;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Shop.Tests
{
    // ShopStock 가격·구매·새로고침 규칙 검증
    public class ShopStockTests
    {
        private const double REFRESH_PRICE = 10d;

        private List<ItemData> items;
        private CurrencyContainer wallet;
        private ShopStock stock;

        /// <summary>가격 15·25인 마법서 2권과 빈 지갑으로 배율 1 상점을 만든다.</summary>
        [SetUp]
        public void SetUp()
        {
            items = new List<ItemData> { CreateBook(15), CreateBook(25) };
            wallet = new CurrencyContainer();
            stock = new ShopStock(items, REFRESH_PRICE, 1d);
        }

        /// <summary>테스트용 마법서 데이터를 정리한다.</summary>
        [TearDown]
        public void TearDown()
        {
            foreach (ItemData item in items)
            {
                Object.DestroyImmediate(item);
            }
        }

        // 가격은 아이템 기본가에 가격 배율을 곱한 값이다
        [Test]
        public void GetPrice_WithScale_ReturnsBasePriceTimesScale()
        {
            stock = new ShopStock(items, REFRESH_PRICE, 1.6d);

            Assert.AreEqual(15d * 1.6d, stock.GetPrice(0), 1e-9);
        }

        // 새로고침 가격에도 가격 배율을 곱한다
        [Test]
        public void RefreshPrice_WithScale_ReturnsPriceTimesScale()
        {
            stock = new ShopStock(items, REFRESH_PRICE, 2d);

            Assert.AreEqual(20d, stock.RefreshPrice, 1e-9);
        }

        // 골드가 충분하면 가격만큼 차감하고 그 칸을 품절로 만든다
        [Test]
        public void TryBuy_EnoughGold_SpendsAndMarksSold()
        {
            wallet.Add(ECurrencyType.Gold, 30d);

            bool bought = stock.TryBuy(0, wallet);

            Assert.IsTrue(bought);
            Assert.AreEqual(15d, wallet.Get(ECurrencyType.Gold));
            Assert.IsTrue(stock.IsSold(0));
            Assert.IsFalse(stock.IsSold(1));
        }

        // 골드가 모자라면 실패하고 골드와 진열은 그대로다
        [Test]
        public void TryBuy_NotEnoughGold_FailsAndKeepsGold()
        {
            wallet.Add(ECurrencyType.Gold, 20d);

            bool bought = stock.TryBuy(1, wallet);

            Assert.IsFalse(bought);
            Assert.AreEqual(20d, wallet.Get(ECurrencyType.Gold));
            Assert.IsFalse(stock.IsSold(1));
        }

        // 이미 팔린 칸은 다시 살 수 없다
        [Test]
        public void TryBuy_SoldSlot_FailsAndKeepsGold()
        {
            wallet.Add(ECurrencyType.Gold, 30d);
            stock.TryBuy(0, wallet);

            bool bought = stock.TryBuy(0, wallet);

            Assert.IsFalse(bought);
            Assert.AreEqual(15d, wallet.Get(ECurrencyType.Gold));
        }

        // 범위 밖 칸은 살 수 없다
        [TestCase(-1)]
        [TestCase(2)]
        public void TryBuy_InvalidIndex_Fails(int index)
        {
            wallet.Add(ECurrencyType.Gold, 100d);

            Assert.IsFalse(stock.TryBuy(index, wallet));
            Assert.AreEqual(100d, wallet.Get(ECurrencyType.Gold));
        }

        // 새로고침하면 새로고침 가격을 차감하고 팔린 칸을 다시 채운다
        [Test]
        public void TryRefresh_EnoughGold_SpendsAndRestocks()
        {
            wallet.Add(ECurrencyType.Gold, 25d);
            stock.TryBuy(0, wallet);

            bool refreshed = stock.TryRefresh(wallet);

            Assert.IsTrue(refreshed);
            Assert.AreEqual(0d, wallet.Get(ECurrencyType.Gold));
            Assert.IsFalse(stock.IsSold(0));
        }

        // 팔린 칸이 없어도 새로고침하면 항상 골드를 차감한다
        [Test]
        public void TryRefresh_NothingSold_StillSpends()
        {
            wallet.Add(ECurrencyType.Gold, 10d);

            bool refreshed = stock.TryRefresh(wallet);

            Assert.IsTrue(refreshed);
            Assert.AreEqual(0d, wallet.Get(ECurrencyType.Gold));
        }

        // 골드가 모자라면 새로고침에 실패하고 팔린 칸도 그대로다
        [Test]
        public void TryRefresh_NotEnoughGold_FailsAndKeepsSold()
        {
            wallet.Add(ECurrencyType.Gold, 20d);
            stock.TryBuy(0, wallet);

            bool refreshed = stock.TryRefresh(wallet);

            Assert.IsFalse(refreshed);
            Assert.AreEqual(5d, wallet.Get(ECurrencyType.Gold));
            Assert.IsTrue(stock.IsSold(0));
        }

        /// <summary>기본가를 정한 테스트용 마법서 데이터를 만든다.</summary>
        /// <param name="price">상점 기본가</param>
        /// <returns>만든 마법서 데이터</returns>
        private static ItemData CreateBook(int price)
        {
            SpellBookData book = ScriptableObject.CreateInstance<SpellBookData>();
            SerializedObject serialized = new SerializedObject(book);
            serialized.FindProperty("price").intValue = price;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return book;
        }
    }
}
