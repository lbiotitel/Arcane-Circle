using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Maps.Tests
{
    // DungeonRecord 클리어 기록과 던전 열림 규칙 검증
    public class DungeonRecordTests
    {
        private DungeonRecord record;
        private readonly List<Object> created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            record = new DungeonRecord();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in created) Object.DestroyImmediate(obj);
            created.Clear();
        }

        // 선행 던전이 없으면 처음부터 열려 있다
        [Test]
        public void IsOpen_NoRequirement_ReturnsTrue()
        {
            DungeonData forest = CreateDungeon("forest", null);

            Assert.IsTrue(record.IsOpen(forest));
        }

        // 선행 던전을 클리어하기 전에는 잠겨 있고, 클리어하면 열린다
        [Test]
        public void IsOpen_AfterRequiredCleared_ReturnsTrue()
        {
            DungeonData forest = CreateDungeon("forest", null);
            DungeonData cave = CreateDungeon("cave", forest);

            Assert.IsFalse(record.IsOpen(cave));
            record.MarkCleared(forest);
            Assert.IsTrue(record.IsOpen(cave));
        }

        // 클리어를 기록하면 그 던전만 클리어로 본다
        [Test]
        public void MarkCleared_RecordsOnlyThatDungeon()
        {
            DungeonData forest = CreateDungeon("forest", null);
            DungeonData cave = CreateDungeon("cave", forest);

            record.MarkCleared(forest);

            Assert.IsTrue(record.IsCleared(forest));
            Assert.IsFalse(record.IsCleared(cave));
        }

        /// <summary>id와 선행 던전을 정한 테스트용 던전을 만든다.</summary>
        /// <param name="id">던전 id</param>
        /// <param name="required">선행 던전 (없으면 null)</param>
        /// <returns>만든 던전</returns>
        private DungeonData CreateDungeon(string id, DungeonData required)
        {
            DungeonData dungeon = ScriptableObject.CreateInstance<DungeonData>();
            SerializedObject so = new SerializedObject(dungeon);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("requiredDungeon").objectReferenceValue = required;
            so.ApplyModifiedPropertiesWithoutUndo();
            created.Add(dungeon);
            return dungeon;
        }
    }
}
