using System.Collections.Generic;
using GameEvents;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Relics.Tests
{
    // RelicGranter 이벤트형 획득처 지급 검증
    public class RelicGranterTests
    {
        private RelicData bossRelic;
        private EventManager events;
        private RelicCollection relics;
        private RelicGranter granter;

        /// <summary>10단계 보스 유물 하나와 이벤트 매니저로 지급기를 만든다.</summary>
        [SetUp]
        public void SetUp()
        {
            bossRelic = ScriptableObject.CreateInstance<RelicData>();
            SerializedObject serialized = new SerializedObject(bossRelic);
            SerializedProperty sources = serialized.FindProperty("sources");
            sources.arraySize = 1;
            sources.GetArrayElementAtIndex(0).managedReferenceValue = new BossSource("boss_10");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            events = new EventManager();
            relics = new RelicCollection(new List<RelicData> { bossRelic });
            granter = new RelicGranter(relics, events);
        }

        /// <summary>구독과 시험용 유물을 정리한다.</summary>
        [TearDown]
        public void TearDown()
        {
            granter.Dispose();
            Object.DestroyImmediate(bossRelic);
        }

        // 맞는 보스를 처치하면 유물을 얻는다
        [Test]
        public void BossDefeated_MatchingId_Acquires()
        {
            events.Publish(new BossDefeatedEvent { Id = "boss_10" });

            Assert.IsTrue(relics.Has(bossRelic));
        }

        // 다른 보스를 처치하면 얻지 않는다
        [Test]
        public void BossDefeated_OtherId_DoesNotAcquire()
        {
            events.Publish(new BossDefeatedEvent { Id = "boss_11" });

            Assert.IsFalse(relics.Has(bossRelic));
        }

        // 해제한 뒤에는 이벤트가 와도 얻지 않는다
        [Test]
        public void Dispose_StopsGranting()
        {
            granter.Dispose();

            events.Publish(new BossDefeatedEvent { Id = "boss_10" });

            Assert.IsFalse(relics.Has(bossRelic));
        }
    }
}
