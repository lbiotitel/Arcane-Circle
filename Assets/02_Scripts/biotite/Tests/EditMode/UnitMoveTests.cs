using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using CastleSystem;

namespace RunSystem.Tests
{
    public class UnitMoveTests
    {
        private readonly List<Object> created = new List<Object>();

        // 만든 에셋을 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 막사가 부르면 그 막사의 이동을 따른다
        [Test]
        public void MoveOf_BarracksOwner_FollowsItsMove()
        {
            BarracksPieceData flying = Barracks(EUnitMove.Flying);
            Assert.AreEqual(EUnitMove.Flying, UnitArmy.MoveOf(new EffectAccount(new PlacedPart(flying, Vector2Int.zero, 0)), flying.UnitData));
        }

        // 막사가 아닌 기물이 부르면 날개 달린 병사도 지상군이다
        [Test]
        public void MoveOf_NonBarracksOwner_IsGround()
        {
            PieceData turret = ScriptableObject.CreateInstance<PieceData>();
            created.Add(turret);
            SetField(turret, typeof(PieceData), "kind", EPieceKind.Turret);
            Assert.AreEqual(EUnitMove.Ground, UnitArmy.MoveOf(new EffectAccount(new PlacedPart(turret, Vector2Int.zero, 0)), Barracks(EUnitMove.Flying).UnitData));
        }

        // 그 이동을 가진 막사 기물을 만든다
        private BarracksPieceData Barracks(EUnitMove move)
        {
            BarracksPieceData piece = ScriptableObject.CreateInstance<BarracksPieceData>();
            created.Add(piece);
            SetField(piece, typeof(PieceData), "kind", EPieceKind.Barracks);
            UnitData unit = ScriptableObject.CreateInstance<UnitData>();
            created.Add(unit);
            SetField(unit, typeof(UnitData), "move", move);
            SetField(piece, typeof(BarracksPieceData), "unitData", unit);
            return piece;
        }

        // 비공개 필드에 값을 넣는다
        private static void SetField(object target, System.Type type, string name, object value)
        {
            type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }
    }
}
