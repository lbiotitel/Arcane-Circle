using NUnit.Framework;
using Stats;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace RunSystem.Tests
{
    public class WagonStorageTests
    {
        private WagonPartData piece;
        private WagonLayout layout;

        // 1칸 기물과 3×3 차대를 만든다
        [SetUp]
        public void SetUp()
        {
            piece = CreatePiece(EWagonPartKind.Armor);
            layout = new WagonLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3));
        }

        // 만든 기물을 지운다
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(piece);
        }

        // 꺼낸 기물은 레벨·성장·강화를 지킨 채 다시 놓인다
        [Test]
        public void TryInstall_AfterUninstall_KeepsLevelGrowthAndBoosts()
        {
            PlacedPart part = Place(new Vector2Int(2, 2), 3);
            for (int i = 0; i < 3; i++) layout.Grow();
            part.Boosts.AddRun(new EquipmentStat(EStatType.Attack, EStatModType.Flat, 5d));

            Assert.IsTrue(layout.TryUninstall(part));
            Assert.AreEqual(3, layout.Storage[0].Level);
            Assert.IsTrue(layout.TryInstall(0, new Vector2Int(3, 3), 1));

            PlacedPart again = layout.Placed[0];
            Assert.AreEqual(3, again.Level);
            Assert.AreEqual(4, again.Growth);
            Assert.AreEqual(5d, again.Boosts.Run[0].Value);
            Assert.AreEqual(0, layout.Storage.Count);
        }

        // 창고의 레벨 기물을 겹치면 레벨이 더해지고 최대 레벨에서 멈춘다
        [TestCase(1, 2, 3)]
        [TestCase(4, 3, 5)]
        public void TryMergeFromStorage_AddsStoredLevel(int targetLevel, int storedLevel, int expected)
        {
            PlacedPart stored = Place(new Vector2Int(2, 2), storedLevel);
            PlacedPart target = Place(new Vector2Int(3, 3), targetLevel);
            layout.TryUninstall(stored);

            Assert.IsTrue(layout.TryMergeFromStorage(0, target));
            Assert.AreEqual(expected, target.Level);
        }

        // 바닥에 한 칸이라도 걸치면 바닥 밖이 아니다
        [TestCase(0, 0, true)]
        [TestCase(2, 2, false)]
        public void IsOffDeck_ChecksEveryCell(int x, int y, bool expected)
        {
            Assert.AreEqual(expected, layout.IsOffDeck(piece, new Vector2Int(x, y), 0));
        }

        // 같은 기물이라도 레벨이 다르면 창고에서 따로 묶는다
        [Test]
        public void IsSame_DifferentLevel_ReturnsFalse()
        {
            layout.AddToStorage(piece);
            layout.AddToStorage(piece);
            layout.TryUninstall(Place(new Vector2Int(2, 2), 2));

            Assert.IsTrue(layout.Storage[0].IsSame(layout.Storage[1]));
            Assert.IsFalse(layout.Storage[0].IsSame(layout.Storage[2]));
        }

        // 그 자리에 그 레벨로 기물을 놓는다
        private PlacedPart Place(Vector2Int cell, int level)
        {
            Assert.IsTrue(layout.TryRestore(piece, cell, 0, level));
            return layout.GetTopAt(cell);
        }

        // 종류와 성장형 규칙만 정한 기물을 만든다
        private static WagonPartData CreatePiece(EWagonPartKind kind)
        {
            WagonPartData data = ScriptableObject.CreateInstance<WagonPartData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("kind").intValue = (int)kind;
            serialized.FindProperty("rules").arraySize = 1;
            serialized.FindProperty("rules").GetArrayElementAtIndex(0).managedReferenceValue = new StatRule();
            serialized.FindProperty("rules").GetArrayElementAtIndex(0).FindPropertyRelative("growing").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }
    }
}
