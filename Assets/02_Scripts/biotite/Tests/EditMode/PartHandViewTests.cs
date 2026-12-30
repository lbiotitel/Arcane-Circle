using NUnit.Framework;
using UISystem;
using UnityEngine;

namespace RunSystem.Tests
{
    // 패에 든 카드의 부채꼴 자리 시험
    public class PartHandViewTests
    {
        private const float WIDTH = 740f;
        private const float SPACING = 10f;

        // 두 장까지는 곧게, 그 뒤로는 장수가 늘수록 더 휘다가 멈춘다
        [TestCase(1, 0f)]
        [TestCase(2, 0f)]
        [TestCase(4, 4f)]
        [TestCase(8, 12f)]
        [TestCase(20, 15f)]
        public void FindPlace_MoreCards_BendsMore(int count, float expected)
        {
            PartHandView.FindPlace(0, count, WIDTH, SPACING, out float angle);
            Assert.AreEqual(expected, angle, 0.01f);
        }

        // 카드가 많아도 패의 폭을 넘지 않고 좌우가 대칭이며 가운데가 솟는다
        [TestCase(3)]
        [TestCase(9)]
        [TestCase(30)]
        public void FindPlace_AnyCount_StaysInWidth(int count)
        {
            Vector2 first = PartHandView.FindPlace(0, count, WIDTH, SPACING, out float left);
            Vector2 middle = PartHandView.FindPlace(count / 2, count, WIDTH, SPACING, out _);
            Vector2 last = PartHandView.FindPlace(count - 1, count, WIDTH, SPACING, out float right);
            Assert.LessOrEqual(last.x, WIDTH * 0.5f);
            Assert.AreEqual(-first.x, last.x, 0.01f);
            Assert.AreEqual(-left, right, 0.01f);
            Assert.Greater(middle.y, first.y);
        }
    }
}
