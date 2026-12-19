using System.Collections.Generic;
using NUnit.Framework;
using Pvp;
using PvpStats;
using UnityEngine;

namespace Pvp.Tests
{
    // DuelStats의 거르기·기물·종족·판 집계 테스트
    public class DuelStatsTests
    {
        // 놓은 대결 비율이 선택률, 그중 이긴 비율이 승률
        [Test]
        public void ByPiece_PickAndWinRate()
        {
            List<DuelRow> rows = new List<DuelRow>
            {
                Row("p1", true, new[] { "a", "b" }, new[] { 30d, 70d }),
                Row("p2", false, new[] { "a" }, new[] { 10d }),
                Row("p3", false, new[] { "b" }, new[] { 5d }),
                Row("p4", true, new[] { "c" }, new[] { 1d })
            };

            PieceStat a = Find(DuelStats.ByPiece(rows), "a");

            Assert.AreEqual(2, a.Picks);
            Assert.AreEqual(0.5f, a.PickRate, 1e-5f);
            Assert.AreEqual(0.5f, a.WinRate, 1e-5f);
        }

        // 피해 비중은 대결마다 우리 피해 중 그 기물 몫의 평균
        [Test]
        public void ByPiece_DamageShareIsAveragePerDuel()
        {
            List<DuelRow> rows = new List<DuelRow>
            {
                Row("p1", true, new[] { "a", "b" }, new[] { 30d, 70d }),
                Row("p2", false, new[] { "a", "b" }, new[] { 50d, 50d })
            };

            Assert.AreEqual(0.4f, Find(DuelStats.ByPiece(rows), "a").DamageShare, 1e-5f);
        }

        // 한 대결에 같은 기물이 둘이면 선택은 한 번, 피해는 합친다
        [Test]
        public void ByPiece_DuplicatePieceCountsOnce()
        {
            List<DuelRow> rows = new List<DuelRow> { Row("p1", true, new[] { "a", "a", "b" }, new[] { 20d, 30d, 50d }) };

            PieceStat a = Find(DuelStats.ByPiece(rows), "a");

            Assert.AreEqual(1, a.Picks);
            Assert.AreEqual(0.5f, a.DamageShare, 1e-5f);
        }

        // 피해가 전혀 없는 대결은 피해 비중 평균에서 뺀다
        [Test]
        public void ByPiece_ZeroDamageDuel_SkippedForShare()
        {
            List<DuelRow> rows = new List<DuelRow>
            {
                Row("p1", false, new[] { "a" }, new[] { 0d }),
                Row("p2", true, new[] { "a", "b" }, new[] { 25d, 75d })
            };

            Assert.AreEqual(0.25f, Find(DuelStats.ByPiece(rows), "a").DamageShare, 1e-5f);
        }

        // 버전·종족·판 범위로 거른다
        [Test]
        public void Filter_VersionFactionRound()
        {
            List<DuelRow> rows = new List<DuelRow>
            {
                Row("p1", true, new string[0], new double[0], version: "0.1.0", faction: "Human", round: 3),
                Row("p1", true, new string[0], new double[0], version: "0.2.0", faction: "Human", round: 3),
                Row("p1", true, new string[0], new double[0], version: "0.1.0", faction: "Orc", round: 3),
                Row("p1", true, new string[0], new double[0], version: "0.1.0", faction: "Human", round: 8)
            };
            StatsFilter filter = new StatsFilter { Version = "0.1.0", Faction = "Human", MinRound = 1, MaxRound = 5 };

            Assert.AreEqual(1, DuelStats.Filter(rows, filter).Count);
        }

