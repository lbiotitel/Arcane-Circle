using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Items.Tests
{
    // BackpackGrid 놓기·겹침·회전·스택·빼기·옮기기 규칙 검증
    public class BackpackGridTests
    {
        private static readonly Vector2Int[] T_SHAPE = { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(1, 1) };   // ▢▢▢ / ·▢·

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
            int left = grid.TryPlace(ear, 1, Vector2Int.zero, 0);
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
            Assert.IsFalse(grid.CanPlace(axe, new Vector2Int(x, y), 0));
            Assert.AreEqual(1, grid.TryPlace(axe, 1, new Vector2Int(x, y), 0));
        }

        // 다른 물건과 겹치면 놓을 수 없다
        [Test]
        public void CanPlace_Overlap_ReturnsFalse()
        {
            grid.TryPlace(CreateLoot(2, 2, 1), 1, Vector2Int.zero, 0);
            Assert.IsFalse(grid.CanPlace(CreateLoot(1, 1, 1), new Vector2Int(1, 1), 0));
            Assert.IsTrue(grid.CanPlace(CreateLoot(1, 1, 1), new Vector2Int(2, 0), 0));
        }

        // 2×1을 회전해서 놓으면 1×2 칸을 차지한다
        [Test]
        public void TryPlace_Rotated_OccupiesSwappedSize()
        {
            LootData dagger = CreateLoot(2, 1, 1);
            grid.TryPlace(dagger, 1, Vector2Int.zero, 1);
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
            grid.TryPlace(ear, 3, Vector2Int.zero, 0);
            int left = grid.TryPlace(ear, 4, Vector2Int.zero, 0);
            Assert.AreEqual(2, left);
            Assert.AreEqual(5, grid.GetAt(Vector2Int.zero).Count);
            Assert.AreEqual(1, grid.Items.Count);
        }

        // 새 자리에 최대 스택보다 많이 놓으면 최대 스택만 들어가고 나머지를 돌려준다
        [Test]
        public void TryPlace_MoreThanMaxOnEmpty_PlacesMaxOnly()
        {
            LootData ear = CreateLoot(1, 1, 3);
            Assert.AreEqual(2, grid.TryPlace(ear, 5, Vector2Int.zero, 0));
            Assert.AreEqual(3, grid.GetAt(Vector2Int.zero).Count);
        }

        // 다른 전리품 위에는 합쳐지지 않고 그대로 남는다
        [Test]
        public void TryPlace_DifferentLootOnItem_DoesNotStack()
        {
            LootData ear = CreateLoot(1, 1, 5);
            grid.TryPlace(ear, 1, Vector2Int.zero, 0);
            int left = grid.TryPlace(CreateLoot(1, 1, 5), 2, Vector2Int.zero, 0);
            Assert.AreEqual(2, left);
            Assert.AreEqual(ear, grid.GetAt(Vector2Int.zero).Loot);
            Assert.AreEqual(1, grid.GetAt(Vector2Int.zero).Count);
        }

        // 개수를 빼면 줄고, 0이 되면 칸이 비워진다
        [Test]
        public void Remove_ToZero_ClearsCell()
        {
            LootData ear = CreateLoot(1, 1, 5);
            grid.TryPlace(ear, 3, Vector2Int.zero, 0);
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
            grid.TryPlace(CreateLoot(2, 1, 1), 1, Vector2Int.zero, 0);
            BackpackItem item = grid.GetAt(Vector2Int.zero);
            Assert.IsTrue(grid.TryMove(item, new Vector2Int(1, 0), 1));
            Assert.AreEqual(new Vector2Int(1, 0), item.Position);
            Assert.AreEqual(item, grid.GetAt(new Vector2Int(1, 1)));
            Assert.IsNull(grid.GetAt(Vector2Int.zero));
        }

        // 다른 물건과 겹치는 곳으로는 옮길 수 없고 자리는 그대로다
        [Test]
        public void TryMove_OverlapOther_ReturnsFalse()
        {
            grid.TryPlace(CreateLoot(1, 1, 1), 1, Vector2Int.zero, 0);
            grid.TryPlace(CreateLoot(1, 1, 1), 1, new Vector2Int(1, 0), 0);
            BackpackItem item = grid.GetAt(Vector2Int.zero);
            Assert.IsFalse(grid.TryMove(item, new Vector2Int(1, 0), 0));
            Assert.AreEqual(Vector2Int.zero, item.Position);
        }

        // 놓기·옮기기·빼기로 내용이 바뀌면 OnChanged가 울린다
        [Test]
        public void Changes_RaiseOnChanged()
        {
            int changed = 0;
            grid.OnChanged += () => changed++;
            LootData ear = CreateLoot(1, 1, 5);
            grid.TryPlace(ear, 1, Vector2Int.zero, 0);
            BackpackItem item = grid.GetAt(Vector2Int.zero);
            grid.TryMove(item, new Vector2Int(2, 2), 0);
            grid.Remove(item, 1);
            grid.TryPlace(ear, 1, new Vector2Int(9, 9), 0);   // 실패는 울리지 않는다
            Assert.AreEqual(3, changed);
        }

        // 전리품별 총개수를 여러 자리에 걸쳐 합산한다
        [Test]
        public void CountAll_SumsAcrossItems()
        {
            LootData ear = CreateLoot(1, 1, 2);
            LootData tusk = CreateLoot(1, 2, 1);
            grid.TryPlace(ear, 2, Vector2Int.zero, 0);
            grid.TryPlace(ear, 1, new Vector2Int(1, 0), 0);
            grid.TryPlace(tusk, 1, new Vector2Int(3, 0), 0);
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
            Assert.IsTrue(grid.CanPlace(axe, Vector2Int.zero, 0));
            Assert.IsFalse(grid.CanPlace(axe, new Vector2Int(1, 0), 0));
        }

        // 열린 칸 수는 0~전체 칸 수로 맞춘다
        [TestCase(-3, 0)]
        [TestCase(99, 12)]
        public void SetUnlockedCount_ClampsToGrid(int count, int expected)
        {
            grid.SetUnlockedCount(count);
            Assert.AreEqual(expected, grid.UnlockedCount);
        }

        // T자 모양의 빈 모서리에는 다른 전리품을 끼워 넣을 수 있고, 채워진 칸에는 못 넣는다
        [Test]
        public void CanPlace_TShape_InterlocksAtEmptyCorner()
        {
            LootData banner = CreateShapedLoot(1, T_SHAPE);
            grid.TryPlace(banner, 1, Vector2Int.zero, 0);

            Assert.IsTrue(grid.CanPlace(CreateLoot(1, 1, 1), new Vector2Int(0, 1), 0));
            Assert.IsFalse(grid.CanPlace(CreateLoot(1, 1, 1), new Vector2Int(1, 1), 0));
        }

        // 모양의 빈 모서리 칸은 그 자리로 찾지 않는다
        [Test]
        public void GetAt_EmptyCornerOfShape_ReturnsNull()
        {
            grid.TryPlace(CreateShapedLoot(1, T_SHAPE), 1, Vector2Int.zero, 0);

            Assert.IsNull(grid.GetAt(new Vector2Int(0, 1)));
            Assert.AreSame(grid.Items[0], grid.GetAt(new Vector2Int(1, 1)));
        }

        // T자를 시계 방향으로 한 번 돌리면 세로 막대 왼쪽 가운데에 돌기가 붙은 모양(2×3)이 된다
        [Test]
        public void TryPlace_RotatedTShape_OccupiesRotatedCells()
        {
            grid.TryPlace(CreateShapedLoot(1, T_SHAPE), 1, Vector2Int.zero, 1);
            BackpackItem item = grid.Items[0];

            Assert.AreEqual(new Vector2Int(2, 3), item.Size);
            Assert.AreSame(item, grid.GetAt(new Vector2Int(0, 1)));
            Assert.IsNull(grid.GetAt(new Vector2Int(0, 0)));
            Assert.AreSame(item, grid.GetAt(new Vector2Int(1, 2)));
        }

        // 네 번 돌리면 처음 모양으로 돌아온다
        [Test]
        public void GetCells_FourRotations_ReturnsOriginal()
        {
            LootData banner = CreateShapedLoot(1, T_SHAPE);

            CollectionAssert.AreEquivalent(banner.GetCells(0), banner.GetCells(4));
        }

        // 모양의 칸 하나라도 잠긴 칸에 걸치면 놓을 수 없다
        [Test]
        public void CanPlace_ShapeCellOnLockedCell_ReturnsFalse()
        {
            grid.SetUnlockedCount(6);   // 4칸 너비: 윗줄 4칸 + 둘째 줄 2칸
            LootData banner = CreateShapedLoot(1, T_SHAPE);

            Assert.IsTrue(grid.CanPlace(banner, Vector2Int.zero, 0));    // 둘째 줄은 (1,1)만 차지
            Assert.IsFalse(grid.CanPlace(banner, Vector2Int.zero, 2));   // 뒤집으면 둘째 줄 (2,1)까지 차지
        }

        /// <summary>직사각형 모양과 최대 스택을 정한 테스트용 전리품을 만든다.</summary>
        /// <param name="width">가로 칸</param>
        /// <param name="height">세로 칸</param>
        /// <param name="maxStack">최대 스택</param>
        /// <returns>전리품</returns>
        private LootData CreateLoot(int width, int height, int maxStack)
        {
            List<Vector2Int> cells = new List<Vector2Int>();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++) cells.Add(new Vector2Int(x, y));
            }
            return CreateShapedLoot(maxStack, cells.ToArray());
        }

        /// <summary>칸 목록 모양과 최대 스택을 정한 테스트용 전리품을 만든다.</summary>
        /// <param name="maxStack">최대 스택</param>
        /// <param name="cells">차지하는 칸 (왼쪽 위 기준, y는 아래로)</param>
        /// <returns>전리품</returns>
        private LootData CreateShapedLoot(int maxStack, params Vector2Int[] cells)
        {
            LootData loot = ScriptableObject.CreateInstance<LootData>();
            SerializedObject so = new SerializedObject(loot);
            SerializedProperty shape = so.FindProperty("shape");
            shape.arraySize = cells.Length;
            for (int i = 0; i < cells.Length; i++) shape.GetArrayElementAtIndex(i).vector2IntValue = cells[i];
            so.FindProperty("maxStack").intValue = maxStack;
            so.ApplyModifiedPropertiesWithoutUndo();
            created.Add(loot);
            return loot;
        }
    }
}
