using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WagonSystem;

namespace RunSystem.Tests
{
    // DuelTally 기물별 피해 합산 규칙 검증
    public class DuelTallyTests
    {
        private WagonPartData data;
        private PlacedPart turret;
        private PlacedPart barracks;
        private DuelTally tally;

        // 기물 둘과 빈 합산을 준비한다
        [SetUp]
        public void SetUp()
        {
            data = ScriptableObject.CreateInstance<WagonPartData>();
            turret = new PlacedPart(data, Vector2Int.zero, 0);
            barracks = new PlacedPart(data, Vector2Int.one, 0);
            tally = new DuelTally();
        }

        // 만든 데이터를 없앤다
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(data);
        }

        // 같은 기물이 여러 번 준 피해는 한 줄로 합쳐진다
        [Test]
        public void Add_SamePartTwice_SumsIntoOneEntry()
        {
            tally.Add(turret, 10d);
            tally.Add(turret, 5d);
            List<(PlacedPart part, double amount)> ranking = tally.GetRanking();
            Assert.AreEqual(1, ranking.Count);
            Assert.AreEqual(15d, ranking[0].amount, 0.0001d);
        }

        // 합계는 모든 기물이 준 피해의 합이다
        [Test]
        public void Total_SeveralParts_IsSumOfAll()
        {
            tally.Add(turret, 10d);
            tally.Add(barracks, 7d);
            Assert.AreEqual(17d, tally.Total, 0.0001d);
        }

        // 같은 기물이라도 놓인 자리가 다르면 따로 세고, 많이 준 기물이 먼저 온다
        [Test]
        public void GetRanking_SeveralParts_SortsByDamageDescending()
        {
            tally.Add(turret, 3d);
            tally.Add(barracks, 9d);
            List<(PlacedPart part, double amount)> ranking = tally.GetRanking();
            Assert.AreSame(barracks, ranking[0].part);
            Assert.AreSame(turret, ranking[1].part);
        }

        // 비우면 합계와 순위가 모두 사라진다
        [Test]
        public void Clear_AfterAdd_ResetsEverything()
        {
            tally.Add(turret, 3d);
            tally.Clear();
            Assert.AreEqual(0d, tally.Total);
            Assert.AreEqual(0, tally.GetRanking().Count);
        }
    }
}
