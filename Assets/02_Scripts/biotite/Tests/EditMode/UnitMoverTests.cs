using Combat;
using NUnit.Framework;
using UnityEngine;
using WagonSystem;

namespace RunSystem.Tests
{
    public class UnitMoverTests
    {
        private const float STEP = 0.001f;
        private Transform body;

        // 움직일 몸을 만든다
        [SetUp]
        public void SetUp()
        {
            body = new GameObject("Unit").transform;
        }

        // 만든 몸을 지운다
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(body.gameObject);
        }

        // 저항만큼 밀려나는 거리가 줄고 1 이상이면 밀리지 않는다
        [TestCase(0f, 1.2f)]
        [TestCase(0.5f, 0.6f)]
        [TestCase(1f, 0f)]
        [TestCase(1.5f, 0f)]
        public void Knockback_Resist_ShortensDistance(float resist, float expected)
        {
            UnitMover mover = new GroundMover(body, 0f, Vector3.zero, 0f);
            mover.Knockback(Vector3.right, resist);
            Assert.AreEqual(expected > 0f, mover.TickKnockback(STEP));
            for (int i = 0; i < 1000; i++) mover.TickKnockback(STEP);
            Assert.AreEqual(expected, body.position.x, 0.02f);
            Assert.AreEqual(0f, body.position.z);
        }

        // 밀리는 중에 또 맞아도 더 밀리지 않는다
        [Test]
        public void Knockback_WhilePushed_Ignored()
        {
            UnitMover mover = new GroundMover(body, 0f, Vector3.zero, 0f);
            mover.Knockback(Vector3.right, 0.5f);
            mover.TickKnockback(STEP);
            mover.Knockback(Vector3.left, 0f);
            for (int i = 0; i < 1000; i++) mover.TickKnockback(STEP);
            Assert.AreEqual(0.6f, body.position.x, 0.02f);
        }

        // 지상군은 문 앞자리까지 걸어간 다음부터 싸운다
        [Test]
        public void Emerge_Ground_WalksToExitFirst()
        {
            UnitMover mover = new GroundMover(body, 0f, new Vector3(0f, 0f, 1f), 0f);
            Assert.IsFalse(mover.Emerge(0.6f));
            Assert.IsFalse(mover.Emerge(0.6f));
            Assert.AreEqual(1f, body.position.z, 0.0001f);
            Assert.IsTrue(mover.Emerge(0.6f));
        }

        // 공중군은 떠오른 뒤 싸우고, 끌어내려진 동안만 지상군이다
        [Test]
        public void PullDown_Air_GroundedUntilTimeEnds()
        {
            UnitMover mover = new AirMover(body, 0f, 0f);
            Assert.IsFalse(mover.Emerge(0f));
            for (int i = 0; i < 20; i++) mover.TickHeight(0.1f);
            Assert.IsTrue(mover.Emerge(0f));
            mover.PullDown(1f);
            Assert.IsFalse(mover.IsAirborne);
            for (int i = 0; i < 11; i++) mover.TickHeight(0.1f);
            Assert.IsTrue(mover.IsAirborne);
        }

        // 지상군은 요새의 기물을 노려도 옆면 앞에서 멈춰 때린다
        [Test]
        public void MoveTo_GroundFortTarget_StopsAtSide()
        {
            UnitMover mover = new GroundMover(body, 0f, Vector3.zero, 3f);
            FakeTarget target = new FakeTarget(new Vector3(6f, 0f, 0f), 0f);
            Assert.IsFalse(mover.MoveTo(target, 1f, 1f));
            for (int i = 0; i < 10; i++) mover.MoveTo(target, 1f, 1f);
            Assert.IsTrue(mover.MoveTo(target, 1f, 1f));
            target.Clear();
            Assert.AreEqual(2.9f, body.position.x, 0.02f);
        }

        // 요새를 때릴 때 근접 병사는 붙고, 사거리가 긴 병사는 근접 사거리를 넘는 만큼 떨어져 멈춘다
        [TestCase(2f, 0.1f)]
        [TestCase(3f, 0.1f)]
        [TestCase(6f, 3f)]
        [TestCase(9f, 6f)]
        public void MoveTo_FortTarget_KeepsRangeDistance(float range, float expected)
        {
            const float SIDE_X = 20f;      // 요새 옆면 자리 (m)
            const float WALK_STEP = 1f;    // 한 번에 걷는 거리 (m)
            UnitMover mover = new GroundMover(body, 0f, Vector3.zero, SIDE_X);
            FakeTarget target = new FakeTarget(new Vector3(SIDE_X, 0f, 0f), 0f);
            for (float walked = 0f; walked < SIDE_X; walked += WALK_STEP) mover.MoveTo(target, range, WALK_STEP);
            bool isInReach = mover.MoveTo(target, range, WALK_STEP);
            target.Clear();
            Assert.IsTrue(isInReach);
            Assert.AreEqual(expected, SIDE_X - body.position.x, 0.02f);
        }

        // 공중군은 대상까지 날아가되 노리는 지점이 낮아도 갑판 아래로 내려가지 않는다
        [Test]
        public void MoveTo_AirLowTarget_StaysAboveDeck()
        {
            UnitMover mover = new AirMover(body, 0f, 1.6f);
            FakeTarget target = new FakeTarget(new Vector3(6f, 0f, 0f), 0.6f);
            for (int i = 0; i < 50; i++)
            {
                mover.MoveTo(target, 1f, 1f);
                mover.TickHeight(0.1f);
            }
            target.Clear();
            Assert.AreEqual(5.4f, body.position.x, 0.02f);
            Assert.AreEqual(1.6f, body.position.y, 0.11f);
        }

        // 자리와 노릴 높이만 가진 가짜 대상
        private class FakeTarget : ITargetable
        {
            public Transform TargetPoint { get; }
            public Vector3 Position { get; }
            public bool IsTargetable => true;

            // 노릴 지점을 그 높이에 만든다
            public FakeTarget(Vector3 position, float aimHeight)
            {
                Position = position;
                TargetPoint = new GameObject("Aim").transform;
                TargetPoint.position = position + Vector3.up * aimHeight;
            }

            // 만든 노릴 지점을 지운다
            public void Clear()
            {
                Object.DestroyImmediate(TargetPoint.gameObject);
            }
        }
    }
}
