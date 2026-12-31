using System.Collections.Generic;
using System.Linq;
using CastleSystem;
using NUnit.Framework;
using Stats;
using UnityEditor;

namespace RunSystem.Tests
{
    public class UnitDataTests
    {
        // 병사 공격력은 0이거나 1 이상이라 데미지 숫자가 소수로 시작하지 않는다
        [Test]
        public void Attack_AllUnits_IsZeroOrAtLeastOne()
        {
            foreach (UnitData unit in LoadUnits())
            {
                double attack = unit.Stats.GetBaseValue(EStatType.Attack);
                Assert.IsTrue(attack == 0d || attack >= 1d, $"{unit.name}: {attack}");
            }
        }

        // 거대 병사와 아닌 병사가 데이터에 맞게 들어 있다
        [TestCase("Unit_AbyssGate", EUnitType.Giant)]
        [TestCase("Unit_Saintess", EUnitType.Giant)]
        [TestCase("Unit_MountainEater", EUnitType.Melee)]
        [TestCase("Unit_ShieldBarracks", EUnitType.Tank)]
        public void Type_Unit_MatchesSheet(string unitName, EUnitType expected)
        {
            Assert.AreEqual(expected, LoadUnits().Single(unit => unit.name == unitName).Type);
        }

        // 프로젝트의 병사 데이터를 모두 읽는다
        private static List<UnitData> LoadUnits()
        {
            return AssetDatabase.FindAssets($"t:{nameof(UnitData)}").Select(guid => AssetDatabase.LoadAssetAtPath<UnitData>(AssetDatabase.GUIDToAssetPath(guid))).ToList();
        }
    }
}
