using NUnit.Framework;
using UnityEngine;
using CastleSystem;

namespace Tests
{
    // 토지 확장권으로 땅 넓히기: 3×3에서 시작해 9×9에서 멈추고, 배치에 저장된다
    public class LandExpandTests
    {
        private const int GRID_WIDTH = 9;
        private const int GRID_HEIGHT = 11;
        private static readonly RectInt START_LAND = new RectInt(3, 4, 3, 3);

        private CastleLayout layout;

        // 본편과 같은 격자를 만든다
        [SetUp]
        public void SetUp()
        {
            layout = CreateLayout();
        }

        // 확장권이 없으면 넓히지 못한다
        [Test]
        public void TryExpand_NoTicket_ReturnsFalse()
        {
            Assert.IsFalse(layout.TryExpand(Vector2Int.right));
            Assert.AreEqual(START_LAND, layout.Board.Land);
        }

        // 고른 쪽으로 한 줄 늘고 땅 가운데가 반 칸 옮겨 간다
        [Test]
        public void TryExpand_Left_WidensOneLine()
        {
            Vector2 center = layout.Board.LandCenter;
            layout.AddLandTicket();
            Assert.IsTrue(layout.TryExpand(Vector2Int.left));
            Assert.AreEqual(new RectInt(2, 4, 4, 3), layout.Board.Land);
            Assert.IsTrue(layout.Board.IsDeck(new Vector2Int(2, 4)));
            Assert.AreEqual(center.x - 0.5f, layout.Board.LandCenter.x);
            Assert.AreEqual(0, layout.LandTickets);
        }

        // 세로로는 9칸까지만 넓어지고 확장권은 남는다
        [Test]
        public void TryExpand_ReachesLimit_KeepsTicket()
        {
            for (int i = 0; i < 7; i++) layout.AddLandTicket();
            for (int i = 0; i < 3; i++) Assert.IsTrue(layout.TryExpand(Vector2Int.up));
            for (int i = 0; i < 3; i++) Assert.IsTrue(layout.TryExpand(Vector2Int.down));
            Assert.IsFalse(layout.TryExpand(Vector2Int.up));
            Assert.IsFalse(layout.TryExpand(Vector2Int.down));
            Assert.AreEqual(1, layout.LandTickets);
        }

        // 네 방향으로 3줄씩 넓히면 9×9가 되고 더 넓힐 줄이 없다
        [Test]
        public void TryExpand_AllSides_FillsWall()
        {
            Vector2Int[] sides = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int i = 0; i < sides.Length * 3; i++)
            {
                layout.AddLandTicket();
                Assert.IsTrue(layout.TryExpand(sides[i % sides.Length]));
            }
            Assert.AreEqual(new RectInt(0, 1, 9, 9), layout.Board.Land);
            Assert.AreEqual(0, layout.Board.LinesLeft);
        }

        // 확장권은 성벽을 채울 줄 수보다 많이 쌓이지 않는다
        [Test]
        public void AddLandTicket_StopsAtRemainingLines()
        {
            int lines = layout.Board.LinesLeft;
            for (int i = 0; i < lines + 1; i++) layout.AddLandTicket();
            Assert.AreEqual(lines, layout.LandTickets);
        }

        // 넓힌 땅이 저장되고, 뒤집으면 좌우가 바뀐다
        [Test]
        public void Restore_KeepsLandAndMirrors()
        {
            layout.AddLandTicket();
            layout.TryExpand(Vector2Int.left);
            CastleSnapshot saved = new CastleSnapshot();
            saved.Capture(layout);
            saved = JsonUtility.FromJson<CastleSnapshot>(JsonUtility.ToJson(saved));
            CastleLayout normal = CreateLayout();
            CastleLayout mirrored = CreateLayout();
            saved.Restore(normal, new PieceData[0]);
            saved.Restore(mirrored, new PieceData[0], true);
            Assert.AreEqual(layout.Board.Land, normal.Board.Land);
            Assert.AreEqual(new RectInt(3, 4, 4, 3), mirrored.Board.Land);
        }

        // 3×3 땅의 조립 모델을 만든다
        private static CastleLayout CreateLayout()
        {
            return new CastleLayout(new Vector2Int(GRID_WIDTH, GRID_HEIGHT), START_LAND, new Vector2Int(4, 5), new EffectBank());
        }
    }
}
