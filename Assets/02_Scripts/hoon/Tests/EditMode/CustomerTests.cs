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
        private CustomerCatalog catalog;

        /// <summary>빈 진행 데이터와 가격 100인 마법서 1권 목록을 만든다.</summary>
        [SetUp]
        public void SetUp()
        {
            progress = new PlayerProgress();
            catalog = new CustomerCatalog(new List<SpellBookData> { CreateBook(100) });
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

        // 기본 버튼 문구는 수락·거절이다
        [Test]
        public void Labels_Default_AreAcceptAndDecline()
        {
            LootRequest request = new LootRequest(CreateLoot(10), 1);

            Assert.AreEqual("수락", request.AcceptLabel);
            Assert.AreEqual("거절", request.DeclineLabel);
        }

        // 전리품 출처는 가진 전리품 중에서 가진 개수와 최대 개수 이하로 요청한다
        [Test]
        public void LootSource_TryCreate_RequestsOwnedLootWithinCount()
        {
            LootData owned = CreateLoot(10);
            progress.Loot.Add(owned, 2);
            LootRequestSource source = new LootRequestSource(1f, 5);
            System.Random random = new System.Random(SEED);

            for (int i = 0; i < 50; i++)
            {
                LootRequest request = source.TryCreate(progress, catalog, random) as LootRequest;
                Assert.IsNotNull(request);
                Assert.AreSame(owned, request.Loot);
                Assert.That(request.Count, Is.InRange(1, 2));
            }
        }

        // 전리품 출처는 최대 개수보다 많이 요청하지 않는다
        [Test]
        public void LootSource_TryCreate_RespectsMaxCount()
        {
            progress.Loot.Add(CreateLoot(10), 20);
            LootRequestSource source = new LootRequestSource(1f, 3);
            System.Random random = new System.Random(SEED);

            for (int i = 0; i < 50; i++)
            {
                Assert.That(((LootRequest)source.TryCreate(progress, catalog, random)).Count, Is.InRange(1, 3));
            }
        }

        // 가진 전리품이 없으면 전리품 출처는 요청을 만들지 않는다
        [Test]
        public void LootSource_NoOwnedLoot_ReturnsNull()
        {
            Assert.IsNull(new LootRequestSource(1f, 5).TryCreate(progress, catalog, new System.Random(SEED)));
        }

        // 마법서 출처는 목록의 마법서를 가격 배율을 적용해 판다
        [Test]
        public void BookSource_TryCreate_OffersBookWithScale()
        {
            SpellBookOffer offer = new SpellBookOfferSource(1f, 0.8d).TryCreate(progress, catalog, new System.Random(SEED)) as SpellBookOffer;

            Assert.IsNotNull(offer);
            Assert.AreEqual(80d, offer.Price, 1e-9);
        }

        // 마법서 목록이 비면 마법서 출처는 요청을 만들지 않는다
        [Test]
        public void BookSource_NoBooks_ReturnsNull()
        {
            CustomerCatalog empty = new CustomerCatalog(new List<SpellBookData>());

            Assert.IsNull(new SpellBookOfferSource(1f, 0.8d).TryCreate(progress, empty, new System.Random(SEED)));
        }

        // 만들 수 없는 출처는 후보에서 빠진다
        [Test]
        public void Create_SourceCannotCreate_IsSkipped()
        {
            CustomerRequestGenerator generator = CreateGenerator(new LootRequestSource(10f, 5), new SpellBookOfferSource(1f, 0.8d));

            Assert.IsInstanceOf<SpellBookOffer>(generator.Create(progress, new System.Random(SEED)));
        }

        // 가중치가 0인 출처는 뽑히지 않는다
        [Test]
        public void Create_ZeroWeight_NeverChosen()
        {
            progress.Loot.Add(CreateLoot(10), 3);
            CustomerRequestGenerator generator = CreateGenerator(new LootRequestSource(0f, 5), new SpellBookOfferSource(1f, 0.8d));
            System.Random random = new System.Random(SEED);

            for (int i = 0; i < 50; i++)
            {
                Assert.IsInstanceOf<SpellBookOffer>(generator.Create(progress, random));
            }
        }

        // 출처는 가중치 비율대로 뽑힌다 (3:1이면 약 75%)
        [Test]
        public void Create_FollowsWeights()
        {
            progress.Loot.Add(CreateLoot(10), 3);
            CustomerRequestGenerator generator = CreateGenerator(new LootRequestSource(3f, 5), new SpellBookOfferSource(1f, 0.8d));
            System.Random random = new System.Random(SEED);
            int loots = 0;

            for (int i = 0; i < 4000; i++)
            {
                if (generator.Create(progress, random) is LootRequest)
                {
                    loots++;
                }
            }

            Assert.AreEqual(0.75d, loots / 4000d, 0.03d);
        }

        // 만들 수 있는 출처가 하나도 없으면 요청을 만들지 않는다
        [Test]
        public void Create_NothingCreatable_ReturnsNull()
        {
            CustomerRequestGenerator generator = new CustomerRequestGenerator(new List<CustomerRequestSource> { new LootRequestSource(1f, 5) }, catalog);

            Assert.IsNull(generator.Create(progress, new System.Random(SEED)));
        }

        /// <summary>테스트 마법서 목록과 주어진 출처들로 요청 생성기를 만든다.</summary>
        /// <param name="sources">요청 출처</param>
        /// <returns>요청 생성기</returns>
        private CustomerRequestGenerator CreateGenerator(params CustomerRequestSource[] sources)
        {
            return new CustomerRequestGenerator(new List<CustomerRequestSource>(sources), catalog);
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
