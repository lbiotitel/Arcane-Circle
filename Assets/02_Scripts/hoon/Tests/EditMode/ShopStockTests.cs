using System.Collections.Generic;
using Currencies;
using Items;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Shop.Tests
{
    // ShopStock 등급 확률 진열·가격·구매·새로고침 규칙 검증
    public class ShopStockTests
    {
        private const double REFRESH_PRICE = 10d;
        private const int SEED = 1234;

        private static readonly float[] NORMAL_ONLY = { 1f };

        private List<ItemData> pool;
        private CurrencyContainer wallet;
        private ShopStock stock;

        /// <summary>가격 15·25인 노말 마법서 2권으로 2칸, 배율 1 상점과 빈 지갑을 만든다.</summary>
        [SetUp]
        public void SetUp()
        {
            pool = new List<ItemData> { CreateBook(15, EItemGrade.Normal), CreateBook(25, EItemGrade.Normal) };
            wallet = new CurrencyContainer();
            stock = CreateStock(NORMAL_ONLY, 2, 1d);
        }

        /// <summary>테스트용 마법서 데이터를 정리한다.</summary>
        [TearDown]
        public void TearDown()
        {
            foreach (ItemData item in pool)
            {
                Object.DestroyImmediate(item);
            }
        }

        // 가격은 아이템 기본가에 가격 배율을 곱한 값이다
        [Test]
        public void GetPrice_WithScale_ReturnsBasePriceTimesScale()
        {
            stock = CreateStock(NORMAL_ONLY, 2, 1.6d);

            Assert.AreEqual(stock.GetItem(0).Price * 1.6d, stock.GetPrice(0), 1e-9);
        }

        // 새로고침 가격에도 가격 배율을 곱한다
        [Test]
        public void RefreshPrice_WithScale_ReturnsPriceTimesScale()
        {
            stock = CreateStock(NORMAL_ONLY, 2, 2d);

            Assert.AreEqual(20d, stock.RefreshPrice, 1e-9);
        }

        // 골드가 충분하면 가격만큼 차감하고 그 칸을 품절로 만든다
        [Test]
        public void TryBuy_EnoughGold_SpendsAndMarksSold()
        {
            wallet.Add(ECurrencyType.Gold, 30d);
            double price = stock.GetPrice(0);

            bool bought = stock.TryBuy(0, wallet);

            Assert.IsTrue(bought);
            Assert.AreEqual(30d - price, wallet.Get(ECurrencyType.Gold));
            Assert.IsTrue(stock.IsSold(0));
            Assert.IsFalse(stock.IsSold(1));
        }

        // 골드가 모자라면 실패하고 골드와 진열은 그대로다
        [Test]
        public void TryBuy_NotEnoughGold_FailsAndKeepsGold()
        {
            wallet.Add(ECurrencyType.Gold, 10d);

            bool bought = stock.TryBuy(0, wallet);

            Assert.IsFalse(bought);
            Assert.AreEqual(10d, wallet.Get(ECurrencyType.Gold));
            Assert.IsFalse(stock.IsSold(0));
        }

        // 이미 팔린 칸은 다시 살 수 없다
        [Test]
        public void TryBuy_SoldSlot_FailsAndKeepsGold()
        {
            wallet.Add(ECurrencyType.Gold, 100d);
            stock.TryBuy(0, wallet);
            double left = wallet.Get(ECurrencyType.Gold);

            bool bought = stock.TryBuy(0, wallet);

            Assert.IsFalse(bought);
            Assert.AreEqual(left, wallet.Get(ECurrencyType.Gold));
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

        // 새로고침하면 새로고침 가격을 차감하고 품절 칸을 없앤다
        [Test]
        public void TryRefresh_EnoughGold_SpendsAndRestocks()
        {
            wallet.Add(ECurrencyType.Gold, 100d);
            stock.TryBuy(0, wallet);
            double left = wallet.Get(ECurrencyType.Gold);

            bool refreshed = stock.TryRefresh(wallet);

            Assert.IsTrue(refreshed);
            Assert.AreEqual(left - REFRESH_PRICE, wallet.Get(ECurrencyType.Gold));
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

        // 골드가 모자라면 새로고침에 실패하고 진열과 품절은 그대로다
        [Test]
        public void TryRefresh_NotEnoughGold_FailsAndKeepsStock()
        {
            wallet.Add(ECurrencyType.Gold, 20d);
            ItemData before = stock.GetItem(1);
            stock.TryBuy(0, wallet);

            bool refreshed = stock.TryRefresh(wallet);

            Assert.IsFalse(refreshed);
            Assert.IsTrue(stock.IsSold(0));
            Assert.AreSame(before, stock.GetItem(1));
        }

        // 새로고침은 안 팔린 칸까지 전부 다시 뽑는다
        [Test]
        public void TryRefresh_RerollsUnsoldSlots()
        {
            for (int i = 0; i < 8; i++)
            {
                pool.Add(CreateBook(20, EItemGrade.Normal));
            }
            stock = CreateStock(NORMAL_ONLY, 1, 1d);
            wallet.Add(ECurrencyType.Gold, 1000d);
            ItemData first = stock.GetItem(0);
            bool changed = false;

            for (int i = 0; i < 20 && !changed; i++)
            {
                stock.TryRefresh(wallet);
                changed = stock.GetItem(0) != first;
            }

            Assert.IsTrue(changed);
        }

        // 한 번 진열할 때 같은 마법서는 두 칸에 나오지 않는다
        [Test]
        public void Roll_NoDuplicateBooks()
        {
            wallet.Add(ECurrencyType.Gold, 1000d);

            for (int i = 0; i < 20; i++)
            {
                Assert.AreNotSame(stock.GetItem(0), stock.GetItem(1));
                stock.TryRefresh(wallet);
            }
        }

        // 확률이 없는 등급(신화)은 진열되지 않고, 남은 책이 모자라면 칸 수가 줄어든다
        [Test]
        public void Roll_GradeWithoutWeight_NeverAppears()
        {
            pool.Add(CreateBook(9999, EItemGrade.Mythic));
            stock = CreateStock(new[] { 1f, 1f, 1f, 1f }, 3, 1d);

            Assert.AreEqual(2, stock.Count);
            Assert.AreEqual(EItemGrade.Normal, stock.GetItem(0).Grade);
            Assert.AreEqual(EItemGrade.Normal, stock.GetItem(1).Grade);
        }

        // 등급은 확률대로 나온다 (노말 70%, 레전드 30%)
        [Test]
        public void Roll_FollowsGradeWeights()
        {
            for (int i = 0; i < 4; i++)
            {
                pool.Add(CreateBook(750, EItemGrade.Legend));
            }
            stock = CreateStock(new[] { 0.7f, 0f, 0f, 0.3f }, 1, 1d);
            wallet.Add(ECurrencyType.Gold, 1e9d);
            const int ROLLS = 10000;
            int legends = 0;

            for (int i = 0; i < ROLLS; i++)
            {
                stock.TryRefresh(wallet);
                if (stock.GetItem(0).Grade == EItemGrade.Legend)
                {
                    legends++;
                }
            }

            Assert.AreEqual(0.3d, (double)legends / ROLLS, 0.02d);
        }

        /// <summary>테스트 마법서 목록으로 고정 시드 상점을 만든다.</summary>
        /// <param name="weights">노말부터의 등급 확률</param>
        /// <param name="slotCount">칸 수</param>
        /// <param name="priceScale">가격 배율</param>
        /// <returns>만든 상점</returns>
        private ShopStock CreateStock(float[] weights, int slotCount, double priceScale)
        {
            return new ShopStock(pool, weights, slotCount, REFRESH_PRICE, priceScale, new System.Random(SEED));
        }

        /// <summary>기본가와 등급을 정한 테스트용 마법서 데이터를 만든다.</summary>
        /// <param name="price">상점 기본가</param>
        /// <param name="grade">등급</param>
        /// <returns>만든 마법서 데이터</returns>
        private static ItemData CreateBook(int price, EItemGrade grade)
        {
            SpellBookData book = ScriptableObject.CreateInstance<SpellBookData>();
            SerializedObject serialized = new SerializedObject(book);
            serialized.FindProperty("price").intValue = price;
            serialized.FindProperty("grade").enumValueIndex = (int)grade;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return book;
        }
    }
}
