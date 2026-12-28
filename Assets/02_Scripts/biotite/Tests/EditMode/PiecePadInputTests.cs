using NUnit.Framework;
using UISystem;
using UnityEngine;

namespace RunSystem.Tests
{
    // 패드로 상점·창고 블록 옮겨 다니기
    public class PiecePadInputTests
    {
        private static readonly Vector2[] shelf = { new Vector2(0f, 200f), new Vector2(100f, 200f), new Vector2(0f, 100f), new Vector2(100f, 100f), new Vector2(50f, 0f) };   // 상점 진열 (2칸씩 두 줄, 마지막은 가운데)

        // 누른 방향의 가장 가까운 블록으로 가고, 그쪽에 없으면 그대로 있는다
        [TestCase(0, 1, 0, 1)]
        [TestCase(0, 0, -1, 2)]
        [TestCase(3, 0, 1, 1)]
        [TestCase(2, 0, -1, 4)]
        [TestCase(3, -1, 0, 2)]
        [TestCase(0, -1, 0, -1)]
        [TestCase(1, 0, 1, -1)]
        public void FindNext_PicksNearestInDirection(int current, int x, int y, int expected)
        {
            Assert.AreEqual(expected, PiecePadInput.FindNext(shelf, current, new Vector2Int(x, y)));
        }

        // 고른 블록이 없으면 찾지 않는다
        [Test]
        public void FindNext_NoCurrent_ReturnsNone()
        {
            Assert.AreEqual(-1, PiecePadInput.FindNext(shelf, -1, Vector2Int.right));
        }
    }
}