        // 한 계정의 같은 한국 날짜 기록은 50판까지만, 다음 날은 다시 센다
        [Test]
        public void Filter_CapsPerAccountPerKoreanDay()
        {
            List<DuelRow> rows = new List<DuelRow>();
            for (int i = 0; i < 60; i++)
            {
                rows.Add(Row("p1", true, new string[0], new double[0], time: "2026-12-19T10:00:00Z"));
            }
            rows.Add(Row("p1", true, new string[0], new double[0], time: "2026-12-19T15:00:00Z"));   // 한국 12-20 0시
            rows.Add(Row("p2", true, new string[0], new double[0], time: "2026-12-19T10:00:00Z"));

            Assert.AreEqual(DuelStats.MAX_PER_ACCOUNT_DAY + 2, DuelStats.Filter(rows, new StatsFilter()).Count);
        }

        // 종족 대 종족 판 수와 승수를 센다
        [Test]
        public void ByFaction_CountsVersus()
        {
            List<DuelRow> rows = new List<DuelRow>
            {
                Row("p1", true, new string[0], new double[0], faction: "Human", enemy: "Orc"),
                Row("p1", false, new string[0], new double[0], faction: "Human", enemy: "Orc"),
                Row("p2", true, new string[0], new double[0], faction: "Elf", enemy: "Human")
            };

            FactionStat stat = DuelStats.ByFaction(rows);

            Assert.AreEqual((2, 1), stat.Versus("Human", "Orc"));
            Assert.AreEqual((2, 1), stat.Of("Human"));
            CollectionAssert.AreEqual(new[] { "Elf", "Human", "Orc" }, stat.Factions);
        }

        // 판 번호·종족마다 승률을 낸다
        [Test]
        public void ByRound_GroupsByRoundAndFaction()
        {
            List<DuelRow> rows = new List<DuelRow>
            {
                Row("p1", true, new string[0], new double[0], faction: "Human", round: 2),
                Row("p1", false, new string[0], new double[0], faction: "Human", round: 2),
                Row("p1", true, new string[0], new double[0], faction: "Human", round: 1)
            };

            List<RoundStat> stats = DuelStats.ByRound(rows);

            Assert.AreEqual(2, stats.Count);
            Assert.AreEqual(1, stats[0].Round);
            Assert.AreEqual(0.5f, stats[1].WinRate, 1e-5f);
        }

        // 저장 파일 형식(JsonUtility)으로 왕복해도 값이 그대로다
        [Test]
        public void DuelRow_JsonRoundTrip()
        {
            DuelRow row = Row("p1", true, new[] { "a", "b" }, new[] { 1.5d, 2d });

            DuelRow back = JsonUtility.FromJson<DuelRow>(JsonUtility.ToJson(row));

            Assert.AreEqual("p1", back.PlayerId);
            CollectionAssert.AreEqual(new[] { "a", "b" }, back.Pieces);
            CollectionAssert.AreEqual(new[] { 1.5d, 2d }, back.Damage);
            Assert.IsTrue(back.Won);
        }

        /// <summary>테스트용 대결 기록을 만든다.</summary>
        /// <param name="player">플레이어 아이디</param>
        /// <param name="won">이겼는지</param>
        /// <param name="pieces">기물 id</param>
        /// <param name="damage">기물별 피해</param>
        /// <param name="version">버전</param>
        /// <param name="faction">우리 종족</param>
        /// <param name="enemy">상대 종족</param>
        /// <param name="round">판 번호</param>
        /// <param name="time">서버 시각</param>
        /// <returns>대결 기록</returns>
        private static DuelRow Row(string player, bool won, string[] pieces, double[] damage, string version = "0.1.0", string faction = "Human", string enemy = "Orc", int round = 1, string time = "2026-12-19T03:00:00Z")
        {
            return new DuelRow(System.Guid.NewGuid().ToString("N"), player, "", version, round, 0, 5, faction, enemy, new List<string>(pieces), new List<string>(), new List<double>(damage), won, 10f, time);
        }

        /// <summary>기물 통계에서 id로 찾는다.</summary>
        /// <param name="stats">기물 통계</param>
        /// <param name="id">기물 id</param>
        /// <returns>찾은 통계</returns>
        private static PieceStat Find(List<PieceStat> stats, string id)
        {
            return stats.Find(stat => stat.Id == id);
        }
    }
}
