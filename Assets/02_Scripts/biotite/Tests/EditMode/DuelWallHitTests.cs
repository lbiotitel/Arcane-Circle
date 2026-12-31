using System.Collections.Generic;
using System.Reflection;
using CastleSystem;
using Combat;
using NUnit.Framework;
using UnityEngine;

namespace RunSystem.Tests
{
    // 병사가 성벽을 때린 것을 능력이 셀 사건으로 알리는지 검증
    public class DuelWallHitTests
    {
        private const BindingFlags PRIVATE = BindingFlags.NonPublic | BindingFlags.Instance;
        private readonly List<Object> created = new List<Object>();
        private CastleLayout layout;
        private TriggerEventQueue triggerEventQueue;
        private DuelController duelController;
        private UnitData squadData;
        private Unit unit;

        // 막사 하나와 그 병사를 가진 대결을 만든다
        [SetUp]
        public void SetUp()
        {
            layout = new CastleLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(2, 2), new EffectBank());
            triggerEventQueue = new TriggerEventQueue();
            triggerEventQueue.Open();
            CastleController castleController = NewComponent<CastleController>();
            typeof(CastleController).GetProperty(nameof(CastleController.Layout)).SetValue(castleController, layout);
            duelController = NewComponent<DuelController>();
            SetField(duelController, "triggerEventQueue", triggerEventQueue);
            SetField(duelController, "playerCastleController", castleController);
            squadData = New<UnitData>();
            BarracksPieceData barracks = New<BarracksPieceData>();
            SetField(barracks, "unitData", squadData);
            PlacedPart part = new PlacedPart(barracks, Vector2Int.zero, 0);
            layout.EffectBank.Open(part);
            ((List<PlacedPart>)layout.Placed).Add(part);
            unit = NewComponent<Unit>();
            SetField(unit, "effectBank", layout.EffectBank);
            typeof(Unit).GetProperty(nameof(Unit.Part)).SetValue(unit, part);
            typeof(Unit).GetProperty(nameof(Unit.Data)).SetValue(unit, squadData);
        }

        // 만든 것을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) if (item != null) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 막사의 병사가 직접 때린 것만 센다 (빔이 이어 때린 것은 무게 0)
        [TestCase(1, 1)]
        [TestCase(0, 0)]
        public void RaiseWallHit_SquadUnit_CountsDirectHits(int hitWeight, int expected)
        {
            Hit(hitWeight);
            Assert.AreEqual(expected, CountWallHits());
        }

        // 능력으로 부른 다른 병사가 때린 것은 세지 않는다
        [Test]
        public void RaiseWallHit_SummonedUnit_Ignored()
        {
            typeof(Unit).GetProperty(nameof(Unit.Data)).SetValue(unit, New<UnitData>());
            Hit(1);
            Assert.AreEqual(0, CountWallHits());
        }

        // 우리 성에 놓인 기물의 병사가 아니면 세지 않는다
        [Test]
        public void RaiseWallHit_NotOurs_Ignored()
        {
            ((List<PlacedPart>)layout.Placed).Clear();
            Hit(1);
            Assert.AreEqual(0, CountWallHits());
        }

        // 그 병사가 상대 성벽을 때렸다고 알린다
        private void Hit(int hitWeight)
        {
            DamageResult result = new DamageResult(1d, false, 0d, unit, hitWeight: hitWeight);
            typeof(DuelController).GetMethod("RaiseWallHit", PRIVATE).Invoke(duelController, new object[] { EDuelSide.Player, result });
        }

        // 쌓인 성벽 명중 사건을 센다
        private int CountWallHits()
        {
            int count = 0;
            triggerEventQueue.Advance(TriggerEventQueue.CHAIN_DELAY, true);
            while (triggerEventQueue.TryDequeue(out TriggerEvent triggerEvent, out int _)) if (triggerEvent.Trigger == ETrigger.WallHit) count++;
            return count;
        }

        // 지울 목록에 넣은 컴포넌트를 만든다
        private T NewComponent<T>() where T : Component
        {
            GameObject item = new GameObject(typeof(T).Name);
            created.Add(item);
            return item.AddComponent<T>();
        }

        // 지울 목록에 넣은 에셋을 만든다
        private T New<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            created.Add(asset);
            return asset;
        }

        // 숨은 필드에 값을 넣는다
        private static void SetField(object owner, string name, object value)
        {
            owner.GetType().GetField(name, PRIVATE).SetValue(owner, value);
        }
    }
}
