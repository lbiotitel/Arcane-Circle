using NUnit.Framework;
using Stats;
using WagonSystem;

namespace RunSystem.Tests
{
    // StatusHolder의 화상 중첩·지속 시간·기절 쉬는 시간 검증
    public class StatusHolderTests
    {
        private StatusHolder holder;
        private StatContainer stats;   // 상태이상이 바꾸는 스탯

        // 빈 상태를 준비한다
        [SetUp]
        public void SetUp()
        {
            holder = new StatusHolder();
            stats = TestStats.Create();
            _ = new StatusStatApplier(holder, stats);
        }

        // 이미 걸려 있던 것도 걸고, 정리한 뒤에는 더 바꾸지 않는다
        [Test]
        public void Applier_LateStartAndDispose_AppliesOnlyWhileAlive()
        {
            holder.TryAdd(EStatus.Corrode, 0d, this);
            StatContainer late = TestStats.Create();
            StatusStatApplier applier = new StatusStatApplier(holder, late);
            Assert.AreEqual(1.2d, late.GetValue(EStatType.DamageTaken), 0.001d);
            applier.Dispose();
            holder.Clear();
            Assert.AreEqual(1.2d, late.GetValue(EStatType.DamageTaken), 0.001d);
            Assert.AreEqual(1d, stats.GetValue(EStatType.DamageTaken), 0.001d);
        }

        // 보호막·무적처럼 이로운 것은 걸린 가짓수로 세지 않는다
        [Test]
        public void Count_WithBuffs_CountsOnlyHarmful()
        {
            holder.TryAdd(EStatus.Shield, 0d, this);
            holder.TryAdd(EStatus.Invincible, 0d, this);
            Assert.AreEqual(0, holder.Count());
            holder.TryAdd(EStatus.Slow, 0d, this);
            Assert.AreEqual(1, holder.Count());
        }

        // 하나만 없애면 그것만 풀리고 한 번만 알린다
        [Test]
        public void Remove_OneStatus_KeepsOthersAndNotifiesOnce()
        {
            int removed = 0;
            holder.OnRemoved += _ => removed++;
            holder.TryAdd(EStatus.Shield, 0d, this);
            holder.TryAdd(EStatus.Slow, 0d, this);
            holder.Remove(EStatus.Shield);
            holder.Remove(EStatus.Shield);
            Assert.IsFalse(holder.Has(EStatus.Shield));
            Assert.IsTrue(holder.Has(EStatus.Slow));
            Assert.AreEqual(1, removed);
        }

        // 시간이 다 되면 스탯이 저절로 돌아온다
        [Test]
        public void Applier_Expired_RestoresStat()
        {
            holder.TryAdd(EStatus.Slow, 0d, this);
            Assert.AreEqual(0.7d, stats.GetValue(EStatType.ActionSpeed), 0.001d);
            TickAll(5f);
            Assert.AreEqual(1d, stats.GetValue(EStatType.ActionSpeed), 0.001d);
        }

        // 화상 한 번은 3초 동안 초당 피해만큼 준다
        [Test]
        public void Tick_OneBurn_DealsThreeSecondsOfDamage()
        {
            holder.TryAdd(EStatus.Burn, 2d, this);
            Assert.AreEqual(6d, TickAll(5f), 0.001d);
            Assert.IsFalse(holder.Has(EStatus.Burn));
        }

        // 화상은 평소 한 겹이고, 거는 쪽이 최대 겹을 늘리면 그만큼 쌓인다
        [Test]
        public void TryAdd_FiveBurns_CapsAtGivenMaxStacks()
        {
            for (int i = 0; i < 5; i++) holder.TryAdd(EStatus.Burn, 1d, this);
            Assert.AreEqual(1, holder.Stacks(EStatus.Burn));
            for (int i = 0; i < 5; i++) holder.TryAdd(EStatus.Burn, 1d, this, maxStacks: 3);
            Assert.AreEqual(9d, TickAll(5f), 0.001d);
        }

        // 화상과 독은 피해와 건 기물을 따로 돌려준다
        [Test]
        public void Tick_BurnAndPoison_AreSeparate()
        {
            object burner = new object();
            object poisoner = new object();
            holder.TryAdd(EStatus.Burn, 2d, burner);
            holder.TryAdd(EStatus.Poison, 1d, poisoner, stacks: 3);
            (double burn, double poison) = TickDots(1f);
            Assert.AreEqual(2d, burn, 0.001d);
            Assert.AreEqual(3d, poison, 0.001d);
            Assert.AreSame(burner, holder.SourceOf(EStatus.Burn));
            Assert.AreSame(poisoner, holder.SourceOf(EStatus.Poison));
        }

