using NUnit.Framework;
using WagonSystem;

namespace RunSystem.Tests
{
    // StatusHolder의 화상 중첩·지속 시간·기절 쉬는 시간 검증
    public class StatusHolderTests
    {
        private StatusHolder holder;

        // 빈 상태를 준비한다
        [SetUp]
        public void SetUp()
        {
            holder = new StatusHolder();
        }

        // 화상 한 번은 3초 동안 초당 피해만큼 준다
        [Test]
        public void Tick_OneBurn_DealsThreeSecondsOfDamage()
        {
            holder.TryAdd(EStatus.Burn, 2d, this);
            Assert.AreEqual(6d, TickAll(5f), 0.001d);
            Assert.IsFalse(holder.Has(EStatus.Burn));
        }

        // 화상은 세 겹까지만 쌓인다
        [Test]
        public void TryAdd_FiveBurns_CapsAtThreeStacks()
        {
            for (int i = 0; i < 5; i++) holder.TryAdd(EStatus.Burn, 1d, this);
            Assert.AreEqual(9d, TickAll(5f), 0.001d);
        }

        // 둔화는 느리게, 기절은 멈추게, 부식은 더 아프게 한다
        [Test]
        public void Rates_FollowActiveStatuses()
        {
            holder.TryAdd(EStatus.Slow, 0d, this);
            holder.TryAdd(EStatus.Corrode, 0d, this);
            Assert.AreEqual(0.7f, holder.SpeedRate, 0.001f);
            Assert.AreEqual(1.2d, holder.DamageRate, 0.001d);
            holder.TryAdd(EStatus.Stun, 0d, this);
            Assert.AreEqual(0f, holder.SpeedRate);
            holder.Clear();
            Assert.AreEqual(1f, holder.SpeedRate);
            Assert.AreEqual(1d, holder.DamageRate);
        }

        // 기절은 5초가 지나야 다시 걸린다
        [Test]
        public void TryAdd_StunWithinCooldown_Fails()
        {
            Assert.IsTrue(holder.TryAdd(EStatus.Stun, 0d, this));
            TickAll(3f);
            Assert.IsFalse(holder.TryAdd(EStatus.Stun, 0d, this));
            TickAll(2.5f);
            Assert.IsTrue(holder.TryAdd(EStatus.Stun, 0d, this));
        }

        // 시간을 잘게 흘려보내고 받은 화상 피해를 더한다
        private double TickAll(float seconds)
        {
            double total = 0d;
            for (float time = 0f; time < seconds; time += 0.05f) total += holder.Tick(0.05f);
            return total;
        }
    }
}
