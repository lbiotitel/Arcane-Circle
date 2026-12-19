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
            UnitMover mover = new GroundMover(body, 0f, Vector3.zero);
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
            UnitMover mover = new GroundMover(body, 0f, Vector3.zero);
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
            UnitMover mover = new GroundMover(body, 0f, new Vector3(0f, 0f, 1f));
            Assert.IsFalse(mover.Emerge(0.6f));
            Assert.IsFalse(mover.Emerge(0.6f));
            Assert.AreEqual(1f, body.position.z, 0.0001f);
            Assert.IsTrue(mover.Emerge(0.6f));
        }

        // 공중군은 떠오른 뒤 싸우고, 끌어내려진 동안만 지상군이다
        [Test]
        public void PullDown_Air_GroundedUntilTimeEnds()
        {
            UnitMover mover = new AirMover(body);
            Assert.IsFalse(mover.Emerge(0f));
            for (int i = 0; i < 20; i++) mover.TickHeight(0.1f);
            Assert.IsTrue(mover.Emerge(0f));
            mover.PullDown(1f, null);
            Assert.IsFalse(mover.IsAirborne);
            for (int i = 0; i < 11; i++) mover.TickHeight(0.1f);
            Assert.IsTrue(mover.IsAirborne);
        }
    }
}