        // 둔화는 느리게, 기절은 멈추게, 부식은 더 아프게 한다
        [Test]
        public void Rates_FollowActiveStatuses()
        {
            holder.TryAdd(EStatus.Slow, 0d, this);
            holder.TryAdd(EStatus.Corrode, 0d, this);
            Assert.AreEqual(0.7f, stats.GetValue(EStatType.ActionSpeed), 0.001f);
            Assert.AreEqual(1.2d, stats.GetValue(EStatType.DamageTaken), 0.001d);
            holder.TryAdd(EStatus.Stun, 0d, this);
            Assert.AreEqual(0f, stats.GetValue(EStatType.ActionSpeed));
            holder.Clear();
            Assert.AreEqual(1f, stats.GetValue(EStatType.ActionSpeed));
            Assert.AreEqual(1d, stats.GetValue(EStatType.DamageTaken));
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

        // 약화는 겹마다 주는 피해를 10% 줄이고 다섯 겹까지만 쌓인다
        [Test]
        public void DealtRate_Weaken_StacksUpToFive()
        {
            holder.TryAdd(EStatus.Weaken, 0d, this);
            holder.TryAdd(EStatus.Weaken, 0d, this);
            Assert.AreEqual(0.8d, stats.GetValue(EStatType.DamageDealt), 0.001d);
            for (int i = 0; i < 5; i++) holder.TryAdd(EStatus.Weaken, 0d, this);
            Assert.AreEqual(0.5d, stats.GetValue(EStatType.DamageDealt), 0.001d);
        }

        // 공포는 주는 피해를 줄이고, 봉인과 함께면 받는 피해를 늘린다
        [Test]
        public void Rates_FearWithSeal_TakesMoreDamage()
        {
            holder.TryAdd(EStatus.Fear, 0d, this);
            Assert.AreEqual(0.8d, stats.GetValue(EStatType.DamageDealt), 0.001d);
            Assert.AreEqual(1d, stats.GetValue(EStatType.DamageTaken), 0.001d);
            holder.TryAdd(EStatus.Seal, 0d, this, 2f);
            Assert.AreEqual(1.5d, stats.GetValue(EStatType.DamageTaken), 0.001d);
        }

        // 지속 시간을 정해 걸면 그 시간만 남는다
        [Test]
        public void TryAdd_WithDuration_UsesGivenSeconds()
        {
            holder.TryAdd(EStatus.Seal, 0d, this, 1f);
            TickAll(0.9f);
            Assert.IsTrue(holder.Has(EStatus.Seal));
            TickAll(0.2f);
            Assert.IsFalse(holder.Has(EStatus.Seal));
        }

        // 기절·봉인·실명·표식은 데이터의 동작 플래그로 판정된다
        [Test]
        public void HasFlag_FollowsStatusData()
        {
            holder.TryAdd(EStatus.Seal, 0d, this);
            Assert.IsTrue(holder.HasFlag(EStatusFlag.BlocksAbility));
            Assert.IsFalse(holder.HasFlag(EStatusFlag.StopsAction));
            holder.TryAdd(EStatus.MarkTarget, 0d, this);
            Assert.IsTrue(holder.HasFlag(EStatusFlag.Targeted));
            Assert.AreEqual(0.2d, stats.GetValue(EStatType.CritTaken), 0.001d);
        }

        // 모두 없앨 때 걸려 있던 것을 기억한다
        [Test]
        public void Clear_RemembersClearedStatuses()
        {
            holder.TryAdd(EStatus.Burn, 1d, this);
            holder.TryAdd(EStatus.MarkBounty, 0d, this);
            holder.Clear();
            Assert.IsFalse(holder.Has(EStatus.Burn));
            Assert.IsTrue(holder.WasCleared(EStatus.Burn));
            Assert.IsTrue(holder.WasCleared(EStatus.MarkBounty));
            Assert.IsFalse(holder.WasCleared(EStatus.Seal));
        }

        // 역병은 받는 회복을, 산성은 받는 독 피해를 바꾼다
        [Test]
        public void Rates_PlagueAndAcid_ChangeHealAndPoison()
        {
            holder.TryAdd(EStatus.Plague, 0d, this);
            Assert.AreEqual(0.6d, stats.GetValue(EStatType.HealTaken), 0.001d);
            holder.TryAdd(EStatus.Poison, 1d, this);
            holder.TryAdd(EStatus.Acid, 0d, this);
            StatusInstance poison = holder.Tick(1f)[0];
            Assert.AreEqual(1.3d, poison.TakePending() * poison.Data.TakenRate(stats), 0.001d);
        }

        // 한 번에 건 겹은 데이터의 최대 겹까지만 쌓인다
        [Test]
        public void TryAdd_ManyStacksAtOnce_FollowsMaxStacks()
        {
            holder.TryAdd(EStatus.Burn, 1d, this, stacks: 10);
            holder.TryAdd(EStatus.Poison, 1d, this, stacks: 10);
            holder.TryAdd(EStatus.Slow, 0d, this, stacks: 10);
            Assert.AreEqual(1, holder.Stacks(EStatus.Burn));
            Assert.AreEqual(10, holder.Stacks(EStatus.Poison));
            Assert.AreEqual(1, holder.Stacks(EStatus.Slow));
        }

        // 모두 없앤 뒤에도 걸려 있던 겹 수를 알 수 있다
        [Test]
        public void Clear_Stacked_KeepsClearedStacks()
        {
            holder.TryAdd(EStatus.Poison, 1d, this, stacks: 4);
            holder.TryAdd(EStatus.Weaken, 0d, this, stacks: 2);
            holder.Clear();
            Assert.AreEqual(4, holder.ClearedStacks(EStatus.Poison));
            Assert.AreEqual(2, holder.ClearedStacks(EStatus.Weaken));
            Assert.AreEqual(0, holder.ClearedStacks(EStatus.Burn));
            Assert.AreEqual(0, holder.Stacks(EStatus.Poison));
        }

        // 처음 걸릴 때만 알리고 겹이 늘 때는 알리지 않는다
        [Test]
        public void OnAdded_StackedBurn_RaisesOnce()
        {
            int added = 0;
            holder.OnAdded += data => added += data.Type == EStatus.Burn ? 1 : 100;
            holder.TryAdd(EStatus.Burn, 1d, this);
            holder.TryAdd(EStatus.Burn, 1d, this);
            Assert.AreEqual(1, added);
        }

        // 시간이 다 되면 한 번 알리고, 다시 걸리면 또 알린다
        [Test]
        public void OnRemoved_Expired_RaisesOnceAndAddsAgain()
        {
            int added = 0;
            int removed = 0;
            holder.OnAdded += data => added++;
            holder.OnRemoved += data => removed++;
            holder.TryAdd(EStatus.Burn, 1d, this);
            TickAll(5f);
            Assert.AreEqual(1, removed);
            holder.TryAdd(EStatus.Burn, 1d, this);
            Assert.AreEqual(2, added);
        }

        // 모두 없애면 걸려 있던 것만 한 번씩 알린다
        [Test]
        public void OnRemoved_Clear_RaisesForActiveOnly()
        {
            int removed = 0;
            holder.TryAdd(EStatus.Burn, 1d, this);
            TickAll(5f);
            holder.TryAdd(EStatus.Slow, 0d, this);
            holder.TryAdd(EStatus.Seal, 0d, this);
            holder.OnRemoved += data => removed++;
            holder.Clear();
            holder.Clear();
            Assert.AreEqual(2, removed);
        }

        // 시간을 잘게 흘려보내고 받은 화상 피해를 더한다
        private double TickAll(float seconds)
        {
            double total = 0d;
            for (float time = 0f; time < seconds; time += 0.05f) total += TickDots(0.05f).burn;
            return total;
        }

        // 시간을 흘려보내고 돌려받은 도트 피해를 화상·독으로 나눠 꺼낸다
        private (double burn, double poison) TickDots(float deltaTime)
        {
            double burn = 0d;
            double poison = 0d;
            foreach (StatusInstance dot in holder.Tick(deltaTime))
            {
                if (dot.Data.Type == EStatus.Poison) poison += dot.TakePending();
                else if (dot.Data.Type == EStatus.Burn) burn += dot.TakePending();
            }
            return (burn, poison);
        }
    }
}
