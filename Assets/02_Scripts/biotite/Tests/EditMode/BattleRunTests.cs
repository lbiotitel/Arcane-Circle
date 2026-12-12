using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Items.Tests
{
    // BattleRun 방 전리품 → 가방 정리·정산 규칙 검증
    public class BattleRunTests
    {
        private BattleRun run;
        private readonly List<Object> created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            run = new BattleRun();
            run.Begin(0f, 48);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in created) Object.DestroyImmediate(obj);
            created.Clear();
        }

        // 방 전리품을 가방에 넣으면 최대 스택만큼 들어가고 그만큼 방 전리품에서 빠진다
        [Test]
        public void Pack_MovesUpToMaxStack()
        {
            LootData ear = CreateLoot(1, 1, 3);
            run.RoomLoot.Add(ear, 5);
            Assert.AreEqual(3, run.Pack(ear, Vector2Int.zero, false));
            Assert.AreEqual(2, run.RoomLoot.Get(ear));
            Assert.AreEqual(3, run.Backpack.GetAt(Vector2Int.zero).Count);
        }

        // 같은 전리품 자리 위로 옮기면 쌓을 수 있는 만큼 합친다
        [Test]
        public void MoveInBackpack_OntoSameLoot_Merges()
        {
            LootData ear = CreateLoot(1, 1, 5);
            run.RoomLoot.Add(ear, 2);
            run.Pack(ear, Vector2Int.zero, false);
            run.RoomLoot.Add(ear, 2);
            run.Pack(ear, new Vector2Int(1, 0), false);
            BackpackItem moving = run.Backpack.GetAt(new Vector2Int(1, 0));
            Assert.IsTrue(run.MoveInBackpack(moving, Vector2Int.zero, false));
            Assert.AreEqual(4, run.Backpack.GetAt(Vector2Int.zero).Count);
            Assert.AreEqual(1, run.Backpack.Items.Count);
        }

        // 가방 자리를 꺼내면 방 전리품으로 돌아가고, 정리를 끝내면 남은 방 전리품은 버려진다
        [Test]
        public void UnpackThenFinish_DiscardsLeftover()
        {
            LootData ear = CreateLoot(1, 1, 5);
            run.RoomLoot.Add(ear, 2);
            run.Pack(ear, Vector2Int.zero, false);
            run.Unpack(run.Backpack.GetAt(Vector2Int.zero));
            Assert.AreEqual(2, run.RoomLoot.Get(ear));
            Assert.AreEqual(0, run.Backpack.Items.Count);
            run.FinishSorting();
            Assert.AreEqual(0, run.RoomLoot.Get(ear));
        }

        // 정산하면 가방 내용만 보관함으로 옮기고 가방과 방 전리품을 비운다
        [Test]
        public void Settle_MovesBackpackOnly()
        {
            LootData ear = CreateLoot(1, 1, 5);
            LootData tusk = CreateLoot(1, 2, 1);
            run.RoomLoot.Add(ear, 2);
            run.Pack(ear, Vector2Int.zero, false);
            run.RoomLoot.Add(tusk, 1);   // 정리하지 못한 채 끝남
            LootContainer storage = new LootContainer();
            SettlementResult result = run.Settle(storage, 10f, false);
            Assert.AreEqual(2, storage.Get(ear));
            Assert.AreEqual(0, storage.Get(tusk));
            Assert.AreEqual(1, result.Loot.Count);
            Assert.AreEqual(0, run.Backpack.Items.Count);
            Assert.AreEqual(0, run.RoomLoot.Counts.Count);
        }

        /// <summary>크기와 최대 스택을 정한 테스트용 전리품을 만든다.</summary>
        /// <param name="width">가로 칸</param>
        /// <param name="height">세로 칸</param>
        /// <param name="maxStack">최대 스택</param>
        /// <returns>전리품</returns>
        private LootData CreateLoot(int width, int height, int maxStack)
        {
            LootData loot = ScriptableObject.CreateInstance<LootData>();
            SerializedObject so = new SerializedObject(loot);
            so.FindProperty("size").vector2IntValue = new Vector2Int(width, height);
            so.FindProperty("maxStack").intValue = maxStack;
            so.ApplyModifiedPropertiesWithoutUndo();
            created.Add(loot);
            return loot;
        }
    }
}
