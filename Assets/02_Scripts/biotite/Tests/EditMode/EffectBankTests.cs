using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Stats;
using UnityEngine;
using CastleSystem;

namespace RunSystem.Tests
{
    // 효과 은행이 놓인 기물의 통장만 보관하는지 확인한다
    public class EffectBankTests
    {
        private readonly List<Object> created = new List<Object>();
        private EffectBank effectBank;
        private CastleLayout layout;

        // 은행 하나를 쓰는 빈 성을 만든다
        [SetUp]
        public void SetUp()
        {
            effectBank = new EffectBank();
            layout = NewLayout();
        }

        // 만든 것을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 두 성의 기물이 은행 하나에 함께 들어간다
        [Test]
        public void Open_TwoCastles_ShareOneBank()
        {
            Place(layout, 2, 2);
            Place(NewLayout(), 2, 2);
            Assert.AreEqual(2, CountAccounts());
        }

        // 기물을 떼면 통장이 없어진다
        [Test]
        public void TryUninstall_PlacedPart_ClosesAccount()
        {
            PlacedPart part = Place(layout, 2, 2);
            Assert.IsTrue(layout.TryUninstall(part));
            Assert.AreEqual(0, CountAccounts());
        }

        // 기물을 옮겨도 쌓인 강화가 남는다
        [Test]
        public void TryMove_PlacedPart_KeepsBoosts()
        {
            PlacedPart part = Place(layout, 2, 2);
            effectBank.Of(part).StatBoosts.AddRunBoost(Attack());
            Assert.IsTrue(layout.TryMove(part, new Vector2Int(4, 4), 0));
            Assert.AreEqual(1, effectBank.Of(part).StatBoosts.RunBoosts.Count);
        }

        // 합체하면 재료의 통장은 없어지고 강화는 새 기물로 옮겨진다
        [Test]
        public void Evolve_Fusion_MovesBoostsToResult()
        {
            PlacedPart first = Place(layout, 2, 2);
            PlacedPart second = Place(layout, 3, 2);
            effectBank.Of(first).StatBoosts.AddRunBoost(Attack());
            effectBank.Of(second).StatBoosts.AddRunBoost(Attack());
            layout.Evolve(new[] { new FusionRecipe(new[] { first.Data, second.Data }, NewPiece()) });
            Assert.AreEqual(1, layout.Placed.Count);
            Assert.AreEqual(1, CountAccounts());
            Assert.AreEqual(2d, effectBank.Of(layout.Placed[0]).StatBoosts.RunBoosts[0].Value);
        }

        // 지난 적을 닫으면 그 성의 통장만 없어진다
        [Test]
        public void Close_Board_RemovesOnlyItsAccounts()
        {
            CastleLayout enemy = NewLayout();
            PlacedPart mine = Place(layout, 2, 2);
            Place(enemy, 2, 2);
            effectBank.Of(mine).StatBoosts.AddRunBoost(Attack());
            effectBank.Close(enemy.Board);
            Assert.AreEqual(1, CountAccounts());
            Assert.AreEqual(1, effectBank.Of(mine).StatBoosts.RunBoosts.Count);
        }

        // 강화가 바뀌면 통장이 스스로 다시 셈하고 한 번 알린다
        [Test]
        public void StatBoosts_Added_RefreshesAccountOnce()
        {
            EffectAccount account = effectBank.Of(Place(layout, 2, 2));
            int changes = 0;
            account.OnChanged += () => changes++;
            account.StatBoosts.AddDuelBoost(new StatModifier(EStatType.ActionSpeed, EStatModType.PercentAdd, 0.5d), 0f);
            Assert.AreEqual(1.5d, account.Speed, 0.0001d);
            Assert.AreEqual(1, changes);
        }

        // 다른 기물에 주는 대결 시작 능력만 이웃 연결로 센다
        [TestCase(ETrigger.DuelStart, 1)]
        [TestCase(ETrigger.Fired, 0)]
        public void PassivesOn_StartAbility_CountsOnlyDuelStart(ETrigger trigger, int expected)
        {
            PieceData giver = NewPiece();
            typeof(PieceData).GetField("abilities", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(giver, new List<TriggerAbility> { new TriggerAbility(trigger, ETriggerSide.Ours, ENeighborArea.All, 1, ENeighborArea.All, new StatBoostEffect()) });
            Assert.IsTrue(layout.TryRestore(giver, new Vector2Int(2, 2), 0));
            PlacedPart receiver = Place(layout, 3, 2);
            int count = 0;
            foreach ((PlacedPart _, PassiveAbility _, CastleBoard _) in effectBank.PassivesOn(layout.Board, receiver)) count++;
            Assert.AreEqual(expected, count);
            Assert.AreEqual(expected, giver.Passives.Count);
        }

        // 놓이지 않은 기물을 물어봐도 통장이 생기지 않는다
        [Test]
        public void Of_UnplacedPart_IsNotStored()
        {
            Assert.AreEqual(1d, effectBank.Of(new PlacedPart(NewPiece(), Vector2Int.zero, 0)).Power);
            Assert.AreEqual(0, CountAccounts());
        }

        // 은행이 보관한 통장 수를 센다
        private int CountAccounts()
        {
            return ((IDictionary)typeof(EffectBank).GetField("accounts", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(effectBank)).Count;
        }

        // 같은 은행을 쓰는 빈 3×3 성을 만든다
        private CastleLayout NewLayout()
        {
            return new CastleLayout(new Vector2Int(7, 7), new RectInt(2, 2, 3, 3), new Vector2Int(3, 3), effectBank);
        }

        // 한 칸 기물을 그 칸에 놓는다
        private PlacedPart Place(CastleLayout target, int x, int y)
        {
            Assert.IsTrue(target.TryRestore(NewPiece(), new Vector2Int(x, y), 0));
            return target.Placed[target.Placed.Count - 1];
        }

        // 한 칸 기물을 만든다
        private PieceData NewPiece()
        {
            PieceData data = ScriptableObject.CreateInstance<PieceData>();
            created.Add(data);
            typeof(PieceData).GetField("kind", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(data, EPieceKind.Armor);
            return data;
        }

        // 공격력 +1 강화를 만든다
        private static StatModifier Attack()
        {
            return new StatModifier(EStatType.Attack, EStatModType.Flat, 1d);
        }
    }
}
