using System.Collections.Generic;
using Currencies;
using Items;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Customer.Tests
{
    // 손님 순번·요청 수락 조건·가격·요청 생성 규칙 검증
    public class CustomerTests
    {
        private const int SEED = 1234;

        private readonly List<Object> created = new List<Object>();
        private PlayerProgress progress;

        /// <summary>빈 진행 데이터를 만든다.</summary>
        [SetUp]
        public void SetUp()
        {
            progress = new PlayerProgress();
        }

        /// <summary>테스트용 데이터를 정리한다.</summary>
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created)
            {
                Object.DestroyImmediate(item);
            }
            created.Clear();
        }

        // 처음 만든 순번은 닫혀 있어 손님을 받을 수 없다
        [Test]
        public void TryTakeNext_BeforeOpen_ReturnsFalse()
        {
            CustomerQueue queue = new CustomerQueue(5);

            Assert.IsFalse(queue.TryTakeNext());
        }

        // 영업을 시작하면 하루 손님 수로 채운다
        [Test]
        public void SetOpen_FromClosed_FillsRemaining()
        {
            CustomerQueue queue = new CustomerQueue(5);

            queue.SetOpen(true);

            Assert.IsTrue(queue.IsOpen);
            Assert.AreEqual(5, queue.Remaining);
        }

        // 손님을 받을 때마다 남은 수가 하나씩 준다
        [Test]
        public void TryTakeNext_WhenOpen_DecreasesRemaining()
        {
            CustomerQueue queue = new CustomerQueue(5);
            queue.SetOpen(true);

            Assert.IsTrue(queue.TryTakeNext());
            Assert.AreEqual(4, queue.Remaining);
        }

        // 남은 손님이 없으면 받을 수 없다
        [Test]
        public void TryTakeNext_NoRemaining_ReturnsFalse()
        {
            CustomerQueue queue = new CustomerQueue(1);
            queue.SetOpen(true);
            queue.TryTakeNext();

            Assert.IsFalse(queue.TryTakeNext());
            Assert.AreEqual(0, queue.Remaining);
        }

        // 밤이 되어 닫히면 남은 손님이 있어도 받을 수 없다
        [Test]
        public void TryTakeNext_AfterClose_ReturnsFalse()
        {
            CustomerQueue queue = new CustomerQueue(5);
            queue.SetOpen(true);

            queue.SetOpen(false);

            Assert.IsFalse(queue.IsOpen);
            Assert.IsFalse(queue.TryTakeNext());
        }

        // 이미 열려 있을 때 다시 열어도 다시 채우지 않는다
        [Test]
        public void SetOpen_WhileOpen_DoesNotRefill()
        {
            CustomerQueue queue = new CustomerQueue(5);
            queue.SetOpen(true);
            queue.TryTakeNext();

            queue.SetOpen(true);

            Assert.AreEqual(4, queue.Remaining);
        }

        // 다음 날 다시 열면 하루 손님 수로 다시 채운다
        [Test]
        public void SetOpen_NextDay_Refills()
        {
            CustomerQueue queue = new CustomerQueue(2);
            queue.SetOpen(true);
            queue.TryTakeNext();
            queue.SetOpen(false);

            queue.SetOpen(true);

            Assert.AreEqual(2, queue.Remaining);
        }

        // 전리품 요청 골드는 전리품 기본가 × 개수다
        [Test]
        public void LootRequest_Gold_IsPriceTimesCount()
        {
            LootRequest request = new LootRequest(CreateLoot(12), 3);

            Assert.AreEqual(36d, request.Gold, 1e-9);
        }

        // 요청 개수 이상 가졌을 때만 수락할 수 있다
        [TestCase(2, false)]
        [TestCase(3, true)]
        [TestCase(5, true)]
        public void LootRequest_CanAccept_DependsOnOwnedCount(int owned, bool expected)
        {
            LootData loot = CreateLoot(12);
            progress.Loot.Add(loot, owned);

            Assert.AreEqual(expected, new LootRequest(loot, 3).CanAccept(progress));
        }

        // 마법서 판매가는 기본가 × 가격 배율이다
        [Test]
        public void SpellBookOffer_Price_IsPriceTimesScale()
        {
            SpellBookOffer offer = new SpellBookOffer(CreateBook(100), 0.8d);

            Assert.AreEqual(80d, offer.Price, 1e-9);
        }

        // 골드가 판매가 이상일 때만 수락할 수 있다
        [TestCase(79d, false)]
        [TestCase(80d, true)]
        public void SpellBookOffer_CanAccept_DependsOnGold(double gold, bool expected)
        {
            progress.Currency.Add(ECurrencyType.Gold, gold);

            Assert.AreEqual(expected, new SpellBookOffer(CreateBook(100), 0.8d).CanAccept(progress));
        }

        // 가진 전리품이 있으면 가진 것 중에서 가진 개수 이하로 요청한다
        [Test]
        public void Create_WithOwnedLoot_RequestsOwnedLootWithinCount()
        {
            LootData owned = CreateLoot(10);
            LootData notOwned = CreateLoot(20);
            progress.Loot.Add(owned, 2);
            CustomerRequestGenerator generator = CreateGenerator(new List<LootData> { owned, notOwned }, 1f);
            System.Random random = new System.Random(SEED);

            for (int i = 0; i < 50; i++)
            {
                LootRequest request = generator.Create(progress.Loot, random) as LootRequest;
                Assert.IsNotNull(request);
                Assert.AreSame(owned, request.Loot);
                Assert.That(request.Count, Is.InRange(1, 2));
            }
        }

        // 가진 전리품이 없으면 마법서 판매를 만든다
        [Test]
        public void Create_NoOwnedLoot_ReturnsSpellBookOffer()
        {
            CustomerRequestGenerator generator = CreateGenerator(new List<LootData> { CreateLoot(10) }, 1f);

            Assert.IsInstanceOf<SpellBookOffer>(generator.Create(progress.Loot, new System.Random(SEED)));
        }

        // 전리품 요청 확률이 0이면 전리품이 있어도 마법서 판매를 만든다
        [Test]
        public void Create_ZeroLootChance_ReturnsSpellBookOffer()
        {
            LootData loot = CreateLoot(10);
            progress.Loot.Add(loot, 3);
            CustomerRequestGenerator generator = CreateGenerator(new List<LootData> { loot }, 0f);

            Assert.IsInstanceOf<SpellBookOffer>(generator.Create(progress.Loot, new System.Random(SEED)));
        }

        // 전리품도 마법서도 없으면 요청을 만들지 않는다
        [Test]
        public void Create_EmptyPools_ReturnsNull()
        {
            CustomerRequestGenerator generator = new CustomerRequestGenerator(new List<LootData>(), new List<SpellBookData>(), 5, 1f, 0.8d);

            Assert.IsNull(generator.Create(progress.Loot, new System.Random(SEED)));
        }

        /// <summary>마법서 1권과 주어진 전리품 목록으로 요청 생성기를 만든다.</summary>
        /// <param name="lootPool">전리품 목록</param>
        /// <param name="lootChance">전리품 요청 확률</param>
        /// <returns>요청 생성기</returns>
        private CustomerRequestGenerator CreateGenerator(List<LootData> lootPool, float lootChance)
        {
            return new CustomerRequestGenerator(lootPool, new List<SpellBookData> { CreateBook(100) }, 5, lootChance, 0.8d);
        }

        /// <summary>가격이 정해진 테스트용 전리품을 만든다.</summary>
        /// <param name="price">기본가</param>
        /// <returns>전리품 데이터</returns>
        private LootData CreateLoot(int price)
        {
            return SetPrice(ScriptableObject.CreateInstance<LootData>(), price);
        }

        /// <summary>가격이 정해진 테스트용 마법서를 만든다.</summary>
        /// <param name="price">기본가</param>
        /// <returns>마법서 데이터</returns>
        private SpellBookData CreateBook(int price)
        {
            return SetPrice(ScriptableObject.CreateInstance<SpellBookData>(), price);
        }

        /// <summary>아이템 기본가를 정하고 정리 목록에 넣는다.</summary>
        /// <param name="item">아이템 데이터</param>
        /// <param name="price">기본가</param>
        /// <returns>같은 아이템</returns>
        private T SetPrice<T>(T item, int price) where T : ItemData
        {
            SerializedObject serialized = new SerializedObject(item);
            serialized.FindProperty("price").intValue = price;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            created.Add(item);
            return item;
        }
    }
}
