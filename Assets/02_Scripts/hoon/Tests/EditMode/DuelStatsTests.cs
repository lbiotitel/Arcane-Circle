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

        // 승률 차는 같은 종족에서 그 기물을 안 놓은 대결과 비교한다 (그 기물을 안 쓴 종족은 빼고)
        [Test]
        public void ByPiece_LiftComparesSameFactionWithout()
        {
            List<DuelRow> rows = new List<DuelRow>
            {
                Row("p1", true, new[] { "a" }, new[] { 1d }),
                Row("p2", false, new[] { "a" }, new[] { 1d }),
                Row("p3", true, new[] { "b" }, new[] { 1d }),
                Row("p4", true, new[] { "b" }, new[] { 1d }),
                Row("p5", false, new[] { "b" }, new[] { 1d }, faction: "Orc")
            };

            PieceStat a = Find(DuelStats.ByPiece(rows), "a");

            Assert.AreEqual(2, a.GamesWithout);
            Assert.AreEqual(1f, a.WinRateWithout, 1e-5f);
            Assert.AreEqual(-0.5f, a.Lift, 1e-5f);
            Assert.Greater(a.Margin, 0f);
        }

        // 표본이 많을수록 오차가 줄어든다
        [Test]
        public void ByPiece_MarginShrinksWithSamples()
        {
            PieceStat small = new PieceStat("a", 10, 5, 20, 0f, 10, 5);
            PieceStat large = new PieceStat("a", 1000, 500, 2000, 0f, 1000, 500);

            Assert.Greater(small.Margin, large.Margin);
        }

        // 상세: 판별 놓은 수, 같이 놓인 기물(많은 순), 상대로 만났을 때 우리 승률
        [Test]
        public void Detail_RoundsPartnersAndEnemy()
        {
            List<DuelRow> rows = new List<DuelRow>
            {
                Row("p1", true, new[] { "a", "b", "c" }, new[] { 1d, 1d, 1d }, round: 1),
                Row("p2", false, new[] { "a", "b" }, new[] { 1d, 1d }, round: 2),
                Row("p3", true, new[] { "c" }, new[] { 1d }, round: 2, enemyPieces: new[] { "a" }),
                Row("p4", false, new[] { "b" }, new[] { 1d }, round: 2, enemyPieces: new[] { "a", "a" })
            };

            PieceDetail detail = DuelStats.Detail(rows, "a");

            Assert.AreEqual(2, detail.ByRound.Count);
            Assert.AreEqual(1, detail.ByRound[0].Round);
            Assert.AreEqual(3, detail.RoundGames[2]);
            Assert.AreEqual("b", detail.Partners[0].Id);
            Assert.AreEqual(2, detail.Partners[0].Games);
            Assert.AreEqual(0.5f, detail.Partners[0].WinRate, 1e-5f);
            Assert.AreEqual(2, detail.EnemyGames);
            Assert.AreEqual(0.5f, detail.EnemyWinRate, 1e-5f);
        }

        // 마지막 판 피해는 그 봇의 가장 늦은 판 기록에서 기물마다 더한다
        [Test]
        public void LastDamage_UsesLatestRoundOfPlayer()
        {
            List<DuelRow> rows = new List<DuelRow>
            {
                Row("bot", true, new[] { "a" }, new[] { 5d }, round: 1),
                Row("bot", true, new[] { "a", "a", "b" }, new[] { 3d, 4d, 2d }, round: 2),
                Row("other", true, new[] { "a" }, new[] { 99d }, round: 9)
            };

            Dictionary<string, double> damage = DuelStats.LastDamage(rows, "bot");

            Assert.AreEqual(7d, damage["a"], 1e-9);
            Assert.AreEqual(2d, damage["b"], 1e-9);
        }

        // 표 복사: 머리글 한 줄 + 기물마다 한 줄, 칸은 탭으로 나뉜다
        [Test]
        public void StatsCsv_HeaderAndTabs()
        {
            List<PieceStat> stats = new List<PieceStat> { new PieceStat("a", 2, 1, 4, 0.25f, 2, 2) };

            string text = StatsCsv.ToCsv(stats, id => "이름\t탭", id => "인간", id => "레어");
            string[] lines = text.TrimEnd('\n').Split('\n');

            Assert.AreEqual(2, lines.Length);
            Assert.AreEqual(10, lines[1].Split('\t').Length);
            StringAssert.StartsWith("a\t이름 탭\t인간\t레어\t0.5000\t0.5000\t-0.5000", lines[1]);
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
        /// <param name="enemyPieces">상대 기물 id</param>
        /// <returns>대결 기록</returns>
        private static DuelRow Row(string player, bool won, string[] pieces, double[] damage, string version = "0.1.0", string faction = "Human", string enemy = "Orc", int round = 1, string time = "2026-12-19T03:00:00Z", string[] enemyPieces = null)
        {
            return new DuelRow(System.Guid.NewGuid().ToString("N"), player, "", version, round, 0, 5, faction, enemy, new List<string>(pieces), new List<string>(enemyPieces ?? new string[0]), new List<double>(damage), won, 10f, time);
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
