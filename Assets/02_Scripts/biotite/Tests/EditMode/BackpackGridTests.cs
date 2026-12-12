using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Items.Tests
{
    // BackpackGrid 놓기·겹침·회전·스택·빼기·옮기기 규칙 검증
    public class BackpackGridTests
    {
        private BackpackGrid grid;
        private readonly List<Object> created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            grid = new BackpackGrid(4, 3);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in created) Object.DestroyImmediate(obj);
            created.Clear();
        }

        // 빈 가방에 1×1을 (0,0)에 놓으면 다 들어가고 그 칸을 차지한다
        [Test]
        public void TryPlace_EmptyCell_PlacesAndOccupies()
        {
            LootData ear = CreateLoot(1, 1, 5);
            int left = grid.TryPlace(ear, 1, Vector2Int.zero, false);
            Assert.AreEqual(0, left);
            Assert.AreEqual(ear, grid.GetAt(Vector2Int.zero).Loot);
            Assert.IsNull(grid.GetAt(new Vector2Int(1, 0)));
        }

        // 가방 밖으로 나가면 놓을 수 없다
        [TestCase(3, 0)]
        [TestCase(-1, 0)]
        [TestCase(0, 2)]
        public void CanPlace_OutOfBounds_ReturnsFalse(int x, int y)
        {
            LootData axe = CreateLoot(2, 2, 1);
            Assert.IsFalse(grid.CanPlace(axe, new Vector2Int(x, y), false));
            Assert.AreEqual(1, grid.TryPlace(axe, 1, new Vector2Int(x, y), false));
        }

        // 다른 물건과 겹치면 놓을 수 없다
        [Test]
        public void CanPlace_Overlap_ReturnsFalse()
        {
            grid.TryPlace(CreateLoot(2, 2, 1), 1, Vector2Int.zero, false);
            Assert.IsFalse(grid.CanPlace(CreateLoot(1, 1, 1), new Vector2Int(1, 1), false));
            Assert.IsTrue(grid.CanPlace(CreateLoot(1, 1, 1), new Vector2Int(2, 0), false));
        }

        // 2×1을 회전해서 놓으면 1×2 칸을 차지한다
        [Test]
        public void TryPlace_Rotated_OccupiesSwappedSize()
        {
            LootData dagger = CreateLoot(2, 1, 1);
            grid.TryPlace(dagger, 1, Vector2Int.zero, true);
            BackpackItem item = grid.GetAt(new Vector2Int(0, 1));
            Assert.IsNotNull(item);
            Assert.AreEqual(new Vector2Int(1, 2), item.Size);
            Assert.IsNull(grid.GetAt(new Vector2Int(1, 0)));
        }

        // 같은 전리품을 그 칸에 놓으면 최대 스택까지 합치고 남은 개수를 돌려준다
        [Test]
        public void TryPlace_SameLootOnItem_StacksUpToMax()
        {
            LootData ear = CreateLoot(1, 1, 5);
            grid.TryPlace(ear, 3, Vector2Int.zero, false);
            int left = grid.TryPlace(ear, 4, Vector2Int.zero, false);
            Assert.AreEqual(2, left);
            Assert.AreEqual(5, grid.GetAt(Vector2Int.zero).Count);
            Assert.AreEqual(1, grid.Items.Count);
        }

        // 새 자리에 최대 스택보다 많이 놓으면 최대 스택만 들어가고 나머지를 돌려준다
        [Test]
        public void TryPlace_MoreThanMaxOnEmpty_PlacesMaxOnly()
        {
            LootData ear = CreateLoot(1, 1, 3);
            Assert.AreEqual(2, grid.TryPlace(ear, 5, Vector2Int.zero, false));
            Assert.AreEqual(3, grid.GetAt(Vector2Int.zero).Count);
        }

        // 다른 전리품 위에는 합쳐지지 않고 그대로 남는다
        [Test]
        public void TryPlace_DifferentLootOnItem_DoesNotStack()
        {
            LootData ear = CreateLoot(1, 1, 5);
            grid.TryPlace(ear, 1, Vector2Int.zero, false);
            int left = grid.TryPlace(CreateLoot(1, 1, 5), 2, Vector2Int.zero, false);
            Assert.AreEqual(2, left);
            Assert.AreEqual(ear, grid.GetAt(Vector2Int.zero).Loot);
            Assert.AreEqual(1, grid.GetAt(Vector2Int.zero).Count);
        }

        // 개수를 빼면 줄고, 0이 되면 칸이 비워진다
        [Test]
        public void Remove_ToZero_ClearsCell()
        {
            LootData ear = CreateLoot(1, 1, 5);
            grid.TryPlace(ear, 3, Vector2Int.zero, false);
            BackpackItem item = grid.GetAt(Vector2Int.zero);
            grid.Remove(item, 2);
            Assert.AreEqual(1, item.Count);
            grid.Remove(item, 1);
            Assert.IsNull(grid.GetAt(Vector2Int.zero));
            Assert.AreEqual(0, grid.Items.Count);
        }

        // 자기 자리와 겹쳐도 옮길 수 있고, 옮기면서 회전할 수 있다
        [Test]
        public void TryMove_OverlapSelfAndRotate_Moves()
        {
            grid.TryPlace(CreateLoot(2, 1, 1), 1, Vector2Int.zero, false);
            BackpackItem item = grid.GetAt(Vector2Int.zero);
            Assert.IsTrue(grid.TryMove(item, new Vector2Int(1, 0), true));
            Assert.AreEqual(new Vector2Int(1, 0), item.Position);
            Assert.AreEqual(item, grid.GetAt(new Vector2Int(1, 1)));
            Assert.IsNull(grid.GetAt(Vector2Int.zero));
        }

        // 다른 물건과 겹치는 곳으로는 옮길 수 없고 자리는 그대로다
        [Test]
        public void TryMove_OverlapOther_ReturnsFalse()
        {
            grid.TryPlace(CreateLoot(1, 1, 1), 1, Vector2Int.zero, false);
            grid.TryPlace(CreateLoot(1, 1, 1), 1, new Vector2Int(1, 0), false);
            BackpackItem item = grid.GetAt(Vector2Int.zero);
            Assert.IsFalse(grid.TryMove(item, new Vector2Int(1, 0), false));
            Assert.AreEqual(Vector2Int.zero, item.Position);
        }

        // 놓기·옮기기·빼기로 내용이 바뀌면 OnChanged가 울린다
        [Test]
        public void Changes_RaiseOnChanged()
        {
            int changed = 0;
            grid.OnChanged += () => changed++;
            LootData ear = CreateLoot(1, 1, 5);
            grid.TryPlace(ear, 1, Vector2Int.zero, false);
            BackpackItem item = grid.GetAt(Vector2Int.zero);
            grid.TryMove(item, new Vector2Int(2, 2), false);
            grid.Remove(item, 1);
            grid.TryPlace(ear, 1, new Vector2Int(9, 9), false);   // 실패는 울리지 않는다
            Assert.AreEqual(3, changed);
        }

        // 전리품별 총개수를 여러 자리에 걸쳐 합산한다
        [Test]
        public void CountAll_SumsAcrossItems()
        {
            LootData ear = CreateLoot(1, 1, 2);
            LootData tusk = CreateLoot(1, 2, 1);
            grid.TryPlace(ear, 2, Vector2Int.zero, false);
            grid.TryPlace(ear, 1, new Vector2Int(1, 0), false);
            grid.TryPlace(tusk, 1, new Vector2Int(3, 0), false);
            Dictionary<LootData, int> counts = grid.CountAll();
            Assert.AreEqual(3, counts[ear]);
            Assert.AreEqual(1, counts[tusk]);
        }

        // 열린 칸 수를 정하면 윗줄부터 왼→오 순서로 열린다
        [Test]
        public void SetUnlockedCount_OpensFromTopRow()
        {
            grid.SetUnlockedCount(6);
            Assert.IsTrue(grid.IsUnlocked(new Vector2Int(3, 0)));
            Assert.IsTrue(grid.IsUnlocked(new Vector2Int(1, 1)));
            Assert.IsFalse(grid.IsUnlocked(new Vector2Int(2, 1)));
            Assert.AreEqual(6, grid.UnlockedCount);
        }

        // 잠긴 칸에 한 칸이라도 걸치면 놓을 수 없다
        [Test]
        public void CanPlace_OverLockedCell_ReturnsFalse()
        {
            grid.SetUnlockedCount(6);   // 4칸 너비: 윗줄 4칸 + 둘째 줄 2칸
            LootData axe = CreateLoot(2, 2, 1);
            Assert.IsTrue(grid.CanPlace(axe, Vector2Int.zero, false));
            Assert.IsFalse(grid.CanPlace(axe, new Vector2Int(1, 0), false));
        }

        // 열린 칸 수는 0~전체 칸 수로 맞춘다
        [TestCase(-3, 0)]
        [TestCase(99, 12)]
        public void SetUnlockedCount_ClampsToGrid(int count, int expected)
        {
            grid.SetUnlockedCount(count);
            Assert.AreEqual(expected, grid.UnlockedCount);
        }

        /// <summary>크기와 최대 스택을 정한 테스트용 전리품을 만든다.</summary>
        /// <param name="width">가로 칸</param>
        /// <param name="height">세로 칸</param>
        /// <param name="maxStack">최대 스택</param>
        /// <returns>전리품</returns>
        private LootData CreateLoot(int width, int height, int maxStack)
        {
            LootData loot = ScriptableObject.CreateInstance<LootData>();
            SerializedObject so = new SerializedObject(loot);
            so.FindProperty("size").vector2IntValue = new Vector2Int(width, height);
            so.FindProperty("maxStack").intValue = maxStack;
            so.ApplyModifiedPropertiesWithoutUndo();
            created.Add(loot);
            return loot;
        }
    }
}
