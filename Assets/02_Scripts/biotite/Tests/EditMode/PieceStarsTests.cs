using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace RunSystem.Tests
{
    // 기물에 그린 별 칸의 회전·뒤집기·판정 검증
    public class PieceStarsTests
    {
        private const string PIECE_ID = "star_piece";

        private readonly List<Object> created = new List<Object>();
        private WagonLayout layout;

        // 빈 3×3 차대를 만든다
        [SetUp]
        public void SetUp()
        {
            layout = NewLayout();
        }

        // 만든 기물을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 위와 왼쪽에 그린 별은 90° 돌릴 때마다 기물과 함께 돈다
        [TestCase(0, 0, -1, -1, 0)]
        [TestCase(1, 1, 0, 0, -1)]
        [TestCase(2, 0, 1, 1, 0)]
        [TestCase(3, -1, 0, 0, 1)]
        public void GetStars_Rotated_TurnsWithPiece(int rotation, int topX, int topY, int leftX, int leftY)
        {
            WagonPartData piece = Piece(new[] { Vector2Int.zero }, Vector2Int.down, Vector2Int.left);
            CollectionAssert.AreEqual(new[] { new Vector2Int(topX, topY), new Vector2Int(leftX, leftY) }, piece.GetStars(rotation, false));
        }

        // 두 칸 기물의 별은 돌려도 같은 몸 칸 옆에 남는다
        [Test]
        public void GetStars_LongPiece_KeepsSideOfSameCell()
        {
            WagonPartData piece = Piece(new[] { Vector2Int.zero, Vector2Int.up }, new Vector2Int(1, 1));
            CollectionAssert.AreEqual(new[] { new Vector2Int(0, 1) }, piece.GetStars(1, false));
        }

        // 모양이 0에서 시작하지 않아도 별은 몸과 같은 만큼 옮겨진다
        [Test]
        public void GetStars_ShapeOffset_MovesWithShape()
        {
            WagonPartData piece = Piece(new[] { Vector2Int.one }, new Vector2Int(2, 1));
            CollectionAssert.AreEqual(new[] { Vector2Int.right }, piece.GetStars(0, false));
        }

        // 뒤집은 별은 돌린 단계마다 원래 별의 좌우 거울이다
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void GetStars_Mirrored_FlipsLeftAndRight(int rotation)
        {
            WagonPartData piece = Piece(new[] { Vector2Int.zero, Vector2Int.up, new Vector2Int(1, 1) }, Vector2Int.left, new Vector2Int(1, 0));
            int width = piece.GetSize(rotation).x;
            List<Vector2Int> expected = new List<Vector2Int>();
            foreach (Vector2Int star in piece.GetStars(rotation, false)) expected.Add(new Vector2Int(width - 1 - star.x, star.y));
            CollectionAssert.AreEquivalent(expected, piece.GetStars(piece.GetMirroredRotation(rotation), true));
        }

        // 별 칸에 놓인 기물만 범위 안이고 맞닿기만 한 기물은 아니다
        [Test]
        public void IsInArea_Star_IgnoresTouchingWithoutStar()
        {
            PlacedPart giver = Place(Piece(new[] { Vector2Int.zero }, Vector2Int.right), 3, 3);
            PlacedPart starred = Place(Piece(new[] { Vector2Int.zero }), 4, 3);
            PlacedPart touching = Place(Piece(new[] { Vector2Int.zero }), 2, 3);
            Assert.IsTrue(layout.Board.IsInArea(giver, starred, ENeighborArea.Star));
            Assert.IsFalse(layout.Board.IsInArea(giver, touching, ENeighborArea.Star));
            Assert.IsFalse(layout.Board.IsInArea(giver, giver, ENeighborArea.Star));
        }

        // 별 두 개를 함께 덮은 큰 기물도 하나로 센다
        [Test]
        public void CountStarred_PieceOnTwoStars_CountsOnce()
        {
            PlacedPart giver = Place(Piece(new[] { Vector2Int.zero }, Vector2Int.right, new Vector2Int(1, 1)), 3, 2);
            Place(Piece(new[] { Vector2Int.zero, Vector2Int.up }), 4, 2);
            Assert.AreEqual(1, layout.Board.CountStarred(giver));
        }

        // 뒤집어 놓은 기물은 배치를 저장했다 불러도 뒤집힌 채이고, 다시 뒤집으면 돌아온다
        [Test]
        public void Restore_Mirrored_KeepsFlippedStars()
        {
            WagonPartData piece = Piece(new[] { Vector2Int.zero }, Vector2Int.left);
            Place(piece, 2, 3);
            WagonLayout flipped = Reload(layout, piece, true);
            WagonLayout loaded = Reload(flipped, piece, false);
            WagonLayout back = Reload(loaded, piece, true);
            CollectionAssert.AreEqual(new[] { Vector2Int.right }, flipped.Placed[0].Stars);
            CollectionAssert.AreEqual(new[] { Vector2Int.right }, loaded.Placed[0].Stars);
            CollectionAssert.AreEqual(new[] { Vector2Int.left }, back.Placed[0].Stars);
        }

        // 별을 보는 모든 기물 에셋에는 별이 있고, 별은 겹치거나 자기 몸 위에 있지 않다
        [Test]
        public void Assets_StarPieces_HaveValidStars()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData"))
            {
                WagonPartData piece = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                IReadOnlyList<Vector2Int> stars = piece.GetStars(0, false);
                if (UsesStar(piece)) CollectionAssert.IsNotEmpty(stars, piece.name);
                CollectionAssert.AllItemsAreUnique(stars, piece.name);
                foreach (Vector2Int cell in piece.GetCells(0)) CollectionAssert.DoesNotContain(stars, cell, piece.name);
            }
        }

        // 한 칸 기물의 상하좌우 별을 만든다
        internal static List<Vector2Int> Cross()
        {
            return new List<Vector2Int> { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        }

        // 패시브나 능력의 범위가 별 칸인지 본다
        internal static bool UsesStar(WagonPartData piece)
        {
            foreach (PassiveAbility passive in piece.Passives) if (passive.Area == ENeighborArea.Star) return true;
            foreach (TriggerAbility ability in piece.Abilities) if (ability.TriggerArea == ENeighborArea.Star || ability.TargetArea == ENeighborArea.Star) return true;
            return false;
        }

        // 배치를 JSON으로 저장했다가 새 차대에 다시 놓는다
        private static WagonLayout Reload(WagonLayout source, WagonPartData piece, bool isMirrored)
        {
            WagonSnapshot saved = new WagonSnapshot();
            saved.Capture(source);
            WagonLayout target = NewLayout();
            WagonSnapshot loaded = JsonUtility.FromJson<WagonSnapshot>(JsonUtility.ToJson(saved));
            Assert.AreEqual(0, loaded.Restore(target, new[] { piece }, isMirrored));
            return target;
        }

        // 빈 3×3 차대를 만든다
        private static WagonLayout NewLayout()
        {
            return new WagonLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), new EffectBank());
        }

        // 그 모양과 별을 가진 기물을 만든다
        private WagonPartData Piece(Vector2Int[] shape, params Vector2Int[] stars)
        {
            WagonPartData data = ScriptableObject.CreateInstance<WagonPartData>();
            created.Add(data);
            SetField(data, "id", PIECE_ID);
            SetField(data, "kind", EWagonPartKind.Turret);
            SetField(data, "shape", new List<Vector2Int>(shape));
            SetField(data, "stars", new List<Vector2Int>(stars));
            return data;
        }

        // 기물을 그 칸에 놓는다
        private PlacedPart Place(WagonPartData data, int x, int y)
        {
            Assert.IsTrue(layout.TryRestore(data, new Vector2Int(x, y), 0));
            return layout.Placed[layout.Placed.Count - 1];
        }

        // 비공개 필드를 채운다
        private static void SetField(object target, string name, object value)
        {
            System.Type type = target.GetType();
            FieldInfo field = null;
            for (; field == null; type = type.BaseType) field = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            field.SetValue(target, value);
        }
    }
}
