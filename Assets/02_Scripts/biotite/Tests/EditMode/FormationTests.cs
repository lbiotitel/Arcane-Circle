using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Stats;
using UnityEngine;
using CastleSystem;

namespace RunSystem.Tests
{
    public class FormationTests
    {
        private const float MELEE = 2f;         // 근접 병사 사거리 (m)
        private const float RANGED = 3.5f;      // 원거리 병사 사거리 (m)
        private const float SQUAD_GAP = 1f;     // 분대 사이에 남아야 하는 거리 (m)
        private const float TOLERANCE = 0.001f;
        private const BindingFlags HIDDEN = BindingFlags.NonPublic | BindingFlags.Instance;
        private readonly List<UnitData> units = new List<UnitData>();
        private Formation formation;

        // 빈 정렬을 만든다
        [SetUp]
        public void SetUp()
        {
            formation = new Formation();
        }

        // 만든 기물을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (UnitData unit in units) Object.DestroyImmediate(unit);
            units.Clear();
        }

        // 크기가 다른 분대도 서로 분대 간격만큼 떨어지고, 병사는 모두 자리를 받는다
        [Test]
        public void Arrange_ManySquads_BlocksKeepGap()
        {
            int[] counts = { 50, 25, 40, 45, 50, 40, 1 };
            foreach (int count in counts) Call(count, MELEE, 1d);
            List<Formation.Slot> slots = formation.Arrange(Vector3.zero, Vector3.right, float.PositiveInfinity);
            Assert.AreEqual(counts.Sum(), slots.Count);
            List<Bounds> blocks = slots.GroupBy(slot => slot.Squad).Select(BoundsOf).ToList();
            for (int i = 0; i < blocks.Count; i++)
                for (int j = i + 1; j < blocks.Count; j++)
                    Assert.GreaterOrEqual(GapOf(blocks[i], blocks[j]), SQUAD_GAP - TOLERANCE);
        }

        // 병사가 많아도 길 폭과 쓸 수 있는 거리를 벗어나지 않는다
        [Test]
        public void Arrange_Crowd_StaysInsideLane()
        {
            const float ROOM = 8f;   // 부대가 쓸 수 있는 거리 (m)
            for (int i = 0; i < 6; i++) Call(50, MELEE, 1d);
            foreach (Formation.Slot slot in formation.Arrange(Vector3.zero, Vector3.right, ROOM))
            {
                Assert.LessOrEqual(Mathf.Abs(slot.Position.z), BattleLane.HALF_WIDTH + TOLERANCE);
                Assert.That(slot.Position.x, Is.InRange(0f, ROOM + TOLERANCE));
            }
        }

        // 상대가 왼쪽이어도 튼튼한 근접 분대가 앞줄, 원거리 분대가 뒷줄에 선다
        [TestCase(1f)]
        [TestCase(-1f)]
        public void Arrange_RangedSquad_StandsBehind(float side)
        {
            const double TOUGH_HP = 12d;
            const double WEAK_HP = 3d;
            Vector3 forward = Vector3.right * side;
            Formation.Squad archer = Call(9, RANGED, TOUGH_HP);
            Formation.Squad weak = Call(9, MELEE, WEAK_HP);
            Formation.Squad tough = Call(9, MELEE, TOUGH_HP);
            List<Formation.Slot> slots = formation.Arrange(Vector3.zero, forward, float.PositiveInfinity);
            float back = slots.Where(slot => slot.Squad == archer).Max(slot => Vector3.Dot(slot.Position, forward));
            float front = slots.Where(slot => slot.Squad != archer).Min(slot => Vector3.Dot(slot.Position, forward));
            Assert.Less(back, front);
            Assert.AreSame(tough, slots[0].Squad);
            Assert.IsTrue(slots.Any(slot => slot.Squad == weak));
        }

        // 부대를 만들어 정렬에 넣는다
        private Formation.Squad Call(int count, float range, double hp)
        {
            UnitData unit = ScriptableObject.CreateInstance<UnitData>();
            units.Add(unit);
            List<StatBlock.StatEntry> stats = new List<StatBlock.StatEntry>
            {
                new StatBlock.StatEntry { type = EStatType.AttackRange, baseValue = range },
                new StatBlock.StatEntry { type = EStatType.MaxHp, baseValue = hp },
            };
            typeof(StatBlock).GetField("stats", HIDDEN).SetValue(unit.Stats, stats);
            Formation.Squad squad = new Formation.Squad { UnitData = unit, Count = count };
            formation.Add(squad);
            return squad;
        }

        // 분대 병사들을 감싸는 상자를 구한다
        private static Bounds BoundsOf(IEnumerable<Formation.Slot> slots)
        {
            Bounds bounds = new Bounds(slots.First().Position, Vector3.zero);
            foreach (Formation.Slot slot in slots) bounds.Encapsulate(slot.Position);
            return bounds;
        }

        // 두 상자가 앞뒤나 옆으로 떨어진 거리를 구한다
        private static float GapOf(Bounds a, Bounds b)
        {
            float x = Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x);
            float z = Mathf.Max(a.min.z - b.max.z, b.min.z - a.max.z);
            return Mathf.Max(x, z);
        }
    }
}
