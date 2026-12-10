using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Relics.Tests
{
    // RelicCollection 획득·중복 방지·확률 굴림·저장 복원 검증
    public class RelicCollectionTests
    {
        private RelicData potA;      // 항아리 30%
        private RelicData potB;      // 항아리 20%
        private RelicData shopOnly;  // 상점 50%
        private RelicData bossOnly;  // 보스 전용 (확률 획득처 없음)
        private RelicCollection relics;

        /// <summary>시험용 유물 4개로 컬렉션을 만든다.</summary>
        [SetUp]
        public void SetUp()
        {
            potA = CreateRelic("pot_a", new ChanceSource(ERelicSource.Pot, 0.3f));
            potB = CreateRelic("pot_b", new ChanceSource(ERelicSource.Pot, 0.2f));
            shopOnly = CreateRelic("shop", new ChanceSource(ERelicSource.Shop, 0.5f));
            bossOnly = CreateRelic("boss", new BossSource("boss_10"));
            relics = new RelicCollection(new List<RelicData> { potA, potB, shopOnly, bossOnly });
        }

        /// <summary>시험용 유물을 정리한다.</summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(potA);
            Object.DestroyImmediate(potB);
            Object.DestroyImmediate(shopOnly);
            Object.DestroyImmediate(bossOnly);
        }

        // 처음 얻는 유물은 true를 돌려주고 보유 목록에 들어간다
        [Test]
        public void Acquire_NewRelic_ReturnsTrueAndOwns()
        {
            Assert.IsTrue(relics.Acquire(potA));
            Assert.IsTrue(relics.Has(potA));
        }

        // 이미 가진 유물은 false를 돌려주고 한 번만 들어간다
        [Test]
        public void Acquire_Duplicate_ReturnsFalse()
        {
            relics.Acquire(potA);

            Assert.IsFalse(relics.Acquire(potA));
            Assert.AreEqual(1, relics.Owned.Count);
        }

        // null은 얻지 않는다
        [Test]
        public void Acquire_Null_ReturnsFalse()
        {
            Assert.IsFalse(relics.Acquire(null));
            Assert.AreEqual(0, relics.Owned.Count);
        }

        // 보유 목록은 얻은 순서다
        [Test]
        public void Owned_KeepsAcquireOrder()
        {
            relics.Acquire(shopOnly);
            relics.Acquire(potA);

            CollectionAssert.AreEqual(new[] { shopOnly, potA }, relics.Owned);
        }

        // 새로 얻으면 OnAcquired가 그 유물로 한 번 발생한다
        [Test]
        public void Acquire_New_RaisesOnAcquired()
        {
            List<RelicData> raised = new List<RelicData>();
            relics.OnAcquired += raised.Add;

            relics.Acquire(potA);

            CollectionAssert.AreEqual(new[] { potA }, raised);
        }

        // 중복 획득에는 OnAcquired가 발생하지 않는다
        [Test]
        public void Acquire_Duplicate_DoesNotRaiseOnAcquired()
        {
            relics.Acquire(potA);
            int count = 0;
            relics.OnAcquired += relic => count++;

            relics.Acquire(potA);

            Assert.AreEqual(0, count);
        }

        // 굴림값이 누적 확률 구간에 들면 그 유물이 당첨된다 (A 0~0.3, B 0.3~0.5)
        [TestCase(0f, "pot_a")]
        [TestCase(0.29f, "pot_a")]
        [TestCase(0.3f, "pot_b")]
        [TestCase(0.49f, "pot_b")]
        public void TryRoll_RollInRange_ReturnsThatRelic(float roll, string expectedId)
        {
            Assert.AreEqual(expectedId, relics.TryRoll(ERelicSource.Pot, roll).Id);
        }

        // 굴림값이 확률 합 이상이면 꽝(null)이다
        [Test]
        public void TryRoll_RollAboveTotal_ReturnsNull()
        {
            Assert.IsNull(relics.TryRoll(ERelicSource.Pot, 0.5f));
        }

        // 가진 유물은 후보에서 빠지고 남은 유물이 앞 구간을 차지한다
        [Test]
        public void TryRoll_OwnedRelic_IsExcluded()
        {
            relics.Acquire(potA);

            Assert.AreEqual(potB, relics.TryRoll(ERelicSource.Pot, 0.1f));
            Assert.IsNull(relics.TryRoll(ERelicSource.Pot, 0.2f));
        }

        // 다른 획득처의 유물은 나오지 않는다
        [Test]
        public void TryRoll_OtherSource_IsExcluded()
        {
            Assert.AreEqual(shopOnly, relics.TryRoll(ERelicSource.Shop, 0.1f));
            Assert.IsNull(relics.TryRoll(ERelicSource.SlotMachine, 0f));
        }

        // 굴림은 유물을 주지 않는다 (지급은 Acquire로 따로)
        [Test]
        public void TryRoll_DoesNotAcquire()
        {
            relics.TryRoll(ERelicSource.Pot, 0f);

            Assert.IsFalse(relics.Has(potA));
        }

        // 저장된 id로 복원하면 OnAcquired 없이 보유하고 모르는 id는 무시한다
        [Test]
        public void LoadOwned_RestoresKnownIdsWithoutEvent()
        {
            int count = 0;
            relics.OnAcquired += relic => count++;

            relics.LoadOwned(new[] { "boss", "unknown", "pot_a" });

            CollectionAssert.AreEqual(new[] { bossOnly, potA }, relics.Owned);
            Assert.AreEqual(0, count);
        }

        // 가진 유물을 지우면 true를 돌려주고 보유 목록에서 빠지며 OnRemoved가 발생한다
        [Test]
        public void Remove_Owned_RemovesAndRaisesOnRemoved()
        {
            relics.Acquire(potA);
            List<RelicData> removed = new List<RelicData>();
            relics.OnRemoved += removed.Add;

            Assert.IsTrue(relics.Remove(potA));
            Assert.IsFalse(relics.Has(potA));
            CollectionAssert.AreEqual(new[] { potA }, removed);
        }

        // 없는 유물을 지우면 false이고 OnRemoved가 발생하지 않는다
        [Test]
        public void Remove_NotOwned_ReturnsFalseWithoutEvent()
        {
            int count = 0;
            relics.OnRemoved += relic => count++;

            Assert.IsFalse(relics.Remove(potA));
            Assert.AreEqual(0, count);
        }

        // 지운 유물은 다시 굴림 후보가 된다
        [Test]
        public void Remove_Owned_CanBeRolledAgain()
        {
            relics.Acquire(potA);
            relics.Remove(potA);

            Assert.AreEqual(potA, relics.TryRoll(ERelicSource.Pot, 0f));
        }

        // id로 전체 목록에서 유물을 찾고 모르는 id는 null이다
        [TestCase("pot_b", true)]
        [TestCase("unknown", false)]
        public void Find_ById_ReturnsRelicOrNull(string id, bool found)
        {
            Assert.AreEqual(found ? potB : null, relics.Find(id));
        }

        // 보스 획득처는 같은 보스 id의 처치 이벤트에만 맞는다
        [TestCase("boss_10", true)]
        [TestCase("boss_11", false)]
        public void BossSource_Matches_ComparesId(string defeatedId, bool expected)
        {
            BossSource source = new BossSource("boss_10");

            Assert.AreEqual(expected, source.Matches(new GameEvents.BossDefeatedEvent { Id = defeatedId }));
        }

        // 보스 획득처는 다른 종류의 이벤트에 맞지 않는다
        [Test]
        public void BossSource_OtherEvent_DoesNotMatch()
        {
            Assert.IsFalse(new BossSource("boss_10").Matches(new GameEvents.EnemyKilledEvent { Id = "boss_10" }));
        }

        /// <summary>id와 획득처 하나를 가진 유물 데이터를 만든다.</summary>
        /// <param name="id">유물 id</param>
        /// <param name="source">획득처</param>
        /// <returns>시험용 유물</returns>
        private static RelicData CreateRelic(string id, RelicSource source)
        {
            RelicData relic = ScriptableObject.CreateInstance<RelicData>();
            SerializedObject serialized = new SerializedObject(relic);
            serialized.FindProperty("id").stringValue = id;
            SerializedProperty sources = serialized.FindProperty("sources");
            sources.arraySize = 1;
            sources.GetArrayElementAtIndex(0).managedReferenceValue = source;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return relic;
        }
    }
}
