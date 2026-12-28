using NUnit.Framework;
using Stats;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace RunSystem.Tests
{
    public class WagonStorageTests
    {
        private WagonPartData piece;
        private WagonLayout layout;

        // 1칸 기물과 3×3 차대를 만든다
        [SetUp]
        public void SetUp()
        {
            piece = CreatePiece(EWagonPartKind.Armor);
            layout = new WagonLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), new EffectBank());
        }

        // 만든 기물을 지운다
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(piece);
        }

        // 꺼낸 기물은 성장·강화를 지킨 채 다시 놓인다
        [Test]
        public void TryInstall_AfterUninstall_KeepsGrowthAndBoosts()
        {
            PlacedPart part = Place(new Vector2Int(2, 2));
            for (int i = 0; i < 3; i++) layout.Grow();
            layout.EffectBank.Of(part).StatBoosts.AddRunBoost(new StatModifier(EStatType.Attack, EStatModType.Flat, 5d));

            Assert.IsTrue(layout.TryUninstall(part));
            Assert.IsTrue(layout.TryInstall(0, new Vector2Int(3, 3), 1));

            PlacedPart again = layout.Placed[0];
            Assert.AreEqual(4, again.Growth);
            Assert.AreEqual(5d, layout.EffectBank.Of(again).StatBoosts.RunBoosts[0].Value);
            Assert.AreEqual(0, layout.Storage.Count);
        }


        // 바닥에 한 칸이라도 걸치면 바닥 밖이 아니다
        [TestCase(0, 0, true)]
        [TestCase(2, 2, false)]
        public void IsOffDeck_ChecksEveryCell(int x, int y, bool expected)
        {
            Assert.AreEqual(expected, layout.Board.IsOffDeck(piece, new Vector2Int(x, y), 0));
        }

        // 같은 기물이라도 성장 횟수가 다르면 창고에서 따로 묶는다
        [Test]
        public void IsSame_DifferentGrowth_ReturnsFalse()
        {
            layout.AddToStorage(piece);
            layout.AddToStorage(piece);
            PlacedPart grown = Place(new Vector2Int(2, 2));
            layout.Grow();
            layout.TryUninstall(grown);

            Assert.IsTrue(layout.Storage[0].IsSame(layout.Storage[1]));
            Assert.IsFalse(layout.Storage[0].IsSame(layout.Storage[2]));
        }

        // 2판마다 골드를 주는 기물은 패시브가 없어도 둘째·넷째 판에 준다
        [Test]
        public void GetRoundGold_EveryTwoRounds_PaysOnSecondAndFourth()
        {
            SerializedObject serialized = new SerializedObject(piece);
            serialized.FindProperty("passives").arraySize = 0;
            serialized.FindProperty("roundGold").floatValue = 1f;
            serialized.FindProperty("goldEvery").intValue = 2;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Place(new Vector2Int(2, 2));

            double[] gold = new double[4];
            for (int i = 0; i < gold.Length; i++)
            {
                gold[i] = layout.GetRoundGold(true);
                layout.Grow();
            }

            Assert.AreEqual(new[] { 0d, 1d, 0d, 1d }, gold);
        }

        // 이긴 대결에서만 주는 골드는 지면 받지 못한다
        [TestCase(true, 2d)]
        [TestCase(false, 0d)]
        public void GetRoundGold_OnlyOnWin_PaysWhenWon(bool isWon, double expected)
        {
            SerializedObject serialized = new SerializedObject(piece);
            serialized.FindProperty("roundGold").floatValue = 2f;
            serialized.FindProperty("isGoldOnWin").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Place(new Vector2Int(2, 2));
            Assert.AreEqual(expected, layout.GetRoundGold(isWon));
        }

        // 그 자리에 기물을 놓는다
        private PlacedPart Place(Vector2Int cell)
        {
            Assert.IsTrue(layout.TryRestore(piece, cell, 0));
            return layout.Board.GetTopAt(cell);
        }

        // 종류와 성장형 패시브만 정한 기물을 만든다
        private static WagonPartData CreatePiece(EWagonPartKind kind)
        {
            WagonPartData data = ScriptableObject.CreateInstance<WagonPartData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("kind").intValue = (int)kind;
            serialized.FindProperty("passives").arraySize = 1;
            SerializedProperty effects = serialized.FindProperty("passives").GetArrayElementAtIndex(0).FindPropertyRelative("effects");
            effects.arraySize = 1;
            effects.GetArrayElementAtIndex(0).managedReferenceValue = new StatPassiveEffect();
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("isGrowing").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }
    }
}
