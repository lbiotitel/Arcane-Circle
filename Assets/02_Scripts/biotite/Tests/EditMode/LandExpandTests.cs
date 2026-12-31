using NUnit.Framework;
using UnityEngine;
using CastleSystem;
using RunStates;

namespace Tests
{
    // 땅 넓히기: 3×3에서 시작해 9×9에서 멈추고, 배치에 저장된다
    public class LandExpandTests
    {
        private const int GRID_WIDTH = 9;
        private const int GRID_HEIGHT = 11;
        private const int FULL_ROUND = 9;   // 땅이 다 넓어지는 판
        private static readonly RectInt START_LAND = new RectInt(3, 4, 3, 3);
        private static readonly RectInt FULL_LAND = new RectInt(0, 1, 9, 9);

        private CastleLayout layout;

        // 본편과 같은 격자를 만든다
        [SetUp]
        public void SetUp()
        {
            layout = CreateLayout();
        }

        // 한 번에 상하좌우로 한 줄씩 넓어지고 가운데는 그대로다
        [Test]
        public void GrowLand_WidensEverySide()
        {
            Vector2 center = layout.Board.LandCenter;
            layout.GrowLand();
            Assert.AreEqual(new RectInt(2, 3, 5, 5), layout.Board.Land);
            Assert.IsTrue(layout.Board.IsDeck(new Vector2Int(2, 3)));
            Assert.AreEqual(center, layout.Board.LandCenter);
        }

        // 3판마다 넓어져 9판에 9×9가 되고, 그 뒤로는 넓어지지 않는다
        [Test]
        public void GrowLand_EveryThirdRound_FillsWallAtNinth()
        {
            for (int round = 1; round <= FULL_ROUND; round++) if (PrepState.IsLandRound(round)) layout.GrowLand();
            Assert.AreEqual(FULL_LAND, layout.Board.Land);
            Assert.IsFalse(PrepState.IsLandRound(FULL_ROUND + 3));
            layout.GrowLand();
            Assert.AreEqual(FULL_LAND, layout.Board.Land);
        }

        // 넓힌 땅이 저장되고, 뒤집으면 좌우가 바뀐다
        [Test]
        public void Restore_KeepsLandAndMirrors()
        {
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
