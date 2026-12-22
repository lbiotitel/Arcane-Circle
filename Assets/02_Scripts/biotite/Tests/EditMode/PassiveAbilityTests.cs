using System;
using System.Collections.Generic;
using System.Reflection;
using Items;
using NUnit.Framework;
using Stats;
using UnityEngine;
using WagonSystem;
using Object = UnityEngine.Object;

namespace RunSystem.Tests
{
    // 행동력·보호막·가시·합체·변신 규칙 검증
    public class PassiveAbilityTests
    {
        private readonly List<Object> created = new List<Object>();
        private WagonLayout layout;

        // 빈 3×3 차대를 만든다
        [SetUp]
        public void SetUp()
        {
            layout = new WagonLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), new EffectBank());
        }

        // 만든 것을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 행동력이 모자라면 쓰지 않고 그대로 둔다
        [Test]
        public void TrySpend_NotEnoughEnergy_KeepsCurrent()
        {
            EnergyPool energy = new EnergyPool();
            energy.Refill(10d);
            Assert.IsTrue(energy.TrySpend(8d));
            Assert.IsFalse(energy.TrySpend(3d));
            Assert.AreEqual(2d, energy.Current);
        }

        // 행동력은 최대를 넘게 차지 않는다
        [Test]
        public void Gain_OverMax_StopsAtMax()
        {
            EnergyPool energy = new EnergyPool();
            energy.Refill(10d);
            energy.TrySpend(1d);
            energy.Gain(5d);
            Assert.AreEqual(10d, energy.Current);
        }

        // 보호막이 체력보다 먼저 깎인다
        [Test]
        public void Absorb_WithShield_SpendsShieldFirst()
        {
            PartBody body = Body(20d);
            body.AddShield(5d);
            body.Absorb(8d);
            Assert.AreEqual(0d, body.Shield);
            Assert.AreEqual(17d, body.Hp);
        }

        // 대가로 잃는 체력은 보호막을 거치지 않는다
        [Test]
        public void Absorb_Piercing_IgnoresShield()
        {
            PartBody body = Body(20d);
            body.AddShield(5d);
            body.Absorb(8d, true);
            Assert.AreEqual(5d, body.Shield);
            Assert.AreEqual(12d, body.Hp);
        }

        // 보호막이 남아 있는 동안만 보호막 상태가 걸린다
        [Test]
        public void Shield_GainedAndSpent_TogglesStatus()
        {
            PartBody body = Body(20d);
            body.AddShield(5d);
            body.Absorb(3d);
            Assert.IsTrue(body.Status.Has(EStatus.Shield));
            body.Absorb(2d);
            Assert.IsFalse(body.Status.Has(EStatus.Shield));
        }

        // 무적이면 피해를 막고 시간이 다 되면 다시 맞는다
        [Test]
        public void Invincible_UntilExpired_BlocksDamage()
        {
            PartBody body = Body(20d);
            body.Status.TryAdd(EStatus.Invincible, 0d, body.Part, 2f);
            body.Absorb(8d);
            Assert.AreEqual(20d, body.Hp);
            body.Status.Tick(2.1f);
            body.Absorb(8d);
            Assert.AreEqual(12d, body.Hp);
        }

        // 고치면 보호막과 무적이 함께 사라진다
        [Test]
        public void Repair_WithShieldAndInvincible_ClearsBoth()
        {
            PartBody body = Body(20d);
            body.AddShield(5d);
            body.Status.TryAdd(EStatus.Invincible, 0d, body.Part, 2f);
            body.Repair(20d);
            Assert.AreEqual(0d, body.Shield);
            Assert.IsFalse(body.Status.Has(EStatus.Shield));
            Assert.IsFalse(body.IsInvincible);
        }

        // 기물의 가시 스탯은 적힌 값 그대로 걸린다
        [Test]
        public void RefreshPassives_ThornsStat_AppliesWrittenValue()
        {
            WagonPartData piece = Piece();
            SetField(piece, "stats", new List<StatModifier> { new StatModifier(EStatType.Thorns, EStatModType.Flat, 4d) });
            PlacedPart part = Place(piece, 2, 2);
            layout.EffectBank.RefreshPassives(layout.Board);
            Assert.AreEqual(4d, layout.EffectBank.Of(part).Thorns, 0.0001d);
        }

        // 받는 쪽에 따라 막사 건물과 병사에게 나뉘어 간다
        [TestCase(EStatReceiver.Piece, EStatType.MaxHp, 1, 0)]
        [TestCase(EStatReceiver.Unit, EStatType.MaxHp, 0, 1)]
        [TestCase(EStatReceiver.Both, EStatType.MaxHp, 1, 1)]
        [TestCase(EStatReceiver.Piece, EStatType.Evasion, 1, 0)]
        [TestCase(EStatReceiver.Piece, EStatType.Attack, 1, 1)]
        public void StatPassive_Receiver_SplitsBetweenPieceAndUnit(EStatReceiver receiver, EStatType type, int toPiece, int toUnit)
        {
            WagonPartData piece = Piece();
            StatPassiveEffect effect = new StatPassiveEffect();
            SetField(effect, "stat", new StatModifier(type, EStatModType.PercentAdd, 0.2d));
            SetField(effect, "receiver", receiver);
            SetField(piece, "passives", new List<PassiveAbility> { Passive(effect) });
            Place(piece, 2, 2);
            List<StatModifier> received = new List<StatModifier>();
            List<StatModifier> forUnit = new List<StatModifier>();
            EffectAccount account = layout.EffectBank.Of(layout.Placed[0]);
            account.AppendPieceStats(received);
            account.AppendUnitStats(forUnit);
            Assert.AreEqual(toPiece, received.Count);
            Assert.AreEqual(toUnit, forUnit.Count);
        }

        // 적이 조건에 맞을 때만, 그 스탯에만 보너스를 더한다
        [TestCase(EAttackCondition.HasStatus, EStatus.Burn, 1, EStatus.Burn, 0.3d)]
        [TestCase(EAttackCondition.HasStatus, EStatus.Burn, 1, EStatus.Slow, 0d)]
        [TestCase(EAttackCondition.StatusKinds, EStatus.Burn, 1, EStatus.Slow, 0.3d)]
        [TestCase(EAttackCondition.StatusKinds, EStatus.Burn, 2, EStatus.Slow, 0d)]
        [TestCase(EAttackCondition.Shielded, EStatus.Burn, 1, EStatus.Slow, 0d)]
        [TestCase(EAttackCondition.Piece, EStatus.Burn, 1, EStatus.Slow, 0.3d)]
        [TestCase(EAttackCondition.Healthier, EStatus.Burn, 1, EStatus.Slow, 0d)]
        public void AttackBonus_ModifyShot_OnlyWhenTargetMatches(EAttackCondition kind, EStatus wanted, int count, EStatus given, double expected)
        {
            AttackBonusPassiveEffect effect = new AttackBonusPassiveEffect();
            SetField(effect, "condition", kind);
            SetField(effect, "status", wanted);
            SetField(effect, "count", count);
            SetField(effect, "stat", new StatModifier(EStatType.Damage, EStatModType.PercentAdd, 0.3d));
            WagonPartData piece = Piece();
            SetField(piece, "passives", new List<PassiveAbility> { Passive(effect) });
            Place(piece, 2, 2);
            layout.EffectBank.RefreshPassives(layout.Board);
            PartBody target = Body(20d);
            target.Status.TryAdd(given, 1d, null);
            AttackDraft draft = NewDraft(1, target);
            layout.EffectBank.Of(layout.Placed[0]).ModifyAttack(draft);
            Assert.AreEqual(1d + expected, draft.Get(EStatType.Damage, 1d), 0.0001d);
            Assert.AreEqual(1d, draft.Get(EStatType.CritChance, 1d));
        }

        // 때리는 쪽의 상태가 조건에 맞을 때만, 쌓이는 조건은 최대까지만 붙는다
        [TestCase(EAttackCondition.FullHp, 1, 0f, 1.5d)]
        [TestCase(EAttackCondition.FirstAttacks, 5, 0f, 1d)]
        [TestCase(EAttackCondition.FirstAttacks, 6, 0f, 1.5d)]
        [TestCase(EAttackCondition.EveryNth, 3, 0f, 1.5d)]
        [TestCase(EAttackCondition.EveryNth, 4, 0f, 1d)]
        [TestCase(EAttackCondition.Rested, 3, 0f, 1.5d)]
        [TestCase(EAttackCondition.Rested, 5, 0f, 1d)]
        [TestCase(EAttackCondition.Streak, 1, 0f, 3d)]
        [TestCase(EAttackCondition.Streak, 1, 1f, 2d)]
        [TestCase(EAttackCondition.Waited, 1, 0f, 2d)]
        public void AttackBonus_ModifyShot_FollowsAttackerState(EAttackCondition condition, int count, float max, double expected)
        {
            AttackDraft draft = NewDraft(6);
            draft.Idle = 4f;
            draft.Waited = 2.9f;
            draft.Streak = 4;
            Bonus(condition, count, max, EStatModType.PercentAdd, 0.5d).ModifyAttack(draft, 1d);
            Assert.AreEqual(expected, draft.Get(EStatType.Damage, 1d), 0.0001d);
        }

        // N번째마다 패시브가 둘이면 각자 세고, 배율은 더한 뒤에 곱한다
        [TestCase(3, 5.4d)]
        [TestCase(2, 1.5d)]
        public void Shot_Get_MultipliesAfterAdding(int number, double expected)
        {
            AttackDraft draft = NewDraft(number);
            Bonus(EAttackCondition.EveryNth, 3, 0f, EStatModType.PercentMult, 1d).ModifyAttack(draft, 1d);
            Bonus(EAttackCondition.EveryNth, 3, 0f, EStatModType.PercentMult, 0.8d).ModifyAttack(draft, 1d);
            Bonus(EAttackCondition.FirstAttacks, 3, 0f, EStatModType.PercentAdd, 0.5d).ModifyAttack(draft, 1d);
            Assert.AreEqual(expected, draft.Get(EStatType.Damage, 1d), 0.0001d);
        }

        // 동전은 피해를 2배나 절반으로만 만든다
        [Test]
        public void CoinFlip_ModifyShot_DoublesOrHalves()
        {
            for (int i = 0; i < 50; i++)
            {
                AttackDraft draft = NewDraft(1);
                new CoinFlipPassiveEffect().ModifyAttack(draft, 1d);
                Assert.That(draft.Get(EStatType.Damage, 1d), Is.EqualTo(2d).Or.EqualTo(0.5d));
            }
        }

        // 산탄은 멀면 1발, 코앞이면 3발을 쏜다
        [TestCase(0f, 3)]
        [TestCase(5f, 2)]
        [TestCase(10f, 1)]
        public void Scatter_ModifyShot_FiresMoreWhenClose(float distance, int expected)
        {
            PartBody target = Body(20d);
            target.transform.position = Vector3.forward * distance;
            StatContainer stats = new StatContainer();
            stats.AddStat(new ModifierStat(EStatType.AttackRange, 10d));
            AttackDraft draft = new AttackDraft();
            draft.Reset(target, Vector3.zero, stats, 1d, 1d, 1);
            new ScatterShotPassiveEffect().ModifyAttack(draft, 1d);
            Assert.AreEqual(expected, draft.Pellets);
        }

        // 치명타가 안 난 횟수만큼 크리티컬 확률이 쌓인다
        [Test]
        public void CriticalBuildup_ModifyShot_GrowsSinceLastCritical()
        {
            CriticalBuildupPassiveEffect effect = new CriticalBuildupPassiveEffect();
            SetField(effect, "chance", 0.05f);
            AttackDraft draft = NewDraft(4);
            draft.SinceCritical = 3;
            effect.ModifyAttack(draft, 1d);
            Assert.AreEqual(0.25d, draft.Get(EStatType.CritChance, 0.1d), 0.0001d);
        }

        // 체력이 기준 아래인 기물만 한 번에 부술 만큼 세게 때린다
        [TestCase(4d, true)]
        [TestCase(6d, false)]
        public void Execute_ModifyShot_OnlyWeakPart(double left, bool kills)
        {
            ExecutePassiveEffect effect = new ExecutePassiveEffect();
            SetField(effect, "threshold", 0.25f);
            PartBody target = Body(20d);
            target.Absorb(20d - left);
            AttackDraft draft = NewDraft(1, target);
            effect.ModifyAttack(draft, 1d);
            Assert.AreEqual(kills, draft.Get(EStatType.Damage, 1d) > 100d);
        }

        // 새 공격을 적으면 앞 공격에서 고친 것이 남지 않는다
        [Test]
        public void Shot_Begin_ClearsPreviousChanges()
        {
            AttackDraft draft = NewDraft(1);
            foreach (PassiveEffect effect in new PassiveEffect[] { new CoinFlipPassiveEffect(), new DoubleShotPassiveEffect(), new FreeCriticalShotPassiveEffect() }) effect.ModifyAttack(draft, 1d);
            Assert.IsTrue(draft.Pellets == 2 && draft.IsCriticalFree);
            draft.Reset(null, Vector3.zero, null, 1d, 1d, 2);
            Assert.IsTrue(draft.Pellets == 1 && !draft.IsCriticalFree);
            Assert.AreEqual(1d, draft.Get(EStatType.Damage, 1d));
        }

        // 체력 10/10인 쪽이 때리는 공격을 적는다
        private static AttackDraft NewDraft(int number, PartBody target = null)
        {
            AttackDraft draft = new AttackDraft();
            draft.Reset(target, Vector3.zero, null, 10d, 10d, number);
            return draft;
        }

        // 피해를 올리는 공격 보너스 효과를 만든다
        private static AttackBonusPassiveEffect Bonus(EAttackCondition condition, int count, float max, EStatModType modType, double value)
        {
            AttackBonusPassiveEffect effect = new AttackBonusPassiveEffect();
            SetField(effect, "condition", condition);
            SetField(effect, "count", count);
            SetField(effect, "max", max);
            SetField(effect, "stat", new StatModifier(EStatType.Damage, modType, value));
            return effect;
        }

        // 맞닿은 두 재료는 하나로 합쳐진다
        [Test]
        public void Evolve_AdjacentMaterials_FuseIntoResult()
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            WagonPartData result = Piece();
            Place(first, 2, 2);
            Place(second, 3, 2);
            layout.Evolve(new[] { Recipe(result, first, second) }, null);
            Assert.AreEqual(1, layout.Placed.Count);
            Assert.AreEqual(result, layout.Placed[0].Data);
        }

        // 맞닿은 범위가 넓어진 기물도 대각선 재료와는 합체하지 않는다
        [Test]
        public void Evolve_WideReachDiagonal_DoesNotFuse()
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            SetField(first, "passives", new List<PassiveAbility> { Passive(new WideReachPassiveEffect()) });
            Place(first, 2, 2);
            Place(second, 3, 3);
            layout.EffectBank.RefreshPassives(layout.Board);
            Assert.IsTrue(layout.EffectBank.Of(layout.Placed[0]).HasWideReach);
            layout.Evolve(new[] { Recipe(Piece(), first, second) }, null);
            Assert.AreEqual(2, layout.Placed.Count);
        }

        // 재료 셋이 한 줄로 이어져 있으면 양끝이 떨어져 있어도 합쳐진다
        [Test]
        public void Evolve_ThreeMaterialsInChain_FuseIntoResult()
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            WagonPartData third = Piece();
            WagonPartData result = Piece();
            Place(first, 2, 2);
            Place(second, 3, 2);
            Place(third, 4, 2);
            layout.Evolve(new[] { Recipe(result, first, third, second) }, null);
            Assert.AreEqual(1, layout.Placed.Count);
            Assert.AreEqual(result, layout.Placed[0].Data);
        }

        // 합체로 생긴 기물은 그 판에 다시 합쳐지지 않고 다음 판에 합쳐진다
        [Test]
        public void Evolve_ChainRecipe_OneStepPerRound()
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            WagonPartData middle = Piece();
            WagonPartData extra = Piece();
            WagonPartData final = Piece();
            Place(first, 3, 2);
            Place(second, 2, 2);
            Place(extra, 4, 2);
            FusionRecipe[] recipes = { Recipe(middle, first, second), Recipe(final, middle, extra) };
            layout.Evolve(recipes, null);
            Assert.AreEqual(2, layout.Placed.Count);
            layout.Evolve(recipes, null);
            Assert.AreEqual(1, layout.Placed.Count);
            Assert.AreEqual(final, layout.Placed[0].Data);
        }

        // 같은 기물은 재료 칸이 둘일 때만 서로 짝이다
        [Test]
        public void Matches_SamePiece_NeedsTwoSlots()
        {
            WagonPartData piece = Piece();
            WagonPartData other = Piece();
            Assert.IsFalse(Recipe(Piece(), piece, other).Matches(piece, piece));
            Assert.IsTrue(Recipe(Piece(), piece, piece, other).Matches(piece, piece));
            Assert.IsTrue(Recipe(Piece(), piece, other).Matches(other, piece));
        }

        // 떨어져 있거나 잠근 재료는 합쳐지지 않는다
        [TestCase(4, false)]
        [TestCase(3, true)]
        public void Evolve_FarOrLocked_DoesNotFuse(int x, bool locked)
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            PlacedPart part = Place(first, 2, 2);
            Place(second, x, 2);
            if (locked) layout.ToggleLock(part);
            layout.Evolve(new[] { Recipe(Piece(), first, second) }, null);
            Assert.AreEqual(2, layout.Placed.Count);
        }

        // 맞닿은 재료는 합체될 묶음으로 찾되 놓인 기물은 그대로 둔다
        [Test]
        public void GetFusionGroups_AdjacentMaterials_ReturnsGroupWithoutChanging()
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            PlacedPart a = Place(first, 2, 2);
            PlacedPart b = Place(second, 3, 2);
            List<List<PlacedPart>> groups = layout.Fusion.GetGroups(new[] { Recipe(Piece(), first, second) });
            Assert.AreEqual(1, groups.Count);
            CollectionAssert.AreEquivalent(new[] { a, b }, groups[0]);
            Assert.AreEqual(2, layout.Placed.Count);
        }

        // 떨어져 있거나 잠근 재료는 합체될 묶음이 아니다
        [TestCase(4, false)]
        [TestCase(3, true)]
        public void GetFusionGroups_FarOrLocked_ReturnsNone(int x, bool locked)
        {
            WagonPartData first = Piece();
            WagonPartData second = Piece();
            PlacedPart part = Place(first, 2, 2);
            Place(second, x, 2);
            if (locked) layout.ToggleLock(part);
            Assert.AreEqual(0, layout.Fusion.GetGroups(new[] { Recipe(Piece(), first, second) }).Count);
        }

        // 정해진 판을 채우면 변하고 그전에는 그대로다
        [Test]
        public void Evolve_TransformEffect_ChangesAfterRounds()
        {
            WagonPartData result = Piece();
            TransformPassiveEffect effect = new TransformPassiveEffect();
            SetField(effect, "result", result);
            WagonPartData piece = Piece();
            SetField(piece, "passives", new List<PassiveAbility> { Passive(effect) });
            Place(piece, 2, 2);
            for (int round = 1; round <= 3; round++)
            {
                Assert.AreEqual(piece, layout.Placed[0].Data);
                layout.Grow();
                layout.Evolve(Array.Empty<FusionRecipe>(), null);
            }
            Assert.AreEqual(result, layout.Placed[0].Data);
        }

        // 배율을 받은 기물의 패시브 수치는 커지고, 정해진 값으로 적은 것은 그대로다
        [Test]
        public void PowerUp_ScalesPassive_ExceptFixedStat()
        {
            WagonPartData booster = Piece();
            AbilityPowerPassiveEffect power = new AbilityPowerPassiveEffect();
            SetField(power, "ratio", 1f);
            SetField(booster, "passives", new List<PassiveAbility> { Passive(power, ENeighborArea.Adjacent) });
            WagonPartData piece = Piece();
            StatPassiveEffect cap = Stat(EStatType.DamageCap, 15d);
            SetField(cap, "isPowerIgnored", true);
            SetField(piece, "passives", new List<PassiveAbility> { Passive(Stat(EStatType.Thorns, 2d)), Passive(cap) });
            Place(booster, 2, 2);
            PlacedPart part = Place(piece, 3, 2);
            layout.EffectBank.RefreshPassives(layout.Board);
            Assert.AreEqual(4d, layout.EffectBank.Of(part).Thorns, 0.0001d);
            Assert.AreEqual(15d, layout.EffectBank.Of(part).Get(EStatType.DamageCap), 0.0001d);
        }

        // 적에게 거는 패시브는 상대 기물에만 걸리고, 준 기물이 부서지면 풀린다
        [Test]
        public void EnemyPassive_HitsRivalOnly_UntilGiverBreaks()
        {
            PoisonWeaknessPassiveEffect frailty = new PoisonWeaknessPassiveEffect();
            SetField(frailty, "ratio", 0.5f);
            WagonPartData piece = Piece();
            SetField(piece, "passives", new List<PassiveAbility> { Passive(frailty, ENeighborArea.Enemies) });
            PlacedPart giver = Place(piece, 2, 2);
            WagonLayout rival = new WagonLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), layout.EffectBank);
            Assert.IsTrue(rival.TryRestore(Piece(), new Vector2Int(2, 2), 0));
            layout.EffectBank.SetRival(layout.Board, rival.Board);
            rival.EffectBank.SetRival(rival.Board, layout.Board);
            layout.EffectBank.RefreshPassives(layout.Board);
            rival.EffectBank.RefreshPassives(rival.Board);
            PartBody poisoned = Body(20d);
            poisoned.Status.TryAdd(EStatus.Poison, 1d, giver, 0f, 20);
            Assert.AreEqual(1.5d, HitRate(rival.Placed[0], poisoned), 0.0001d);
            Assert.AreEqual(1d, HitRate(giver, poisoned), 0.0001d);
            typeof(PartDuelState).GetProperty(nameof(PartDuelState.IsBroken)).SetValue(giver.PartDuelState, true);
            rival.EffectBank.RefreshPassives(rival.Board);
            Assert.AreEqual(1d, HitRate(rival.Placed[0], poisoned), 0.0001d);
        }

        // 적에게 거는 스탯의 조건은 받는 쪽이 아니라 준 기물 쪽에서 본다
        [TestCase(EStatCondition.MoreThanEnemy, 1)]
        [TestCase(EStatCondition.FewerThanEnemy, 0)]
        public void EnemyStatPassive_Condition_SeenFromGiver(EStatCondition condition, int expected)
        {
            StatPassiveEffect curse = Stat(EStatType.Attack, -1d);
            SetField(curse, "condition", condition);
            WagonPartData piece = Piece();
            SetField(piece, "passives", new List<PassiveAbility> { Passive(curse, ENeighborArea.Enemies) });
            Place(piece, 2, 2);
            Place(Piece(), 3, 2);
            WagonLayout rival = new WagonLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), layout.EffectBank);
            Assert.IsTrue(rival.TryRestore(Piece(), new Vector2Int(2, 2), 0));
            layout.EffectBank.SetRival(layout.Board, rival.Board);
            layout.EffectBank.SetRival(rival.Board, layout.Board);
            Assert.AreEqual(expected, PieceStats(rival.Placed[0]).Count);
        }

        // 패시브로 받은 스탯과 쌓인 강화는 한 번씩만 들어온다
        [Test]
        public void AppendPieceStats_PassiveAndBoost_EachOnce()
        {
            WagonPartData piece = Piece();
            SetField(piece, "passives", new List<PassiveAbility> { Passive(Stat(EStatType.Attack, 2d)) });
            PlacedPart part = Place(piece, 2, 2);
            layout.EffectBank.Of(part).StatBoosts.AddDuelBoost(new StatModifier(EStatType.Attack, EStatModType.Flat, 3d), 0f);
            layout.EffectBank.RefreshPassives(layout.Board);
            layout.EffectBank.RefreshPassives(layout.Board);
            CollectionAssert.AreEquivalent(new[] { 2d, 3d }, PieceStats(part).ConvertAll(stat => stat.Value));
        }

        // 판이 지나 성장하면 통장의 값도 다시 적힌다
        [Test]
        public void Grow_GrowingStat_UpdatesAccount()
        {
            StatPassiveEffect growing = Stat(EStatType.Attack, 2d);
            SetField(growing, "isGrowing", true);
            WagonPartData piece = Piece();
            SetField(piece, "passives", new List<PassiveAbility> { Passive(growing) });
            PlacedPart part = Place(piece, 2, 2);
            layout.Grow();
            Assert.AreEqual(4d, PieceStats(part)[0].Value, 0.0001d);
        }

        // 나눠 받기와 상태이상 대신 받기는 패시브를 가진 기물을 가리킨다
        [Test]
        public void GuardPassives_PointToGiver()
        {
            GuardNeighborPassiveEffect share = new GuardNeighborPassiveEffect();
            SetField(share, "ratio", 0.5f);
            WagonPartData wall = Piece();
            SetField(wall, "passives", new List<PassiveAbility> { Passive(share, ENeighborArea.Adjacent), Passive(new TakeStatusPassiveEffect(), ENeighborArea.Adjacent) });
            PlacedPart giver = Place(wall, 2, 2);
            PlacedPart near = Place(Piece(), 3, 2);
            PlacedPart far = Place(Piece(), 4, 4);
            layout.EffectBank.RefreshPassives(layout.Board);
            HitDraft draft = new HitDraft();
            draft.Reset(null);
            layout.EffectBank.Of(near).ModifyHit(draft);
            Assert.AreEqual(giver, draft.Guardian);
            Assert.AreEqual(0.5d, draft.GuardRatio, 0.0001d);
            Assert.AreEqual(giver, layout.EffectBank.Of(near).RedirectStatus());
            Assert.IsNull(layout.EffectBank.Of(far).RedirectStatus());
        }

        // 그 기물이 맞을 때 효과들이 정한 피해 배율을 구한다
        private double HitRate(PlacedPart part, PartBody target)
        {
            HitDraft draft = new HitDraft();
            draft.Reset(target);
            layout.EffectBank.Of(part).ModifyHit(draft);
            return draft.Rate;
        }

        // 더하는 스탯 효과를 만든다
        private static StatPassiveEffect Stat(EStatType type, double value)
        {
            StatPassiveEffect effect = new StatPassiveEffect();
            SetField(effect, "stat", new StatModifier(type, EStatModType.Flat, value));
            return effect;
        }

        // 재료로 합체 하나를 만든다
        private static FusionRecipe Recipe(WagonPartData result, params WagonPartData[] materials)
        {
            return new FusionRecipe(materials, result);
        }

        // 체력을 가득 채운 기물 몸을 만든다
        private PartBody Body(double hp)
        {
            GameObject item = new GameObject("Body");
            created.Add(item);
            PartBody body = item.AddComponent<PartBody>();
            typeof(PartBody).GetProperty(nameof(PartBody.Part)).SetValue(body, new PlacedPart(Piece(), Vector2Int.zero, 0));
            typeof(PartBody).GetProperty(nameof(PartBody.Stats)).SetValue(body, TestStats.Create());
            SetField(body, "duelEventQueue", new DuelEventQueue());
            body.Repair(hp);
            return body;
        }

        // 한 칸 기물을 만든다
        private WagonPartData Piece()
        {
            WagonPartData data = ScriptableObject.CreateInstance<WagonPartData>();
            created.Add(data);
            SetField(data, "kind", EWagonPartKind.Armor);
            return data;
        }

        // 그 기물이 통장에서 받은 스탯을 꺼낸다
        private List<StatModifier> PieceStats(PlacedPart part)
        {
            List<StatModifier> stats = new List<StatModifier>();
            layout.EffectBank.Of(part).AppendPieceStats(stats);
            return stats;
        }

        // 기물을 그 칸에 놓는다
        private PlacedPart Place(WagonPartData data, int x, int y)
        {
            Assert.IsTrue(layout.TryRestore(data, new Vector2Int(x, y), 0));
            return layout.Placed[layout.Placed.Count - 1];
        }

        // 쉰 초만큼 피해가 쌓이고, 쉰 적이 없는 첫 공격에는 붙지 않는다
        [TestCase(3.9f, 1.45d)]
        [TestCase(0.5f, 1d)]
        [TestCase(float.PositiveInfinity, 1d)]
        public void IdleBonus_ModifyAttack_CountsWholeSeconds(float idle, double expected)
        {
            AttackDraft draft = NewDraft(1);
            draft.Idle = idle;
            Bonus(EAttackCondition.Idle, 1, 0f, EStatModType.PercentAdd, 0.15d).ModifyAttack(draft, 1d);
            Assert.AreEqual(expected, draft.Get(EStatType.Damage, 1d), 0.0001d);
        }

        // 공격 속도가 기본의 두 배가 되어야 나뉘어 꽂힌다
        [TestCase(1.9d, false)]
        [TestCase(2d, true)]
        public void SplitShot_ModifyAttack_NeedsDoubleSpeed(double rate, bool isSplit)
        {
            AttackDraft draft = NewDraft(1);
            draft.SpeedRate = rate;
            new SplitShotPassiveEffect().ModifyAttack(draft, 1d);
            Assert.AreEqual(isSplit, draft.IsSplit);
        }

        // 넘친 회복은 정한 비율까지만 보호막이 되고, 0이면 제한이 없다
        [TestCase(0.3f, 6d)]
        [TestCase(0f, 50d)]
        public void Overheal_Heal_CapsShieldAtRatio(float maxRatio, double expected)
        {
            OverhealShieldPassiveEffect effect = new OverhealShieldPassiveEffect();
            SetField(effect, "maxRatio", maxRatio);
            HealDraft draft = new HealDraft();
            draft.Reset(Body(20d));
            effect.ModifyHeal(draft);
            Assert.AreEqual(expected, Math.Min(50d, draft.ShieldLimit), 0.0001d);
        }

        // 받을 수 있는 이웃 중 가장 비싼 기물 하나만 받는다
        [Test]
        public void PriciestOnly_TwoNeighbors_AffectsPricierOne()
        {
            WagonPartData giver = Piece();
            PassiveAbility passive = Passive(Stat(EStatType.AbilityRepeat, 1d), ENeighborArea.Adjacent);
            SetField(passive, "isPriciestOnly", true);
            SetField(giver, "passives", new List<PassiveAbility> { passive });
            WagonPartData cheap = Piece();
            WagonPartData pricey = Piece();
            SetField(cheap, "price", 2);
            SetField(pricey, "price", 6);
            Place(giver, 3, 3);
            PlacedPart low = Place(cheap, 2, 3);
            PlacedPart high = Place(pricey, 4, 3);
            layout.EffectBank.RefreshPassives(layout.Board);
            Assert.AreEqual(0d, layout.EffectBank.Of(low).Get(EStatType.AbilityRepeat));
            Assert.AreEqual(1d, layout.EffectBank.Of(high).Get(EStatType.AbilityRepeat));
        }

        // 판이 끝나면 판마다 쌓이는 룬석만 누적이 하나 더 오른다
        [Test]
        public void GrowRune_Grow_AddsExtraGrowthToGrowingRune()
        {
            WagonPartData tablet = Piece();
            SetField(tablet, "passives", new List<PassiveAbility> { Passive(new GrowRunePassiveEffect()) });
            StatPassiveEffect growing = Stat(EStatType.Thorns, 1d);
            SetField(growing, "isGrowing", true);
            WagonPartData rune = Piece();
            SetField(rune, "kind", EWagonPartKind.Rune);
            SetField(rune, "passives", new List<PassiveAbility> { Passive(growing) });
            WagonPartData plain = Piece();
            SetField(plain, "kind", EWagonPartKind.Rune);
            Place(tablet, 3, 3);
            PlacedPart grown = Place(rune, 2, 3);
            PlacedPart still = Place(plain, 4, 3);
            layout.Grow();
            Assert.AreEqual(3, grown.Growth);
            Assert.AreEqual(1, still.Growth);
        }

        // 효과 하나를 그 범위에 거는 패시브를 만든다
        private static PassiveAbility Passive(PassiveEffect effect, ENeighborArea area = ENeighborArea.Self)
        {
            PassiveAbility passive = new PassiveAbility();
            SetField(passive, "area", area);
            SetField(passive, "effects", new List<PassiveEffect> { effect });
            return passive;
        }

        // 비공개 필드를 채운다
        private static void SetField(object target, string name, object value)
        {
            Type type = target.GetType();
            FieldInfo field = null;
            for (; field == null; type = type.BaseType) field = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            field.SetValue(target, value);
        }
    }
}
