using NUnit.Framework;
using UISystem;
using UnityEngine;

namespace RunSystem.Tests
{
    // 툴팁이 가리키는 것 옆에 놓이고 별 범위를 가리지 않는지 시험
    public class TooltipPlacerTests
    {
        private static readonly Rect screen = new Rect(-960f, -540f, 1920f, 1080f);
        private static readonly Vector2 body = new Vector2(480f, 600f);
        private static readonly Vector2 unitBox = new Vector2(548f, 700f);   // 막사의 병사 상자
        private static readonly Vector2 piece = new Vector2(100f, 100f);     // 가리키는 기물 크기
        private static readonly Vector2 starArea = new Vector2(300f, 300f);  // 기물과 별 칸을 합친 크기

        // 기물이 어디 있든 툴팁이 별 범위를 가리지 않고 화면 안에 든다
        [Test]
        public void Find_AnyPlace_KeepsStarsVisible([Values(-700f, -350f, 0f, 350f, 700f)] float x, [Values(-250f, 0f, 250f)] float y, [Values(true, false)] bool isBarracks)
        {
            Vector2 side = isBarracks ? unitBox : Vector2.zero;
            Rect kept = Around(x, y, starArea);
            TooltipSpot spot = TooltipPlacer.Find(screen, body, side, Around(x, y, piece), kept);
            Assert.AreEqual(0f, spot.GetCover(body, side, kept));
            AssertInScreen(spot, body, side);
        }

        // 오른쪽에 자리가 있으면 오른쪽, 없으면 왼쪽에 붙인다
        [TestCase(0f, false)]
        [TestCase(700f, true)]
        public void Find_NoSide_PrefersRight(float x, bool isLeft)
        {
            Rect kept = Around(x, 0f, starArea);
            TooltipSpot spot = TooltipPlacer.Find(screen, body, Vector2.zero, Around(x, 0f, piece), kept);
            Assert.AreEqual(isLeft, spot.Corner.x + body.x <= kept.xMin);
            Assert.AreEqual(!isLeft, spot.Corner.x >= kept.xMax);
        }

        // 화면 가운데 막사는 기물 상자와 병사 상자를 별 범위 양옆으로 나눈다
        [Test]
        public void Find_BarracksInMiddle_SplitsBoxes()
        {
            Rect kept = Around(0f, 0f, starArea);
            TooltipSpot spot = TooltipPlacer.Find(screen, body, unitBox, Around(0f, 0f, piece), kept);
            Assert.GreaterOrEqual(spot.Corner.x, kept.xMax);
            Assert.IsTrue(spot.IsSideLeft);
            Assert.LessOrEqual(spot.Corner.x - spot.SideShift, kept.xMin);
        }

        // 패의 카드는 화면 폭 전체를 비울 범위로 받아 카드 위쪽에 뜬다
        [Test]
        public void Find_HandCard_OpensAbove()
        {
            Rect hand = new Rect(screen.xMin, screen.yMin, screen.width, 280f);
            TooltipSpot spot = TooltipPlacer.Find(screen, body, unitBox, HandCard(), hand);
            Assert.AreEqual(0f, spot.GetCover(body, unitBox, hand));
        }

        // 패 위에 다 안 들어가는 긴 툴팁도 가리키는 카드는 가리지 않는다
        [Test]
        public void Find_TallOverHand_KeepsPointedCard()
        {
            Vector2 tall = new Vector2(body.x, 1040f);
            Rect hand = new Rect(screen.xMin, screen.yMin, screen.width, 280f);
            TooltipSpot spot = TooltipPlacer.Find(screen, tall, unitBox, HandCard(), hand);
            Assert.AreEqual(0f, spot.GetCover(tall, unitBox, HandCard()));
            AssertInScreen(spot, tall, unitBox);
        }

        // 화면보다 긴 툴팁은 이름이 있는 위쪽을 보인다
        [Test]
        public void Find_TallerThanScreen_ShowsTop()
        {
            Vector2 tall = new Vector2(body.x, 1400f);
            TooltipSpot spot = TooltipPlacer.Find(screen, tall, Vector2.zero, Around(0f, 0f, piece), Around(0f, 0f, starArea));
            Assert.AreEqual(screen.yMax - TooltipPlacer.MARGIN, spot.Corner.y + tall.y, 0.01f);
        }

        // 가운데가 정해진 사각형을 만든다
        private static Rect Around(float x, float y, Vector2 size)
        {
            return new Rect(new Vector2(x, y) - size * 0.5f, size);
        }

        // 패 가운데에서 들어 올린 카드 자리를 만든다
        private static Rect HandCard()
        {
            return new Rect(-100f, screen.yMin, 200f, 270f);
        }

        // 본체와 옆 상자가 모두 화면 안에 있는지 확인한다
        private static void AssertInScreen(TooltipSpot spot, Vector2 size, Vector2 side)
        {
            float left = spot.IsSideLeft ? spot.Corner.x - spot.SideShift - side.x : spot.Corner.x;
            float right = spot.IsSideLeft ? spot.Corner.x + size.x : spot.Corner.x + size.x + spot.SideShift + side.x;
            float top = spot.Corner.y + size.y;
            Assert.GreaterOrEqual(left, screen.xMin);
            Assert.LessOrEqual(right, screen.xMax);
            Assert.LessOrEqual(top, screen.yMax);
            Assert.GreaterOrEqual(top - Mathf.Max(size.y, side.y), screen.yMin);
        }
    }
}
