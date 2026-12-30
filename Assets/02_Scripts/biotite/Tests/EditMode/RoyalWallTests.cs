using System;
using CastleSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RunSystem.Tests
{
    // 성벽이 체력에 따라 무너지는 단계와 종족마다 연결한 모형 검증
    public class RoyalWallTests
    {
        private const int STAGE_COUNT = 3;   // 무너진 모형 수

        // 체력이 70%·40%·15% 이하가 될 때마다 한 단계씩 무너진다
        [TestCase(1f, 0)]
        [TestCase(0.71f, 0)]
        [TestCase(0.7f, 1)]
        [TestCase(0.4f, 2)]
        [TestCase(0.15f, 3)]
        [TestCase(0f, 3)]
        public void GetStage_HpRatio_ReturnsStage(float hpRatio, int expected)
        {
            Assert.AreEqual(expected, RoyalWall.GetStage(hpRatio));
        }

        // 모든 종족의 무너진 모형은 원래 성벽과 부위 순서가 같다
        [Test]
        public void RoyalWallDamages_EveryFaction_MatchesParts()
        {
            string[] guids = AssetDatabase.FindAssets($"t:{nameof(FactionData)}");
            Assert.IsNotEmpty(guids);
            foreach (string guid in guids)
            {
                FactionData faction = AssetDatabase.LoadAssetAtPath<FactionData>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.AreEqual(STAGE_COUNT, faction.RoyalWallDamages.Count, faction.name);
                string[] expected = GetPartNames(faction.RoyalWall);
                foreach (GameObject damaged in faction.RoyalWallDamages) CollectionAssert.AreEqual(expected, GetPartNames(damaged), damaged.name);
            }
        }

        // 메시를 가진 부위의 이름을 순서대로 모은다, 맨 위는 모형마다 이름이 달라 비운다
        private static string[] GetPartNames(GameObject model)
        {
            MeshFilter[] filters = model.GetComponentsInChildren<MeshFilter>();
            return Array.ConvertAll(filters, filter => filter.gameObject == model ? string.Empty : filter.name);
        }
    }
}
