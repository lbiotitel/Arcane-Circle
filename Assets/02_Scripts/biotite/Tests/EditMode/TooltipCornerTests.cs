using NUnit.Framework;
using UISystem;
using UnityEngine;

namespace RunSystem.Tests
{
    // 툴팁이 가리키는 것을 피해 놓이는지 시험
    public class TooltipCornerTests
    {
        private static readonly Rect screen = new Rect(-960f, -540f, 1920f, 1080f);
        private static readonly Vector2 body = new Vector2(480f, 400f);
        private static readonly Vector2 side = new Vector2(200f, 500f);
        private static readonly Vector2 pointed = new Vector2(120f, 120f);   // 가리키는 기물 크기

        // 가리키는 것이 왼쪽 아래와 겹칠 때만 오른쪽으로 옮긴다
        [TestCase(-700f, -100f, true)]
        [TestCase(-250f, -100f, true)]
        [TestCase(0f, -100f, false)]
        [TestCase(-700f, 400f, false)]
        [TestCase(600f, -100f, false)]
        public void Find_PointedPiece_NeverCovered(float x, float y, bool expected)
        {
            Rect avoided = new Rect(new Vector2(x, y), pointed);
            Vector2 corner = TooltipCorner.Find(screen, body, side, avoided, out bool isRight);
            Assert.AreEqual(expected, isRight);
            float left = isRight ? corner.x - side.x : corner.x;   // 오른쪽에 놓이면 옆 상자가 왼쪽에 붙는다
            Rect tooltip = new Rect(left, corner.y + body.y - side.y, body.x + side.x, side.y);
            Assert.IsFalse(tooltip.Overlaps(avoided));
            Assert.GreaterOrEqual(tooltip.xMin, screen.xMin);
            Assert.LessOrEqual(tooltip.xMax, screen.xMax);
        }
    }
}
