using Currencies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace RunSystem.Tests
{
    // 상점 되팔기: 값 계산, 창고·마차 판매, 성과 판자 거절
    public class RunShopSellTests
    {
        private WagonPartData piece;
        private WagonPartData tower;
        private WagonPartData plank;
        private WagonLayout layout;
        private CurrencyContainer wallet;
        private RunShop shop;

        // 35골드 기물·타워·판자와 3×3 차대를 만든다
        [SetUp]
        public void SetUp()
        {
            piece = CreatePiece(EWagonPartKind.Armor);
            tower = CreateTower();
            plank = CreatePiece(EWagonPartKind.Plank);
            layout = new WagonLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3));
            wallet = new CurrencyContainer();
            shop = new RunShop(null, wallet, layout);
        }

        // 만든 기물을 지운다
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(piece);
            Object.DestroyImmediate(tower);
            Object.DestroyImmediate(plank);
        }

        // 파는 값은 가격 × 레벨의 절반이고 소수점을 버린다
        [TestCase(1, 17d)]
        [TestCase(2, 35d)]
        [TestCase(3, 52d)]
        public void GetSellPrice_HalfOfPriceTimesLevel(int level, double expected)
        {
            Assert.AreEqual(expected, RunShop.GetSellPrice(piece, level));
        }

        // 창고 기물을 팔면 창고에서 빠지고 골드를 받는다
        [Test]
        public void TrySellStored_RemovesAndPays()
        {
            layout.AddToStorage(piece);

            Assert.IsTrue(shop.TrySellStored(0));
            Assert.AreEqual(0, layout.Storage.Count);
            Assert.AreEqual(17d, wallet.Get(ECurrencyType.Gold));
        }

        // 놓인 기물을 팔면 창고를 거치지 않고 빠지고 레벨만큼 골드를 받는다
        [Test]
        public void TrySell_RemovesAndPaysByLevel()
        {
            Assert.IsTrue(layout.TryRestore(piece, new Vector2Int(2, 2), 0, 3));

            Assert.IsTrue(shop.TrySell(layout.Placed[0]));
            Assert.AreEqual(0, layout.Placed.Count);
            Assert.AreEqual(0, layout.Storage.Count);
            Assert.AreEqual(52d, wallet.Get(ECurrencyType.Gold));
        }

        // 타워는 마차에서도 창고에서도 팔 수 없다
        [Test]
        public void TrySell_Tower_ReturnsFalse()
        {
            Assert.IsTrue(layout.TryRestore(tower, new Vector2Int(3, 3), 0, 1));
            layout.AddToStorage(tower);

            Assert.IsFalse(shop.TrySell(layout.Placed[0]));
            Assert.IsFalse(shop.TrySellStored(0));
            Assert.AreEqual(0d, wallet.Get(ECurrencyType.Gold));
        }

        // 위에 기물이 있는 판자는 팔 수 없다
        [Test]
        public void TrySell_PlankUnderPiece_ReturnsFalse()
        {
            Assert.IsTrue(layout.TryRestore(plank, new Vector2Int(5, 3), 0, 1));
            PlacedPart placedPlank = layout.Placed[0];
            Assert.IsTrue(layout.TryRestore(piece, new Vector2Int(5, 3), 0, 1));

            Assert.IsFalse(shop.TrySell(placedPlank));
            Assert.AreEqual(2, layout.Placed.Count);
        }

        // 종족 타워 하나를 만든다
        private static TurretPieceData CreateTower()
        {
            TurretPieceData data = ScriptableObject.CreateInstance<TurretPieceData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("kind").intValue = (int)EWagonPartKind.Turret;
            serialized.FindProperty("isTower").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }

        // 종류와 가격 35만 정한 기물을 만든다
        private static WagonPartData CreatePiece(EWagonPartKind kind)
        {
            WagonPartData data = ScriptableObject.CreateInstance<WagonPartData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("kind").intValue = (int)kind;
            serialized.FindProperty("price").intValue = 35;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }
    }
}
