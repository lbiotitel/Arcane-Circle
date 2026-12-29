using Combat;
using NUnit.Framework;
using UnityEngine;
using CastleSystem;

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

        // 민 거리만큼 밀려나고 멈춘다
        [TestCase(2f)]
        [TestCase(-3f)]
        [TestCase(0f)]
        public void Push_Distance_MovesThatFar(float distance)
        {
            UnitMover mover = new GroundMover(body, 0f);
            mover.Push(Vector3.right * distance);
            Assert.AreEqual(distance != 0f, mover.TickKnockback(STEP));
            for (int i = 0; i < 1000; i++) mover.TickKnockback(STEP);
            Assert.AreEqual(distance, body.position.x, 0.05f);
            Assert.AreEqual(0f, body.position.z);
        }

        // 던져지면 떠올랐다가 정한 자리에 내려앉는다
        [Test]
        public void Throw_ToPlace_LandsThere()
        {
            Vector3 landing = new Vector3(7f, 0f, 2f);
            UnitMover mover = new GroundMover(body, 0f);
            mover.Throw(landing);
            mover.TickThrow(0.1f);
            Assert.Greater(body.position.y, 0f);
            for (int i = 0; i < 100 && mover.IsThrown; i++) mover.TickThrow(0.1f);
            Assert.IsFalse(mover.IsThrown);
            Assert.AreEqual(0f, Vector3.Distance(landing, body.position), 0.01f);
        }

        // 밀리는 중에 또 맞아도 더 밀리지 않는다
        [Test]
        public void Push_WhilePushed_Ignored()
        {
            UnitMover mover = new GroundMover(body, 0f);
            mover.Push(Vector3.right * 0.6f);
            mover.TickKnockback(STEP);
            mover.Push(Vector3.left);
            for (int i = 0; i < 1000; i++) mover.TickKnockback(STEP);
            Assert.AreEqual(0.6f, body.position.x, 0.02f);
        }

        // 서서 때리는 중에는 대상과의 거리는 두고 옆으로만 비킨다
        [Test]
        public void Separate_WhileStanding_OnlySlidesSideways()
        {
            const float RANGE = 1f;   // 이미 대상이 닿는 사거리 (m)
            UnitMover mover = new GroundMover(body, 0f);
            mover.MoveTo(new FakeTarget(Vector3.right * RANGE), RANGE, STEP);
            mover.Separate(new Vector3(-1f, 0f, 1f), 1f);
            Assert.AreEqual(0f, body.position.x, 0.001f);
            Assert.Greater(body.position.z, 0f);
        }

        // 줄 자리까지 뛰어가 서고 상대 쪽을 본다
        [Test]
        public void March_ToSlot_StopsThereFacingFront()
        {
            Vector3 slot = new Vector3(3f, 0f, 2f);
            UnitMover mover = new GroundMover(body, 0f);
            mover.LineUp(slot, Vector3.right);
            Assert.IsTrue(mover.IsHolding);
            Assert.IsTrue(mover.March(STEP));
            for (int i = 0; i < 1000; i++) mover.March(STEP);
            Assert.IsTrue(mover.IsInLine);
            Assert.AreEqual(0f, Vector3.Distance(slot, body.position), 0.02f);
            Assert.AreEqual(1f, Vector3.Dot(body.forward, Vector3.right), 0.001f);
            mover.Charge();
            Assert.IsFalse(mover.IsHolding);
        }

        // 공중군은 떠오른 뒤 싸우고, 끌어내려진 동안만 지상군이다
        [Test]
        public void PullDown_Air_GroundedUntilTimeEnds()
        {
            UnitMover mover = new AirMover(body, 0f);
            Assert.IsFalse(mover.Emerge());
            for (int i = 0; i < 20; i++) mover.TickHeight(0.1f);
            Assert.IsTrue(mover.Emerge());
            mover.PullDown(1f);
            Assert.IsFalse(mover.IsAirborne);
            for (int i = 0; i < 11; i++) mover.TickHeight(0.1f);
            Assert.IsTrue(mover.IsAirborne);
        }

        // 앞뒤로 비켜 선 대상에게도 곧장 다가간다
        [Test]
        public void MoveTo_DiagonalTarget_WalksStraight()
        {
            UnitMover mover = new GroundMover(body, 0f);
            mover.MoveTo(new FakeTarget(new Vector3(6f, 0f, 6f)), 1f, 1f);
            Assert.AreEqual(1f, body.position.magnitude, 0.001f);
            Assert.AreEqual(body.position.x, body.position.z, 0.001f);
        }

        // 걷다가 사거리에 들면 더 다가가지 않고 바로 때릴 수 있다
        [TestCase(1f)]
        [TestCase(6f)]
        public void MoveTo_EntersRange_StopsAtOnce(float range)
        {
            const float SIDE_X = 20f;       // 대상 자리 (m)
            const float WALK_STEP = 0.03f;  // 한 번에 걷는 거리 (m)
            UnitMover mover = new GroundMover(body, 0f);
            FakeTarget target = new FakeTarget(new Vector3(SIDE_X, 0f, 0f));
            while (SIDE_X - body.position.x > range) Assert.IsFalse(mover.MoveTo(target, range, WALK_STEP));
            float reached = body.position.x;
            Assert.IsTrue(mover.MoveTo(target, range, WALK_STEP));
            Assert.AreEqual(reached, body.position.x);
        }

        // 공중군은 땅에 있는 병사를 때리러 내려온다
        [Test]
        public void MoveTo_AirGroundTarget_Dives()
        {
            const float DIVE_HEIGHT = 0.3f;   // 지상군과 싸울 때 떠 있는 높이 (m)
            UnitMover mover = new AirMover(body, 0f);
            FakeTarget target = new FakeTarget(new Vector3(6f, 0f, 0f));
            for (int i = 0; i < 50; i++)
            {
                mover.MoveTo(target, 1f, 1f);
                mover.TickHeight(0.1f);
            }
            Assert.AreEqual(DIVE_HEIGHT, body.position.y, 0.11f);
            Assert.IsTrue(mover.IsLow);
        }

        // 멀리서 쏘는 공중군은 내려오지 않아 대지 공격이 닿지 않는다
        [Test]
        public void MoveTo_RangedAir_StaysHigh()
        {
            const float RANGED = 3.5f;   // 원거리 병사의 공격 거리 (m)
            const int STEPS = 50;        // 다 떠오르고 다가갈 때까지 흘릴 횟수
            UnitMover mover = new AirMover(body, 0f);
            FakeTarget target = new FakeTarget(new Vector3(6f, 0f, 0f));
            for (int i = 0; i < STEPS; i++)
            {
                mover.MoveTo(target, RANGED, 1f);
                mover.TickHeight(0.1f);
            }
            Assert.IsFalse(mover.IsLow);
        }

        // 땅에 선 가짜 대상
        private class FakeTarget : ITargetable
        {
            public Transform TargetPoint => null;
            public Vector3 Position { get; }
            public bool IsTargetable => true;
            public bool IsAirborne => false;
            public bool IsLow => true;

            // 설 자리를 받는다
            public FakeTarget(Vector3 position)
            {
                Position = position;
            }
        }
    }
}
